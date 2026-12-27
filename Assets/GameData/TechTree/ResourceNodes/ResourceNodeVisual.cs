// ResourceNodeVisual.cs
// The look of a resource node (docs/Design/Art_Direction.md § 6.7), the same code on
// every map: supplies, iron and veilstone in four versions for each land, painted in
// Blender (tools/blender/resource_nodes), with the ground they stand on and the
// weather of the map. Sits on the root of the node's view.
//
//   which land and weather   ResourceNodeVisual.asset, a row a map
//   which version, which way hashed from the node's network id and place, so it is
//                            the same on every client and after loading a save
//   the model                in true metres inside the node's 4 x 4 m, on the slope
//                            of its ground; supplies turn by quarters, for they fill
//                            their square and leave the middle to the hut
//   the ground               a decal on the terrain alone (TWBResourceBed.shader)
//
// PresentationSpawnSystem builds the view (its partials beside the nodes) and hands
// it over when the node is spent: Collapse. While the curse has it, what it was turned
// into stands in its place (Border/SmallNode/CursedNodeVisual.cs): Take, GiveBack.

using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Rendering
{
    [DisallowMultipleComponent]
    public sealed class ResourceNodeVisual : MonoBehaviour
    {
        /// <summary>Versions of each node (ResourceNodeSet).</summary>
        private const int Versions = 4;
        /// <summary>Nodes of one territory have following ids and so different versions; from one area to the next the count begins elsewhere.</summary>
        private const float AreaMetres = 64f;
        /// <summary>How far from the middle the ground is sampled for the slope, metres: just inside the footprint.</summary>
        private const float SlopeReach = 1.8f;
        /// <summary>The model is set this much into the ground (it reaches a third of a metre down at least).</summary>
        private const float Sunk = 0.04f;

        private static ResourceNodeVisualConfig _cfg;
        private static ResourceNodeVisualConfig Cfg => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<ResourceNodeVisualConfig>());

        private static readonly List<ResourceNodeVisual> _shown = new List<ResourceNodeVisual>();
        /// <summary>The nodes the player sees (the fog switches a view off), for what has to keep clear of them.</summary>
        public static IReadOnlyList<ResourceNodeVisual> Shown => _shown;
        /// <summary>Changes whenever Shown does.</summary>
        public static int ShownVersion { get; private set; }

        private static readonly List<ResourceNodeVisual> _all = new List<ResourceNodeVisual>();
        /// <summary>Every node there is, in the fog or not.</summary>
        public static IReadOnlyList<ResourceNodeVisual> All => _all;
        /// <summary>Changes whenever All does.</summary>
        public static int AllVersion { get; private set; }

        public NodeKind Kind => _kind;
        public int Version => _version;
        /// <summary>The land whose set it wears.</summary>
        public NodeLand Land { get; private set; }
        /// <summary>Where and how the model stands: in true metres, on the slope of its ground.</summary>
        public Transform Model => _model;

        private NodeKind _kind;
        private int _version;
        private float _yaw, _bedYaw;
        private bool _second, _mirrored;               // of the two supply beds, and turned over
        private Transform _model;
        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private DecalProjector _bed;
        private int _terrainVersion;
        private bool _collapsing;

        /// <summary>
        /// The view of a node, or null when its art is not in the project (the caller then draws the old one).
        /// The caller gives the root the entity's transform, a collider and its link.
        /// </summary>
        public static ResourceNodeVisual Spawn(NodeKind kind, Vector3 center, int networkId)
        {
            var cfg = Cfg;
            if (cfg == null) return null;
            var set = ResourceNodeArt.Set(ResourceNodeArt.At(center, cfg).Land);
            if (set == null || set.MeshOf(kind, 0) == null || set.MaterialOf(kind) == null) return null;

            var root = new GameObject(kind.ToString());
            root.transform.position = center;
            var node = root.AddComponent<ResourceNodeVisual>();
            node.Make(kind, center, networkId);
            return node;
        }

        private void Make(NodeKind kind, Vector3 center, int networkId)
        {
            uint area = math.hash(new int2((int)math.floor(center.x / AreaMetres), (int)math.floor(center.z / AreaMetres)));
            var rnd = new Unity.Mathematics.Random(math.hash(new int3(networkId, Mathf.RoundToInt(center.x), Mathf.RoundToInt(center.z))) | 1u);
            _kind = kind;
            _version = (int)(((uint)networkId + (area & 3u)) % Versions);
            float turn = rnd.NextFloat();
            _yaw = kind == NodeKind.Supplies ? Mathf.Floor(turn * 4f) * 90f : turn * 360f;
            _bedYaw = rnd.NextFloat() * 360f;
            _second = rnd.NextBool();
            _mirrored = rnd.NextBool();

            var model = new GameObject("Model");
            _model = model.transform;
            _model.SetParent(transform, false);
            _filter = model.AddComponent<MeshFilter>();
            _renderer = model.AddComponent<MeshRenderer>();
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            var ground = new GameObject("Ground");
            ground.transform.SetParent(transform, false);
            _bed = ground.AddComponent<DecalProjector>();
            _bed.pivot = Vector3.zero;
            _bed.renderingLayerMask = GroundDecals.TerrainDecalLayerBit;
            GroundDecals.EnsureTerrainReceives();

            Stand();
            Dress();
            _all.Add(this);
            AllVersion++;
        }

        private void OnDestroy()
        {
            if (_all.Remove(this)) AllVersion++;
            if (_eaten != null) Destroy(_eaten);
        }

        private void OnEnable()
        {
            if (!_collapsing) { _shown.Add(this); ShownVersion++; }
            if (_model != null && _terrainVersion != TerrainUtility.TerrainVersion) Stand();
        }

        private void OnDisable() => Leave();

        private void Leave()
        {
            if (_shown.Remove(this)) ShownVersion++;
        }

        /// <summary>The slope of the ground at a place: the plane through nine heights of a footprint. middle: from the
        /// ground right there to that plane.</summary>
        public static Quaternion Slope(Vector3 at, out Vector3 middle)
        {
            float mean = 0f, east = 0f, north = 0f;
            for (int i = -1; i <= 1; i++)
                for (int k = -1; k <= 1; k++)
                {
                    float h = TerrainUtility.GetHeight(at.x + i * SlopeReach, at.z + k * SlopeReach);
                    mean += h / 9f;
                    east += i * h / (6f * SlopeReach);
                    north += k * h / (6f * SlopeReach);
                }
            middle = Vector3.up * (mean - TerrainUtility.GetHeight(at.x, at.z));
            return Quaternion.FromToRotation(Vector3.up, new Vector3(-east, 1f, -north).normalized);
        }

        /// <summary>On the slope of its ground.</summary>
        private void Stand()
        {
            _terrainVersion = TerrainUtility.TerrainVersion;
            var slope = Slope(transform.position, out Vector3 middle);
            Vector3 up = slope * Vector3.up;
            _model.localPosition = middle - up * Sunk;
            _model.localRotation = slope * Quaternion.Euler(0f, _yaw, 0f);
            _bed.transform.localPosition = middle;
            _bed.transform.localRotation = Quaternion.LookRotation(-up, slope * Quaternion.Euler(0f, _bedYaw, 0f) * Vector3.forward);
        }

        /// <summary>The set and the weather its map's row names.</summary>
        private void Dress()
        {
            var cfg = Cfg;
            var look = ResourceNodeArt.At(transform.position, cfg);
            var set = ResourceNodeArt.Set(look.Land);
            if (set == null) return;
            Land = look.Land;
            _filter.sharedMesh = set.MeshOf(_kind, _version);
            _renderer.sharedMaterial = ResourceNodeArt.MaterialOf(look, _kind);
            _bed.material = ResourceNodeArt.BedOf(look);
            _bed.enabled = _bed.material != null;
            _bed.size = new Vector3(cfg.bedMetres, cfg.bedMetres, cfg.bedDepth);

            // Its place on the sheet: supplies, supplies again above iron, veilstone.
            Vector2 corner = _kind == NodeKind.Supplies ? new Vector2(_second ? 0.5f : 0f, 0.5f) : new Vector2(_kind == NodeKind.Iron ? 0f : 0.5f, 0f);
            _bed.uvScale = new Vector2(_mirrored ? -0.5f : 0.5f, 0.5f);
            _bed.uvBias = new Vector2(_mirrored ? corner.x + 0.5f : corner.x, corner.y);
        }

        /// <summary>Every node dressed again, after a row of the table was changed while the game runs.</summary>
        public static void DressAll()
        {
            foreach (var node in FindObjectsByType<ResourceNodeVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (node._model != null && !node._collapsing) node.Dress();
            CursedNodeVisual.DressAll();
        }

        // ─── Taken by the curse ───────────────────────────────────────────

        private static readonly int TookId = Shader.PropertyToID("_Took"), TookAtId = Shader.PropertyToID("_TookAt");

        private CursedNodeVisual _taker;
        private Material _eaten;                       // its own while it is being eaten: the others of its kind are whole

        /// <summary>The curse has it: what stands there now is a CursedNodeVisual.</summary>
        public bool Taken => _taker != null;
        /// <summary>Changes whenever a node is taken or given back.</summary>
        public static int TakenVersion { get; private set; }

        /// <summary>The curse eats it, from a place of the model outward (its x and z, the height y, how tall it all is in w).
        /// share: 0 it has just begun .. 1 there is nothing left to draw.</summary>
        public void Take(CursedNodeVisual by, float share, Vector4 from)
        {
            if (_collapsing || _renderer == null) return;
            if (_taker != by) { _taker = by; TakenVersion++; }
            if (share >= 1f)
            {
                Mend();
                _renderer.enabled = false;
                return;
            }
            if (_eaten == null) _renderer.sharedMaterial = _eaten = new Material(_renderer.sharedMaterial);
            _eaten.SetFloat(TookId, Mathf.Max(share, 0.0001f));
            _eaten.SetVector(TookAtId, from);
            _renderer.enabled = true;
        }

        /// <summary>It stands there again, as it was. Only who has it can give it back.</summary>
        public void GiveBack(CursedNodeVisual by)
        {
            if (ReferenceEquals(_taker, null) || !ReferenceEquals(_taker, by)) return;
            _taker = null;
            TakenVersion++;
            if (_renderer == null || _collapsing) return;
            Mend();
            _renderer.enabled = true;
        }

        private void Mend()
        {
            if (_eaten == null) return;
            Destroy(_eaten);
            _eaten = null;
            Dress();
        }

        // ─── Spent ────────────────────────────────────────────────────────

        /// <summary>The node is gone: it sinks into the ground, and the ground closes over it. Owns the view from here on.</summary>
        public void Collapse()
        {
            if (_collapsing) return;
            _collapsing = true;
            // Out of sight there is nothing to see, and its sound would tell on it.
            if (!gameObject.activeInHierarchy) { Destroy(gameObject); return; }
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = false;
            Leave();

            var clips = _kind == NodeKind.Iron ? Cfg.ironShatter : _kind == NodeKind.Veilstone ? Cfg.veilstoneShatter : null;
            if (clips != null && clips.Length > 0)
            {
                // Heard everywhere, like every notice of the player's economy: from the camera's height a sound in the world would be too faint.
                var voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                voice.PlayOneShot(clips[UnityEngine.Random.Range(0, clips.Length)], Cfg.shatterVolume);
            }
            StartCoroutine(Sink());
        }

        private IEnumerator Sink()
        {
            Vector3 from = _model.localPosition;
            float tall = _renderer.bounds.max.y - transform.position.y + 0.2f;
            float took = Mathf.Max(Cfg.collapseSeconds, 0.05f), all = Mathf.Max(Cfg.bedFadeSeconds, took);
            for (float t = 0f; t < all; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / took);
                float shake = 0.04f * Mathf.Sin(t * 47f) * (1f - k);
                _model.localPosition = from + new Vector3(shake, -tall * k * k, shake * 0.6f);
                if (k >= 1f && _renderer.enabled) _renderer.enabled = false;
                _bed.fadeFactor = 1f - Mathf.SmoothStep(0f, 1f, t / all);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
