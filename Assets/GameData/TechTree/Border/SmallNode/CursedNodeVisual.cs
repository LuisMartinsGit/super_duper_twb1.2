// CursedNodeVisual.cs
// The look of a curse node (docs/Design/Art_Direction.md § 6.12): the resource node it
// grew on, taken. Everything about it comes from that node's own view: which land,
// kind and version it is, where it stands, how it is turned and on what slope. It
// grows out of the node from its heart outward while the node is eaten away before it,
// and then stands exactly in its place; destroyed, it falls to pieces and the node
// stands there as it was. Sits on the root of the curse node's view.
//
//   the models      Blender, tools/blender/curse/nodes.py; CursedNodeSet, one a land
//   the shader      TWBCurseNode.shader: growing, breaking, the heart's float and turn
//   the numbers     CursedNodeVisual.asset
//
// A curse node on bare ground (a blight pocket, a tutorial) has no node to be: it is a
// taken veilstone of its land, smaller.
//
// Presentation only. The two are separate entities a cell apart and neither knows of
// the other here; the views find each other. What the player may know decides: the
// node is only hidden while this view is shown, or kept as last seen
// (LastSeenBuildings); in the fog it is the node one remembers.

using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(500)]                       // when the views have been put in their places
    public sealed class CursedNodeVisual : MonoBehaviour
    {
        /// <summary>By this much of its growth nothing of the node is left (TWBResourceNode.shader: Cut).</summary>
        private const float EatenAt = 0.54f;
        /// <summary>From the heart's middle to its tip, and to where a bar over it hangs, metres.</summary>
        private const float ToTip = 0.55f, ToBar = 0.9f;
        /// <summary>How far its pieces fly, metres: it is drawn as long as any of that is on the screen.</summary>
        private const float Scatter = 5f;

        private static readonly int GrownId = Shader.PropertyToID("_Grown"), BrokenId = Shader.PropertyToID("_Broken"), FootId = Shader.PropertyToID("_Foot");

        private static CursedNodeVisualConfig _cfg;
        private static CursedNodeVisualConfig Cfg => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<CursedNodeVisualConfig>());

        private static readonly List<CursedNodeVisual> _all = new List<CursedNodeVisual>();
        /// <summary>Every one there is, in the fog or not.</summary>
        public static IReadOnlyList<CursedNodeVisual> All => _all;
        /// <summary>Changes whenever one comes, goes, or is switched on or off, and when one has found its node.</summary>
        public static int ShownVersion { get; private set; }

        private int _id;
        private ResourceNodeVisual _on;                // the node it grew on; null on bare ground
        private int _looked = -1;                      // ResourceNodeVisual.AllVersion when it was last looked for
        private CursedNodeSet _set;
        private CursedNodeSet.Model _model;
        private Transform _body, _heart;
        private MeshFilter _bodyMesh, _heartMesh;
        private MeshRenderer _bodyDrawn, _heartDrawn;
        private BoxCollider _box;
        private Material _crystal, _light;             // its own while it changes; standing, it shares the set's
        private float _born, _broke = -1f;
        private bool _stands, _gone;

        /// <summary>It has been destroyed and is falling to pieces.</summary>
        public bool Broken => _broke >= 0f;
        /// <summary>There is no resource node under it.</summary>
        public bool OnBareGround => ReferenceEquals(_on, null);
        public Vector3 HeartAt => _heart.position;
        /// <summary>The heart's tip: what marks the node from afar rises from there, and leaves the heart to be seen.</summary>
        public Vector3 TipAt => _heart.position + Vector3.up * (ToTip * _heart.lossyScale.y);
        /// <summary>Where a bar over it hangs.</summary>
        public Vector3 BarAt => _heart.position + Vector3.up * (ToBar * _heart.lossyScale.y);
        /// <summary>The middle of the ground it covers, and how wide that is, metres.</summary>
        public Vector3 FootAt => _body.position;
        public float FootWide => BuildGrid.CellSize * (_on != null ? BuildGrid.ResourceNodeCells : 1f);

        /// <summary>
        /// The view of a curse node, or null when its art is not in the project (the caller then draws the old one).
        /// The caller gives the root the entity's transform and its link.
        /// </summary>
        public static CursedNodeVisual Spawn(Vector3 center, int networkId)
        {
            if (Cfg == null || ResourceNodeArt.Cursed(LandAt(center)) == null) return null;
            var root = new GameObject("Cursed Node");
            root.transform.position = center;
            var node = root.AddComponent<CursedNodeVisual>();
            node.Make(networkId);
            return node;
        }

        /// <summary>The view of a curse node's entity.</summary>
        public static bool TryGet(Entity entity, out CursedNodeVisual node)
        {
            node = null;
            var views = EntityViewManager.Instance;
            return views != null && views.TryGetView(entity, out var view) && view != null && view.TryGetComponent(out node);
        }

        private static NodeLand LandAt(Vector3 place) => ResourceNodeArt.At(place, ComponentConfig.Require<ResourceNodeVisualConfig>()).Land;

        private void Make(int networkId)
        {
            _id = networkId;
            // What is there when a match begins, or a saved one goes on, has stood there for long.
            _born = PresentationState.LoadingOverlayVisible ? float.NegativeInfinity : Time.time;
            _body = Part("Body", transform, out _bodyMesh, out _bodyDrawn);
            _heart = Part("Heart", _body, out _heartMesh, out _heartDrawn);
            _box = PresentationSpawnSystem.FitCellBoxCollider(gameObject, 1f);
            _all.Add(this);
            Find();
            Show();
        }

        private static Transform Part(string name, Transform under, out MeshFilter mesh, out MeshRenderer drawn)
        {
            var part = new GameObject(name);
            part.transform.SetParent(under, false);
            mesh = part.AddComponent<MeshFilter>();
            drawn = part.AddComponent<MeshRenderer>();
            drawn.lightProbeUsage = LightProbeUsage.Off;
            drawn.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return part.transform;
        }

        // ─── What it is, and where ────────────────────────────────────────

        /// <summary>The node under it. Its view may be made after this one, so it is looked for again whenever there are new ones.</summary>
        private void Find()
        {
            _looked = ResourceNodeVisual.AllVersion;
            if (_on != null) return;
            ResourceNodeVisual nearest = null;
            float best = Cfg.nodeReach * Cfg.nodeReach;
            Vector3 at = transform.position;
            foreach (var node in ResourceNodeVisual.All)
            {
                float x = node.transform.position.x - at.x, z = node.transform.position.z - at.z;
                if (x * x + z * z > best) continue;
                best = x * x + z * z;
                nearest = node;
            }
            if (nearest == null && _set != null) return;          // the node is gone, or there never was one: it stays what it is
            _on = nearest;
            ShownVersion++;
            Wear();
            Stand();
        }

        /// <summary>The model that belongs to the node, of the node's land.</summary>
        private void Wear()
        {
            var set = ResourceNodeArt.Cursed(_on != null ? _on.Land : LandAt(transform.position));
            if (set == null) set = ResourceNodeArt.Cursed(LandAt(transform.position));    // that one is there: Spawn has asked
            _set = set;
            var all = set.Of(_on != null ? _on.Kind : NodeKind.Veilstone);
            _model = all[(int)((uint)(_on != null ? _on.Version : _id) % all.Length)];
            _bodyMesh.sharedMesh = _model.mesh;
            _heartMesh.sharedMesh = set.heart;
            _stands = false;
            Drop();
        }

        /// <summary>Exactly where the node stands. The root is where the curse node's own cell is, and turned about.</summary>
        private void Stand()
        {
            transform.hasChanged = false;
            float size = 1f;
            if (_on != null) _body.SetPositionAndRotation(_on.Model.position, _on.Model.rotation);
            else
            {
                size = Cfg.bareSize;
                var slope = ResourceNodeVisual.Slope(transform.position, out Vector3 middle);
                float turn = new Unity.Mathematics.Random(math.hash(new int2(_id, 7)) | 1u).NextFloat() * 360f;
                _body.SetPositionAndRotation(transform.position + middle, slope * Quaternion.Euler(0f, turn, 0f));
            }
            float scale = Mathf.Max(transform.lossyScale.x, 0.001f), tall = (_model.heart.y + ToTip) * size;
            _body.localScale = Vector3.one * (size / scale);
            _heart.localPosition = _model.heart;
            // The click lands on what one sees, up to the heart's tip: the node inside has a box of its own, lower than this.
            _box.size = new Vector3(FootWide, tall, FootWide) / scale;
            _box.center = transform.InverseTransformPoint(_body.position + Vector3.up * (tall * 0.5f));
        }

        /// <summary>Every one dressed again, after the table of maps was changed while the game runs.</summary>
        internal static void DressAll()
        {
            foreach (var node in _all) if (node._broke < 0f) { node.Wear(); node.Stand(); }
        }

        // ─── Coming ───────────────────────────────────────────────────────

        private void OnEnable()
        {
            _stands = false;                                      // it takes the node again
            ShownVersion++;
        }

        private void LateUpdate()
        {
            if (_broke >= 0f) { Fall(); return; }
            if (_looked != ResourceNodeVisual.AllVersion) Find();
            if (transform.hasChanged) Stand();
            if (!_stands) Show();
        }

        private void Show()
        {
            float grown = Mathf.Clamp01((Time.time - _born) / Mathf.Max(Cfg.growSeconds, 0.01f));
            grown *= 2f - grown;                                  // it bursts out, and the heart takes its time
            _stands = grown >= 1f;
            if (_stands) Drop();
            else
            {
                Own();
                _crystal.SetFloat(GrownId, grown);
                _light.SetFloat(GrownId, grown);
            }
            if (_on != null) _on.Take(this, grown < EatenAt ? grown : 1f, new Vector4(_model.heart.x, _model.floor, _model.heart.z, _model.top));
        }

        /// <summary>Its materials for as long as it changes.</summary>
        private void Own()
        {
            if (_crystal != null) return;
            _bodyDrawn.sharedMaterial = _crystal = new Material(_set.crystal);
            _heartDrawn.sharedMaterial = _light = new Material(_set.light);
        }

        private void Drop()
        {
            _bodyDrawn.sharedMaterial = _set.crystal;
            _heartDrawn.sharedMaterial = _set.light;
            if (_crystal != null) Destroy(_crystal);
            if (_light != null) Destroy(_light);
            _crystal = _light = null;
        }

        // ─── Going ────────────────────────────────────────────────────────

        /// <summary>It has been destroyed: it falls to pieces, and the node it had is free.</summary>
        public void Break()
        {
            if (_broke >= 0f) return;
            _broke = Time.time;
            _box.enabled = false;
            if (_on != null) _on.GiveBack(this);
            Own();
            _light.SetFloat(FootId, -_model.heart.y);
            foreach (var part in new[] { _bodyDrawn, _heartDrawn })
            {
                var room = part.localBounds;
                room.Expand(Scatter * 2f);
                part.localBounds = room;
            }
            if (Cfg.shatter == null || Cfg.shatter.Length == 0 || !gameObject.activeInHierarchy) return;
            // Heard everywhere, as a spent node is: from the camera's height a sound in the world would be too faint.
            var voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            voice.PlayOneShot(Cfg.shatter[UnityEngine.Random.Range(0, Cfg.shatter.Length)], Cfg.shatterVolume);
        }

        /// <summary>Its entity is no more. Owns the view from here on.</summary>
        public void Gone()
        {
            _gone = true;
            // Out of sight there is nothing to see, and its sound would tell on it.
            if (!gameObject.activeInHierarchy) { Destroy(gameObject); return; }
            Break();
        }

        private void Fall()
        {
            float since = Time.time - _broke;
            if (since < Cfg.fallSeconds)
            {
                _crystal.SetFloat(BrokenId, Mathf.Max(since, 0.0001f));
                _light.SetFloat(BrokenId, Mathf.Max(since, 0.0001f));
            }
            else if (_gone) Destroy(gameObject);
            else _bodyDrawn.enabled = _heartDrawn.enabled = false;
        }

        private void OnDisable()
        {
            ShownVersion++;
            // Hidden by the fog: what one knows of the place is the node. Switched off by itself it is a
            // memory of a curse node that fell out of sight, and covers the node until the place is seen.
            if (_on != null && !gameObject.activeInHierarchy) _on.GiveBack(this);
            // One that was seen to break is no memory: its pieces do not hang in the air until then.
            if (_broke >= 0f) _bodyDrawn.enabled = _heartDrawn.enabled = false;
        }

        private void OnDestroy()
        {
            _all.Remove(this);
            ShownVersion++;
            if (!ReferenceEquals(_on, null)) _on.GiveBack(this);
            if (_crystal != null) Destroy(_crystal);
            if (_light != null) Destroy(_light);
        }
    }
}
