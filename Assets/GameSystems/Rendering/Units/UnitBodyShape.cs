// UnitBodyShape.cs
// Where a unit's body is in this very moment, for the pointer: the bones of its
// skeletons as rods, and the box of every rigid part (weapon, shield, engine,
// crystal). It reads the figure as it is drawn, so it rides, bends and falls with
// it. A figure imported without its bones ("Optimize Game Objects") counts as one
// upright rod as tall and as deep as its body. Presentation only: the simulation
// does not know of it.
// docs/Design/Build_Grid.md § 4

using System.Collections.Generic;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    [DisallowMultipleComponent]
    public sealed class UnitBodyShape : MonoBehaviour
    {
        Transform[] _from, _to;
        Vector3[] _ends;
        bool[] _shown;
        float[] _heights;
        // The bodies without bones: who is drawn, from where to where and how thick in the view's own space.
        SkinnedMeshRenderer[] _whole;
        Vector3[] _foot, _top;
        float[] _girth;
        MeshRenderer[] _parts;
        Bounds[] _boxes;
        int _readAt = -1;

        /// <summary>The shape of a unit's view, read at its first use and again when parts were added or taken.</summary>
        public static UnitBodyShape Of(GameObject view)
        {
            if (!view.TryGetComponent(out UnitBodyShape shape)) shape = view.AddComponent<UnitBodyShape>();
            if (shape._readAt != view.transform.hierarchyCount) shape.Read();
            return shape;
        }

        /// <summary>
        /// Does the ray meet the body? <paramref name="d"/> becomes the way to where
        /// it does. A rod is as thick as <paramref name="thickness"/> times the
        /// height of its figure; a rigid part counts as bigger by
        /// <paramref name="slack"/> metres. A view without either is met.
        /// </summary>
        public bool Meets(Ray ray, float thickness, float slack, ref float d)
        {
            if (_from.Length == 0 && _whole.Length == 0 && _parts.Length == 0) return true;
            float near = float.MaxValue;

            // The height of the figure as it stands (or rides) now, by all but the
            // outermost tenth of its bones at either end: an animation puts a loosed
            // arrow away by throwing its bone far off, and that is no part of the body.
            int shown = 0;
            for (int i = 0; i < _to.Length; i++)
            {
                _shown[i] = _to[i] != null && _from[i] != null && _to[i].gameObject.activeInHierarchy;
                if (!_shown[i]) continue;
                _ends[i] = _to[i].position;
                _heights[shown++] = _ends[i].y;
            }
            if (shown > 0)
            {
                System.Array.Sort(_heights, 0, shown);
                float low = _heights[shown / 10], high = _heights[shown - 1 - shown / 10], tall = Mathf.Max(0.1f, high - low);
                float r = thickness * tall;
                for (int i = 0; i < _to.Length; i++)
                {
                    if (!_shown[i]) continue;
                    Vector3 start = _from[i].position;
                    if ((_ends[i] - start).sqrMagnitude < tall * tall && MeetsRod(ray, start, _ends[i], r, out float at) && at < near) near = at;
                }
            }

            // Of the bodies without bones the tallest that is drawn: a bow hangs on it, somewhere.
            int body = -1;
            for (int i = 0; i < _whole.Length; i++)
                if (_whole[i] != null && _whole[i].enabled && _whole[i].gameObject.activeInHierarchy
                    && (body < 0 || _top[i].y - _foot[i].y > _top[body].y - _foot[body].y)) body = i;
            if (body >= 0 && MeetsRod(ray, transform.TransformPoint(_foot[body]), transform.TransformPoint(_top[body]),
                    _girth[body] * Mathf.Abs(transform.lossyScale.y), out float where) && where < near) near = where;

            for (int i = 0; i < _parts.Length; i++)
            {
                var part = _parts[i];
                if (part == null || !part.enabled || !part.gameObject.activeInHierarchy) continue;
                var place = part.transform;
                var size = _boxes[i];
                var s = place.lossyScale;
                size.Expand(new Vector3(2f * slack / Mathf.Max(1e-4f, Mathf.Abs(s.x)), 2f * slack / Mathf.Max(1e-4f, Mathf.Abs(s.y)), 2f * slack / Mathf.Max(1e-4f, Mathf.Abs(s.z))));
                if (MeetsBox(place.InverseTransformPoint(ray.origin), place.InverseTransformVector(ray.direction), size, out float at) && at < near) near = at;
            }

            if (near == float.MaxValue) return false;
            d = near;
            return true;
        }

        void Read()
        {
            _readAt = transform.hierarchyCount;
            var from = new List<Transform>();
            var to = new List<Transform>();
            var known = new HashSet<Transform>();
            var whole = new List<SkinnedMeshRenderer>();
            var foot = new List<Vector3>();
            var top = new List<Vector3>();
            var girth = new List<float>();
            foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skin.sharedMesh == null || !IsSolid(skin)) continue;
                var bones = skin.bones;
                var own = new HashSet<Transform>(bones);
                foreach (var bone in bones)
                    if (bone != null && bone.parent != null && own.Contains(bone.parent) && known.Add(bone)) { from.Add(bone.parent); to.Add(bone); }
                if (System.Array.Exists(bones, b => b != null)) continue;

                // Its rest shape, in the view's own space.
                var rest = skin.sharedMesh.bounds;
                Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
                for (int k = 0; k < 8; k++)
                {
                    var corner = rest.center + Vector3.Scale(rest.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1));
                    corner = transform.InverseTransformPoint(skin.transform.TransformPoint(corner));
                    min = Vector3.Min(min, corner);
                    max = Vector3.Max(max, corner);
                }
                var middle = (min + max) * 0.5f;
                float half = Mathf.Min(Mathf.Min(max.x - min.x, max.z - min.z), max.y - min.y) * 0.5f;
                whole.Add(skin);
                foot.Add(new Vector3(middle.x, min.y + half, middle.z));
                top.Add(new Vector3(middle.x, max.y - half, middle.z));
                girth.Add(half);
            }
            _whole = whole.ToArray();
            _foot = foot.ToArray();
            _top = top.ToArray();
            _girth = girth.ToArray();
            _from = from.ToArray();
            _to = to.ToArray();
            _ends = new Vector3[_to.Length];
            _shown = new bool[_to.Length];
            _heights = new float[_to.Length];

            var parts = new List<MeshRenderer>();
            var boxes = new List<Bounds>();
            foreach (var part in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!IsSolid(part) || !part.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                parts.Add(part);
                boxes.Add(filter.sharedMesh.bounds);
            }
            _parts = parts.ToArray();
            _boxes = boxes.ToArray();
        }

        /// <summary>Light, smoke, rings and mere shadows are nothing to click on.</summary>
        static bool IsSolid(Renderer r)
            => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly
               && r.sharedMaterial != null
               && r.sharedMaterial.renderQueue <= (int)UnityEngine.Rendering.RenderQueue.GeometryLast + 100;

        static bool MeetsRod(Ray ray, Vector3 a, Vector3 b, float r, out float at)
        {
            // The points nearest to each other on the ray and on the rod.
            Vector3 u = ray.direction, v = b - a, w = ray.origin - a;
            float vv = Vector3.Dot(v, v), uv = Vector3.Dot(u, v), uw = Vector3.Dot(u, w), vw = Vector3.Dot(v, w);
            float den = vv - uv * uv;
            float s = den > 1e-6f ? Mathf.Clamp01((vw - uv * uw) / den) : 0f;
            at = Mathf.Max(0f, s * uv - uw);
            float off = (ray.origin + u * at - (a + v * s)).sqrMagnitude;
            if (off > r * r) return false;
            at = Mathf.Max(0f, at - Mathf.Sqrt(r * r - off));
            return true;
        }

        static bool MeetsBox(Vector3 o, Vector3 dir, Bounds box, out float at)
        {
            float t0 = 0f, t1 = float.MaxValue;
            Vector3 min = box.min, max = box.max;
            at = 0f;
            for (int k = 0; k < 3; k++)
            {
                if (Mathf.Abs(dir[k]) < 1e-9f)
                {
                    if (o[k] < min[k] || o[k] > max[k]) return false;
                    continue;
                }
                float a = (min[k] - o[k]) / dir[k], b = (max[k] - o[k]) / dir[k];
                if (a > b) (a, b) = (b, a);
                if (a > t0) t0 = a;
                if (b < t1) t1 = b;
                if (t0 > t1) return false;
            }
            at = t0;
            return true;
        }
    }
}
