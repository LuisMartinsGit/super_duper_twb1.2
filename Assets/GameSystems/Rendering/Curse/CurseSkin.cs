// CurseSkin.cs
// What stands in the curse is engulfed by it (docs/Design/Art_Direction.md
// § 6.6). Ground, water and the savannah kit seal themselves, in their own
// shaders. This does it for the things that cannot:
//   the terrain's tree instances: every tree, bush, boulder and cliff of the
//       maps that are not dressed as a savannah
//   buildings, resource nodes and the monument
// Each gets a shell, its own meshes drawn once more with TWB/Curse/Skin (trees
// whole, buildings from the foot up), and clusters of real crystal round its
// foot, from the kit CurseGrowth plants with.
// Units are never sealed: a pattern fixed to the world would crawl over them.
//
// Drawn from here (CurseDraws), without touching a prefab, a material or a
// GameObject. Presentation only: it reads the simulation and changes nothing.

using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.World.Terrain;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.Rendering
{
    [DefaultExecutionOrder(2003)]   // after CurseField, which mounts it
    public sealed class CurseSkin : MonoBehaviour
    {
        private const int Directions = 16;             // a foot is known by how far it reaches in each
        private const float FootHeight = 1f;           // metres above the ground that count as foot
        private const int FootKind = 4;                // TWBCurseCrystal.shader, _CurseKind
        private static readonly int KindId = Shader.PropertyToID("_SkinKind"), SealedId = Shader.PropertyToID("_Sealed");
        private static readonly int CrystalKindId = Shader.PropertyToID("_CurseKind");

        /// <summary>One mesh of a tree prototype, and where it sits in the prefab.</summary>
        private struct Part { public Mesh Mesh; public Matrix4x4 At; }

        private struct TreeKind
        {
            public List<Part> Parts;
            public bool Sized;                         // the terrain turns it and scales it
            public Foot Foot;
        }

        /// <summary>How far a thing reaches round its middle, metres, and how tall it is.</summary>
        private struct Foot { public float[] Reach; public float Tall; }

        /// <summary>What surrounds the trees of a square of the field, or a building. A shell's kind is its submesh.</summary>
        private class Shell
        {
            public readonly List<CurseDraws.Pieces> Skin = new List<CurseDraws.Pieces>(), Clusters = new List<CurseDraws.Pieces>();
        }

        private sealed class Stand : Shell
        {
            public GameObject View;
            public bool Seen;                          // still there, still in the curse
            public bool Shown;                         // not in the fog
        }

        private static readonly ComponentType[] BuildingTypes =
        {
            ComponentType.ReadOnly<PresentationId>(), ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<BuildingTag>(),
        };
        private static readonly ComponentType[] SupplyTypes =
        {
            ComponentType.ReadOnly<PresentationId>(), ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<SupplyNodeTag>(),
        };
        private static readonly ComponentType[] IronTypes =
        {
            ComponentType.ReadOnly<PresentationId>(), ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<IronDepositState>(),
        };
        private static readonly ComponentType[] MonumentTypes =
        {
            ComponentType.ReadOnly<PresentationId>(), ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<MonumentTag>(),
        };
        private CachedEntityQuery _buildings, _supplies, _irons, _monuments;

        private CurseSkinConfig _cfg;
        private CurseSkinConfig Cfg => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<CurseSkinConfig>());
        private CurseGrowthConfig _kit;
        private CurseGrowthConfig Kit => _kit != null ? _kit : (_kit = ComponentConfig.Require<CurseGrowthConfig>());

        private Material _treeSkin, _standSkin;
        private MaterialPropertyBlock _atTheFoot;
        private Shell[] _trees;                        // by the field's squares
        private bool[] _cursed;
        private int[] _order;
        private int _version = -1;
        private readonly CurseDraws _treeShells = new CurseDraws(), _standShells = new CurseDraws();
        private readonly CurseDraws _treeClusters = new CurseDraws(), _standClusters = new CurseDraws();
        private readonly Dictionary<Entity, Stand> _stands = new Dictionary<Entity, Stand>();
        private readonly List<Entity> _gone = new List<Entity>();
        private readonly Dictionary<(Mesh, int), List<Matrix4x4>> _sorted = new Dictionary<(Mesh, int), List<Matrix4x4>>();
        private readonly Dictionary<Material, bool> _solid = new Dictionary<Material, bool>();
        private readonly List<Material> _materials = new List<Material>();
        private readonly HashSet<Renderer> _farOnes = new HashSet<Renderer>();
        private bool _changed;
        private int _turn;
        private float _nextLook;
        private int _taken;                            // ResourceNodeVisual.TakenVersion at the last look

        private void OnDestroy()
        {
            if (_treeSkin != null) Destroy(_treeSkin);
            if (_standSkin != null) Destroy(_standSkin);
        }

        private void LateUpdate()
        {
            var field = CurseField.Instance;
            if (field == null || !field.Live || Cfg == null || _cfg.material == null || Kit == null || _kit.material == null) return;
            if (_treeSkin == null)
            {
                _treeSkin = new Material(_cfg.material) { name = "Curse Skin (trees)", enableInstancing = true };
                _standSkin = new Material(_cfg.material) { name = "Curse Skin (buildings)", enableInstancing = true };
                _treeSkin.SetFloat(KindId, 0f);
                _standSkin.SetFloat(KindId, 1f);
                _atTheFoot = new MaterialPropertyBlock();
                _atTheFoot.SetFloat(CrystalKindId, FootKind);
            }
            if (_trees == null || _trees.Length != field.ChunksX * field.ChunksZ)
            {
                if (field.Busy) return;
                FindTrees(field);
            }
            if ((Time.unscaledTime >= _nextLook || _taken != ResourceNodeVisual.TakenVersion) && !field.Busy)
            {
                _nextLook = Time.unscaledTime + _cfg.lookEvery;
                _taken = ResourceNodeVisual.TakenVersion;
                LookAtBuildings();
            }
            FollowTrees(field);
            FollowBuildings();

            Draw(_treeShells, _treeSkin);
            Draw(_standShells, _standSkin);
            DrawClusters(_treeClusters);
            DrawClusters(_standClusters);
        }

        private static void Draw(CurseDraws shells, Material skin)
        {
            foreach (var p in shells.All)
            {
                var how = new RenderParams(skin) { worldBounds = p.Bounds, receiveShadows = true, shadowCastingMode = ShadowCastingMode.Off };
                Graphics.RenderMeshInstanced(how, p.Mesh, p.Kind, p.At);
            }
        }

        private void DrawClusters(CurseDraws clusters)
        {
            foreach (var p in clusters.All)
            {
                var how = new RenderParams(_kit.material)
                {
                    worldBounds = p.Bounds,
                    matProps = _atTheFoot,
                    receiveShadows = true,
                    shadowCastingMode = _kit.bigCastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                };
                Graphics.RenderMeshInstanced(how, p.Mesh, 0, p.At);
            }
        }

        private void Sort(Mesh mesh, int kind, Matrix4x4 at)
        {
            if (!_sorted.TryGetValue((mesh, kind), out var list)) _sorted[(mesh, kind)] = list = new List<Matrix4x4>();
            list.Add(at);
        }

        /// <summary>Hand over what Sort gathered, mesh by mesh.</summary>
        private void Flush(List<CurseDraws.Pieces> into)
        {
            foreach (var pair in _sorted)
            {
                if (pair.Value.Count == 0) continue;
                into.Add(new CurseDraws.Pieces(pair.Key.Item1, pair.Key.Item2, pair.Value.ToArray()));
                pair.Value.Clear();
            }
        }

        // ─── Trees ────────────────────────────────────────────────────────

        private void FollowTrees(CurseField field)
        {
            if (field.Version == _version) return;
            _version = field.Version;
            bool changed = false;
            for (int c = 0; c < _trees.Length; c++)
            {
                bool cursed = _trees[c] != null && field.ChunkCursed(c);
                changed |= cursed != _cursed[c];
                _cursed[c] = cursed;
            }
            if (!changed) return;
            _treeShells.Begin();
            _treeClusters.Begin();
            foreach (int c in _order)
            {
                if (!_cursed[c]) continue;
                foreach (var pieces in _trees[c].Skin) _treeShells.Add(pieces);
                foreach (var pieces in _trees[c].Clusters) _treeClusters.Add(pieces);
            }
            _treeShells.End();
            _treeClusters.End();
        }

        private void FindTrees(CurseField field)
        {
            int count = field.ChunksX * field.ChunksZ;
            _trees = new Shell[count];
            _cursed = new bool[count];
            _order = CurseDraws.Order(field.ChunksX, field.ChunksZ);
            _treeShells.Begin();
            _treeClusters.Begin();
            _version = -1;
            var terrain = TerrainUtility.GetActiveTerrain();
            var data = terrain != null ? terrain.terrainData : null;
            if (data == null || data.treeInstanceCount == 0) return;

            var kinds = new TreeKind[data.treePrototypes.Length];
            for (int k = 0; k < kinds.Length; k++) kinds[k] = KindOf(data.treePrototypes[k].prefab);

            Vector3 origin = terrain.transform.position, size = data.size;
            var inSquares = new List<TreeInstance>[count];
            foreach (var tree in data.treeInstances)
            {
                Vector3 at = origin + Vector3.Scale(tree.position, size);
                int c = kinds[tree.prototypeIndex].Parts.Count > 0 ? field.ChunkAt(at.x, at.z) : -1;
                if (c >= 0) (inSquares[c] ??= new List<TreeInstance>()).Add(tree);
            }
            for (int c = 0; c < count; c++)
            {
                if (inSquares[c] == null) continue;
                _trees[c] = new Shell();
                foreach (var tree in inSquares[c])
                {
                    var kind = kinds[tree.prototypeIndex];
                    Vector3 at = origin + Vector3.Scale(tree.position, size);
                    var stands = kind.Sized
                        ? Matrix4x4.TRS(at, Quaternion.Euler(0f, tree.rotation * Mathf.Rad2Deg, 0f), new Vector3(tree.widthScale, tree.heightScale, tree.widthScale))
                        : Matrix4x4.Translate(at);
                    foreach (var part in kind.Parts)
                        for (int s = 0; s < part.Mesh.subMeshCount; s++) Sort(part.Mesh, s, stands * part.At);
                }
                Flush(_trees[c].Skin);
                foreach (var tree in inSquares[c])
                {
                    var kind = kinds[tree.prototypeIndex];
                    float turned = kind.Sized ? tree.rotation * Mathf.Rad2Deg : 0f;
                    Surround(origin + Vector3.Scale(tree.position, size), Quaternion.Euler(0f, turned, 0f), kind.Foot, kind.Sized ? tree.widthScale : 1f);
                }
                Flush(_trees[c].Clusters);
            }
        }

        private TreeKind KindOf(GameObject prefab)
        {
            var kind = new TreeKind { Parts = new List<Part>() };
            if (prefab == null) return kind;
            // The terrain turns and scales only trees with levels of detail. Of the
            // others it tells their shader (_TreeInstanceScale), and only Unity's own
            // Nature shaders listen: ours stand as they were made, whatever was planted.
            kind.Sized = prefab.GetComponentInChildren<LODGroup>(true) != null;
            FindFarOnes(prefab);
            Matrix4x4 home = prefab.transform.worldToLocalMatrix;
            // A prefab that is not in a scene counts as inactive as a whole.
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || !filter.gameObject.activeSelf || !filter.TryGetComponent<MeshRenderer>(out var r) || !r.enabled || _farOnes.Contains(r)) continue;
                kind.Parts.Add(new Part { Mesh = filter.sharedMesh, At = home * filter.transform.localToWorldMatrix });
            }
            kind.Foot = FootOf(kind.Parts);
            return kind;
        }

        /// <summary>A trunk is slim under its crown, a boulder is not: asked of the corners near the ground.</summary>
        private static Foot FootOf(List<Part> parts)
        {
            var foot = new Foot { Reach = new float[Directions] };
            foreach (var part in parts)
            {
                foot.Tall = Mathf.Max(foot.Tall, part.At.MultiplyPoint3x4(part.Mesh.bounds.max).y);
                if (!part.Mesh.isReadable)
                {
                    float r = Mathf.Min(part.Mesh.bounds.extents.x, part.Mesh.bounds.extents.z) * 0.5f;
                    for (int i = 0; i < Directions; i++) foot.Reach[i] = Mathf.Max(foot.Reach[i], r);
                    continue;
                }
                foreach (var corner in part.Mesh.vertices)
                {
                    Vector3 p = part.At.MultiplyPoint3x4(corner);
                    if (p.y > FootHeight) continue;
                    int i = Mathf.RoundToInt(Mathf.Atan2(p.z, p.x) / (2f * Mathf.PI) * Directions);
                    i = (i + Directions) % Directions;
                    foot.Reach[i] = Mathf.Max(foot.Reach[i], new Vector2(p.x, p.z).magnitude);
                }
            }
            // Where no corner lies, half of what its neighbours reach.
            for (int round = 0; round < 3; round++)
            {
                var known = (float[])foot.Reach.Clone();
                for (int i = 0; i < Directions; i++)
                    if (known[i] <= 0f) foot.Reach[i] = 0.7f * Mathf.Max(known[(i + 1) % Directions], known[(i + Directions - 1) % Directions]);
            }
            return foot;
        }

        /// <summary>Clusters out of the ground round a foot, up against the thing. Always the same ones for the same place.</summary>
        private void Surround(Vector3 middle, Quaternion turned, Foot foot, float scale)
        {
            if (_kit.spires.Length == 0) return;
            var rnd = new Unity.Mathematics.Random(math.hash(new float2(middle.x, middle.z)) | 1u);
            Vector2 Rim(int i)
            {
                float angle = i % Directions * (2f * Mathf.PI / Directions);
                return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (foot.Reach[i % Directions] * scale);
            }
            float round = 0f;
            for (int i = 0; i < Directions; i++) round += Vector2.Distance(Rim(i), Rim(i + 1));
            int count = Mathf.Clamp(Mathf.RoundToInt(round / _cfg.footSpacing), 2, 48);
            float water = WaterPlane.Instance != null ? WaterPlane.Instance.waterLevel - 0.35f : float.NegativeInfinity;
            float grown = Mathf.Lerp(0.7f, 1.25f, Mathf.InverseLerp(1.5f, 9f, foot.Tall * scale));

            float gone = 0f;
            int side = 0;
            for (int i = 0; i < count; i++)
            {
                float along = (i + rnd.NextFloat()) / count * round, roll = rnd.NextFloat(), r = rnd.NextFloat(), yaw = rnd.NextFloat() * 360f;
                int pick = rnd.NextInt(1 << 20);
                float length = Vector2.Distance(Rim(side), Rim(side + 1));
                while (side < Directions - 1 && gone + length < along)
                {
                    gone += length;
                    side++;
                    length = Vector2.Distance(Rim(side), Rim(side + 1));
                }
                if (roll > _cfg.footShare) continue;
                float size = Mathf.Lerp(_cfg.footSize.x, _cfg.footSize.y, r * r) * grown;
                Vector2 p = Vector2.Lerp(Rim(side), Rim(side + 1), length > 0.001f ? (along - gone) / length : 0f);
                p += p.normalized * (size * 0.35f);
                Vector3 at = middle + turned * new Vector3(p.x, 0f, p.y);
                at.y = Mathf.Max(TerrainUtility.GetHeight(at.x, at.z), water) - _kit.sink;
                Sort(_kit.spires[pick % _kit.spires.Length], 0, Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one * size));
            }
        }

        // ─── Buildings, nodes, the monument ───────────────────────────────

        private void FollowBuildings()
        {
            foreach (var stand in _stands.Values)
            {
                bool shown = stand.View != null && stand.View.activeInHierarchy;
                if (shown == stand.Shown) continue;
                stand.Shown = shown;
                _changed = true;
            }
            if (!_changed) return;
            _changed = false;
            _standShells.Begin();
            _standClusters.Begin();
            foreach (var stand in _stands.Values)
            {
                if (!stand.Shown) continue;
                foreach (var pieces in stand.Skin) _standShells.Add(pieces);
                foreach (var pieces in stand.Clusters) _standClusters.Add(pieces);
            }
            _standShells.End();
            _standClusters.End();
        }

        private void LookAtBuildings()
        {
            var world = EntityWorld.DefaultGameObjectInjectionWorld;
            var views = EntityViewManager.Instance;
            foreach (var stand in _stands.Values) stand.Seen = false;
            if (world != null && world.IsCreated && views != null)
            {
                var em = world.EntityManager;
                Look(em, views, _buildings.Get(em, BuildingTypes));
                Look(em, views, _supplies.Get(em, SupplyTypes));
                Look(em, views, _irons.Get(em, IronTypes));
                Look(em, views, _monuments.Get(em, MonumentTypes));
            }
            _gone.Clear();
            foreach (var pair in _stands) if (!pair.Value.Seen) _gone.Add(pair.Key);
            foreach (var e in _gone) _stands.Remove(e);
            _changed |= _gone.Count > 0;

            // A view changes when its building goes up an age or takes damage: one is looked over again each time.
            int turn = _stands.Count > 0 ? _turn++ % _stands.Count : -1;
            foreach (var stand in _stands.Values)
                if (turn-- == 0) { Gather(stand, stand.View); break; }
        }

        private void Look(EntityManager em, EntityViewManager views, EntityQuery query)
        {
            if (query.IsEmpty) return;
            query.CompleteDependency();
            var entities = query.ToEntityArray(Allocator.Temp);
            var places = query.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                var e = entities[i];
                float3 at = places[i].Position;
                if (!Reached(at.x, at.z)) continue;
                // The curse's own things are crystal already.
                if (em.HasComponent<BorderMainNodeTag>(e) || em.HasComponent<SmallNodeTag>(e) || em.HasComponent<VeilstoneOutcroppingTag>(e)) continue;
                if (em.HasComponent<BuildingTag>(e) && em.HasComponent<FactionTag>(e) && em.GetComponentData<FactionTag>(e).Value == Faction.Border) continue;
                if (!views.TryGetView(e, out var view) || view == null) continue;
                // Nor what it has taken: that is crystal through and through (CursedNodeVisual.cs).
                if (view.TryGetComponent<ResourceNodeVisual>(out var node) && node.Taken) continue;

                if (!_stands.TryGetValue(e, out var stand)) _stands[e] = stand = new Stand();
                stand.Seen = true;
                if (stand.View != view) Gather(stand, view);
            }
            places.Dispose();
            entities.Dispose();
        }

        private bool Reached(float x, float z)
        {
            float r = _cfg.buildingReach;
            return CurseField.DrawnDistance(x, z) > -r
                || CurseField.DrawnDistance(x + r, z) > 0f || CurseField.DrawnDistance(x - r, z) > 0f
                || CurseField.DrawnDistance(x, z + r) > 0f || CurseField.DrawnDistance(x, z - r) > 0f;
        }

        /// <summary>The solid meshes of a view that the shell can reach, from the foot up, and the clusters round it.</summary>
        private void Gather(Stand stand, GameObject view)
        {
            stand.View = view;
            stand.Skin.Clear();
            stand.Clusters.Clear();
            _changed = true;
            if (view == null) return;
            FindFarOnes(view);
            Vector3 at = view.transform.position;
            var turned = Quaternion.Euler(0f, view.transform.eulerAngles.y, 0f);
            var back = Quaternion.Inverse(turned);
            Vector3 lo = Vector3.one * float.MaxValue, hi = -lo;
            float top = at.y + _standSkin.GetVector(SealedId).y + 1f, tall = 0f;
            foreach (var filter in view.GetComponentsInChildren<MeshFilter>(false))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || !filter.TryGetComponent<MeshRenderer>(out var r) || !r.enabled || _farOnes.Contains(r)) continue;
                r.GetSharedMaterials(_materials);
                bool solid = false;
                for (int s = 0; s < mesh.subMeshCount && s < _materials.Count; s++)
                {
                    if (!Solid(_materials[s])) continue;
                    solid = true;
                    if (r.bounds.min.y <= top) Sort(mesh, s, r.localToWorldMatrix);
                }
                if (!solid) continue;
                tall = Mathf.Max(tall, r.bounds.max.y - at.y);
                if (r.bounds.min.y > at.y + FootHeight) continue;
                for (int c = 0; c < 8; c++)
                {
                    var corner = Vector3.Scale(r.localBounds.extents, new Vector3((c & 1) * 2 - 1, (c >> 1 & 1) * 2 - 1, (c >> 2 & 1) * 2 - 1));
                    Vector3 p = back * (r.localToWorldMatrix.MultiplyPoint3x4(r.localBounds.center + corner) - at);
                    lo = Vector3.Min(lo, p);
                    hi = Vector3.Max(hi, p);
                }
            }
            Flush(stand.Skin);
            if (lo.x >= hi.x) return;
            Vector3 middle = (lo + hi) * 0.5f, half = (hi - lo) * 0.5f;
            var foot = new Foot { Reach = new float[Directions], Tall = tall };
            for (int i = 0; i < Directions; i++)
            {
                float angle = i * (2f * Mathf.PI / Directions);
                foot.Reach[i] = Mathf.Min(half.x / Mathf.Max(Mathf.Abs(Mathf.Cos(angle)), 0.001f), half.z / Mathf.Max(Mathf.Abs(Mathf.Sin(angle)), 0.001f));
            }
            Surround(at + turned * new Vector3(middle.x, 0f, middle.z), turned, foot, 1f);
            Flush(stand.Clusters);
        }

        /// <summary>The renderers that only take over when a thing is far off, for all of its levels of
        /// detail are there and switched on at any time.</summary>
        private void FindFarOnes(GameObject of)
        {
            _farOnes.Clear();
            foreach (var group in of.GetComponentsInChildren<LODGroup>(true))
            {
                var levels = group.GetLODs();
                for (int l = 1; l < levels.Length; l++) _farOnes.UnionWith(levels[l].renderers);
                if (levels.Length > 0) _farOnes.ExceptWith(levels[0].renderers);
            }
        }

        /// <summary>Not leaves, not glass or smoke, and not a building still fading in.</summary>
        private bool Solid(Material material)
        {
            if (material == null) return false;
            if (!_solid.TryGetValue(material, out bool solid))
                _solid[material] = solid = material.renderQueue <= (int)RenderQueue.GeometryLast
                    && material.shader.name.IndexOf("Dissolve", System.StringComparison.Ordinal) < 0
                    && material.shader.name.IndexOf("Foliage", System.StringComparison.Ordinal) < 0;
            return solid;
        }
    }
}
