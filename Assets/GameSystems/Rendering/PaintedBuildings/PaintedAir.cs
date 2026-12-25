// PaintedAir.cs
// Smoke, dust and the fires of damage of all painted buildings together
// (docs/Design/Art_Direction.md § 6.8). A building that burns, falls or goes up
// says every frame which puffs and flames it has; at the end of the frame they
// become two meshes, the puffs sorted far to near over all buildings. The fires a
// building has while it is whole are part of its model.
//
// Presentation only. Nothing is kept from frame to frame, so a building the fog
// hides takes its smoke with it.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheWaningBorder.Rendering
{
    [DefaultExecutionOrder(2000)]
    public sealed class PaintedAir : MonoBehaviour
    {
        /// <summary>One puff, in the world.</summary>
        public struct Puff
        {
            public Vector3 Place;
            public float Size, Turn, Mirror, Picture, Glow, Height;
            /// <summary>Colour; alpha: how thick, 2 more for dust (TWBPaintedSmoke.shader).</summary>
            public Vector4 Colour;
        }

        /// <summary>One flame, in the world: its foot, how wide and high, which picture, mirrored, how bright.</summary>
        public struct Flame
        {
            public Vector3 Place;
            public float Width, Height, Picture, Mirror, Glow;
        }

        private const int MostPuffs = 4096, MostFlames = 2048;

        private static PaintedAir _air;
        private static readonly List<Puff> _puffs = new List<Puff>(512);
        private static readonly List<Flame> _flames = new List<Flame>(256);

        private Mesh _smoke, _fire;
        private MeshRenderer _smokeRenderer, _fireRenderer;
        private Puff[] _sorted = new Puff[512];
        private float[] _depth = new float[512];
        private SmokeCorner[] _smokeCorners = new SmokeCorner[2048];
        private FlameCorner[] _flameCorners = new FlameCorner[1024];
        private int _smokeRoom, _flameRoom;

        private struct SmokeCorner { public Vector3 Place; public Vector4 Corner, Nature, Colour; }
        private struct FlameCorner { public Vector3 Place; public Vector4 Corner, Nature; }

        private static readonly Vector2[] Corners = { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin()
        {
            _air = null;
            _puffs.Clear();
            _flames.Clear();
        }

        public static void Add(in Puff puff)
        {
            if (_puffs.Count < MostPuffs) _puffs.Add(puff);
            Need();
        }

        public static void Add(in Flame flame)
        {
            if (_flames.Count < MostFlames) _flames.Add(flame);
            Need();
        }

        private static void Need()
        {
            if (_air != null) return;
            var cfg = PaintedBuildingArt.Config;
            if (cfg == null || cfg.smoke == null || cfg.flame == null) return;
            var go = new GameObject("Painted Air");
            _air = go.AddComponent<PaintedAir>();
            _air.Make(cfg);
        }

        private void Make(PaintedBuildingArtConfig cfg)
        {
            _smokeRenderer = Part("Smoke And Dust", cfg.smoke, out _smoke);
            _fireRenderer = Part("Fire", cfg.flame, out _fire);
        }

        private MeshRenderer Part(string name, Material material, out Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.enabled = false;
            return r;
        }

        private void OnDestroy()
        {
            if (_smoke != null) Destroy(_smoke);
            if (_fire != null) Destroy(_fire);
            if (_air == this) _air = null;
        }

        private void LateUpdate()
        {
            Smoke();
            Fire();
            _puffs.Clear();
            _flames.Clear();
        }

        private const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;

        private void Smoke()
        {
            int n = _puffs.Count;
            _smokeRenderer.enabled = n > 0;
            if (n == 0) return;
            if (_sorted.Length < n)
            {
                Array.Resize(ref _sorted, Mathf.NextPowerOfTwo(n));
                Array.Resize(ref _depth, _sorted.Length);
                Array.Resize(ref _smokeCorners, _sorted.Length * 4);
            }
            var cam = TheWaningBorder.Core.PresentationState.GameplayCamera;
            if (cam == null) cam = Camera.main;
            Vector3 eye = cam != null ? cam.transform.position : Vector3.zero, ahead = cam != null ? cam.transform.forward : Vector3.down;
            for (int i = 0; i < n; i++)
            {
                _sorted[i] = _puffs[i];
                _depth[i] = -Vector3.Dot(_sorted[i].Place - eye, ahead);
            }
            Array.Sort(_depth, _sorted, 0, n);

            var room = new Bounds(_sorted[0].Place, Vector3.zero);
            for (int i = 0; i < n; i++)
            {
                ref var p = ref _sorted[i];
                room.Encapsulate(new Bounds(p.Place, Vector3.one * p.Size * 1.5f));
                var nature = new Vector4(p.Mirror, p.Picture, p.Glow, p.Height);
                for (int k = 0; k < 4; k++)
                    _smokeCorners[i * 4 + k] = new SmokeCorner { Place = p.Place, Corner = new Vector4(Corners[k].x, Corners[k].y, p.Size, p.Turn), Nature = nature, Colour = p.Colour };
            }
            if (_smokeRoom < n)
            {
                _smokeRoom = Mathf.NextPowerOfTwo(Mathf.Max(n, 128));
                _smoke.SetVertexBufferParams(_smokeRoom * 4,
                    new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4));
                Cards(_smoke, _smokeRoom);
            }
            _smoke.SetVertexBufferData(_smokeCorners, 0, 0, n * 4, 0, Quiet);
            _smoke.SetSubMesh(0, new SubMeshDescriptor(0, n * 6) { bounds = room, vertexCount = n * 4 }, Quiet);
            _smoke.bounds = room;
        }

        private void Fire()
        {
            int n = _flames.Count;
            _fireRenderer.enabled = n > 0;
            if (n == 0) return;
            if (_flameCorners.Length < n * 4) Array.Resize(ref _flameCorners, Mathf.NextPowerOfTwo(n) * 4);
            var room = new Bounds(_flames[0].Place, Vector3.zero);
            for (int i = 0; i < n; i++)
            {
                var f = _flames[i];
                room.Encapsulate(new Bounds(f.Place + Vector3.up * f.Height * 0.5f, new Vector3(f.Width, f.Height, f.Width) * 1.3f));
                var nature = new Vector4(f.Picture, f.Mirror, f.Glow, 0f);
                for (int k = 0; k < 4; k++)
                    _flameCorners[i * 4 + k] = new FlameCorner { Place = f.Place, Corner = new Vector4(Corners[k].x, Corners[k].y + 0.5f, f.Width, f.Height), Nature = nature };
            }
            if (_flameRoom < n)
            {
                _flameRoom = Mathf.NextPowerOfTwo(Mathf.Max(n, 64));
                _fire.SetVertexBufferParams(_flameRoom * 4,
                    new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4));
                Cards(_fire, _flameRoom);
            }
            _fire.SetVertexBufferData(_flameCorners, 0, 0, n * 4, 0, Quiet);
            _fire.SetSubMesh(0, new SubMeshDescriptor(0, n * 6) { bounds = room, vertexCount = n * 4 }, Quiet);
            _fire.bounds = room;
        }

        private static void Cards(Mesh mesh, int n)
        {
            var triangles = new int[n * 6];
            for (int i = 0; i < n; i++)
                for (int k = 0; k < 6; k++) triangles[i * 6 + k] = i * 4 + (k == 0 || k == 3 ? 0 : k == 1 ? 1 : k == 2 || k == 4 ? 2 : 3);
            mesh.SetIndexBufferParams(triangles.Length, IndexFormat.UInt32);
            mesh.SetIndexBufferData(triangles, 0, 0, triangles.Length, Quiet);
            mesh.subMeshCount = 1;
        }
    }
}
