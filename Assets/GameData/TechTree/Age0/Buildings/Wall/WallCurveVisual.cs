// WallCurveVisual.cs
// Owns a curved segment's swept mesh: builds it from the segment's
// WallCurvePoint buffer, raises it with the cells' construction progress,
// rebuilds it when a cell dies so the breach shows, and re-clads it when the
// faction's wall level changes (docs/Design/Age_1_Alanthor.md § The three
// wall levels). A cell that became a GATE counts as open: the gatehouse is
// one structure three modules wide and draws its own masonry. Polls the sim
// four times a second; nothing per frame.
//
// The AUTHORED curtain module for the level (WallModuleArt.asset, the only
// source of wall art — docs/Design/Art_Direction.md § 13) is baked along the
// curve by WallArtMesh, one mesh per segment, with the art's materials. An
// empty slot draws nothing and is reported as missing art.
//
// A cell UNDER CONSTRUCTION is not in the baked mesh (2026-12-08): it is a
// SITE of its own — one copy of the curtain prefab on the cell, playing the
// prefab's authored build ("N [effect] - name" groups,
// BuildingConstructionSequence) over that cell's own progress, every frame.
// The cells build one at a time (AlanthorWall.ChainConstruction), so the
// wall goes up piece by piece; a finished cell joins the bake and its site
// goes. Art without groups rises as a whole instead.
//
// PAINTED art (Art_Direction.md § 6.8) is not baked at all: this only says
// where the line and the cells are, and PaintedWallRun draws every cell.

using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed class WallCurveVisual : MonoBehaviour
    {
        public Entity Segment;

        const float PollSeconds = 0.25f;
        /// <summary>Segment mesh rebuilds allowed per frame across ALL walls.
        /// A faction-wide level-up re-clads every segment at once; spread
        /// over frames it is a ripple instead of one long hitch.</summary>
        const int MaxRebuildsPerFrame = 12;
        static int _budgetFrame = -1;
        static int _rebuildsThisFrame;

        static bool TakeRebuildBudget()
        {
            if (_budgetFrame != Time.frameCount) { _budgetFrame = Time.frameCount; _rebuildsThisFrame = 0; }
            if (_rebuildsThisFrame >= MaxRebuildsPerFrame) return false;
            _rebuildsThisFrame++;
            return true;
        }
        bool _rebuildPending;

        MeshFilter _filter;
        MeshRenderer _renderer;
        Mesh _mesh;
        readonly List<float3> _curve = new List<float3>();
        readonly List<Entity> _cells = new List<Entity>();
        /// <summary>Per cell, how much of the curve it leaves open
        /// (WallOpenings): &lt; 0 solid curtain, 0 a breach, &gt; 0 the
        /// half-length of a piece that draws its own masonry.</summary>
        readonly List<float> _openHalf = new List<float>();
        readonly List<float> _arcs = new List<float>();   // each cell's arc length along the curve
        float[] _cum;                                     // the curve's arc table, as of the last rebuild

        /// <summary>A cell being built: its own copy of the module.</summary>
        sealed class Site
        {
            public GameObject Holder;
            public GameObject Art;
            public BuildingConstructionSequence Seq;   // null: the art has no authored groups
            public WallModuleArt BuiltFrom;
        }
        readonly Dictionary<Entity, Site> _sites = new Dictionary<Entity, Site>();
        static readonly List<Entity> _gone = new List<Entity>();
        /// <summary>Cells under construction, as of the last rebuild.</summary>
        int _builtSiteCount = -1;
        /// <summary>Cells that EXIST, as of the last rebuild — the poll
        /// compares the same count. It used to compare it with the SOLID
        /// count, which a gate never is, so every segment holding a gate,
        /// tower or emplacement rebuilt four times a second forever and ate
        /// the shared rebuild budget other walls were waiting on.</summary>
        int _existCount = -1;
        /// <summary>Of those, the ones that draw their own masonry, as of the
        /// last rebuild: a section that has become a tower, an engine's tower
        /// or a gate since then must go.</summary>
        int _ownCount = -1;
        float _nextPoll;
        EntityManager _em;
        bool _valid;
        Matrix4x4 _builtLocalToWorld;   // the root frame the mesh was built for
        float _builtProgress = -1f;
        float _progress = 1f;
        // The level the ART is picked at (WallTiers.ArtLevelOf — a Feraldis
        // palisade raised to its Wooden Wall level reads 1 here while its sim
        // level stays 0) and the owner culture whose wall set it may draw.
        byte _tier = TheWaningBorder.Entities.WallTiers.Palisade;
        byte _culture = Cultures.None;
        byte _builtTier;
        MaterialPropertyBlock _mpb;
        WallModuleArt _art;
        PaintedWallRun _painted;        // the sections of painted art, null for any other
        bool _builtFromArt;
        Color _tintedFor = Color.clear;

        /// <summary>The colour this segment's owner plays in.</summary>
        Color OwnerColor()
        {
            if (Segment == Entity.Null || !_em.Exists(Segment)
                || !_em.HasComponent<FactionTag>(Segment)) return Color.white;
            return FactionColors.Get(_em.GetComponentData<FactionTag>(Segment).Value);
        }

        public void Init(EntityManager em)
        {
            _em = em; _valid = true;
            _filter = gameObject.AddComponent<MeshFilter>();
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            _mpb = new MaterialPropertyBlock();
            if (_em.Exists(Segment)) ReadArtLevel();
            // Start at the cells' real construction progress. _progress
            // defaults to 1, so a freshly laid wall used to be built FULL
            // height on its first frame and only sank to its foundation at
            // the first poll -- a finished-wall flash on every placement.
            _progress = ReadProgress();
            ApplyMaterials();
            // Stagger the poll so a wall placed in one go does not poll every
            // segment on the same frame forever after.
            _nextPoll = Time.time + UnityEngine.Random.value * PollSeconds;
            if (TakeRebuildBudget()) Rebuild();
            else _rebuildPending = true;
        }

        /// <summary>
        /// Point the renderer at the art's materials.
        /// </summary>
        void ReadArtLevel()
        {
            _tier = TheWaningBorder.Entities.WallTiers.ArtLevelOf(_em, Segment);
            _culture = TheWaningBorder.Entities.WallTiers.ArtCultureOf(_em, Segment);
        }

        void ApplyMaterials()
        {
            _art = WallModuleArt.For(_tier, _culture);
            if (_art != null && _art.Painted != null)
            {
                _renderer.sharedMaterials = System.Array.Empty<Material>();
                _tintedFor = OwnerColor();
                if (_painted != null) _painted.Own(_tintedFor);
                return;
            }
            if (_art != null)
            {
                _renderer.sharedMaterials = _art.Materials.ToArray();
                // The art carries its own look, EXCEPT the ownership posts:
                // those take the owner's colour, per renderer, so one shared
                // material serves every faction's walls and the batching the
                // single-mesh wall exists for survives.
                Color owner = OwnerColor();
                for (int i = 0; i < _art.Materials.Count; i++)
                {
                    if (!_art.OwnershipSlots.Contains(i)) { _renderer.SetPropertyBlock(null, i); continue; }
                    _mpb.Clear();
                    WallModuleArt.SetOwnerTint(_mpb, _art.Materials[i], owner);
                    _renderer.SetPropertyBlock(_mpb, i);
                }
                _tintedFor = owner;
                return;
            }
            ReportMissing();
            _renderer.sharedMaterials = System.Array.Empty<Material>();
        }

        static readonly HashSet<(byte, byte)> _reported = new HashSet<(byte, byte)>();
        void ReportMissing()
        {
            if (_reported.Add((_tier, _culture)))
                Debug.LogError($"[Wall] no curtain art at wall level {_tier} (culture {_culture}) - fill its " +
                               "slot in WallModuleArt.asset (Waning Border > Art > Bind Building Art).");
        }

        /// <summary>The segment's construction progress, read straight from
        /// its cell buffer (the poll's rule: the first cell still under
        /// construction speaks for the run; none means finished).</summary>
        float ReadProgress()
        {
            if (Segment == Entity.Null || !_em.Exists(Segment)
                || !_em.HasBuffer<WallInstanceRef>(Segment)) return 1f;
            var buf = _em.GetBuffer<WallInstanceRef>(Segment);
            for (int i = 0; i < buf.Length; i++)
            {
                var c = buf[i].Instance;
                if (!_em.Exists(c) || !_em.HasComponent<UnderConstruction>(c)) continue;
                var uc = _em.GetComponentData<UnderConstruction>(c);
                return uc.Progress / math.max(0.01f, uc.Total);
            }
            return 1f;
        }

        void LateUpdate()
        {
            // A moved root is checked EVERY frame, not at the poll, and
            // rebuilt at once, outside the budget. The mesh is baked in the
            // root's frame, so between a move and its rebuild the whole
            // curtain is drawn displaced (and, through the building +180,
            // mirrored). LateUpdate runs after SyncTransforms moved the root,
            // so rebuilding here means the stale pose never reaches the
            // screen. Roots only move on spawn and when a segment is
            // re-aimed (a split for a branch hub), so this is rare.
            if (_valid && _builtProgress >= 0f
                && transform.localToWorldMatrix != _builtLocalToWorld)
            {
                var mw = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                if (mw != null && mw.IsCreated)
                {
                    if (_em != mw.EntityManager) _em = mw.EntityManager;
                    if (Segment != Entity.Null && _em.Exists(Segment))
                    {
                        _rebuildPending = false;
                        Rebuild();
                    }
                }
            }

            if (_valid && _rebuildPending && TakeRebuildBudget())
            {
                _rebuildPending = false;
                var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                if (w != null && w.IsCreated)
                {
                    if (_em != w.EntityManager) _em = w.EntityManager;
                    if (Segment != Entity.Null && _em.Exists(Segment)) Rebuild();
                }
            }
            DriveSites();
            if (!_valid || Time.time < _nextPoll) return;
            _nextPoll = Time.time + PollSeconds;
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            if (_em != world.EntityManager) _em = world.EntityManager;
            if (Segment == Entity.Null || !_em.Exists(Segment)) return;

            // Construction: the wall rises with its cells (baked into the
            // mesh — SyncTransforms owns the root's scale).
            float progress = 1f; int counted = 0;
            int alive = 0, own = 0;
            for (int i = 0; i < _cells.Count; i++)
            {
                var c = _cells[i];
                bool exists = _em.Exists(c);
                if (exists) alive++;
                if (exists && OwnMasonry(c)) own++;
                if (exists && _em.HasComponent<UnderConstruction>(c))
                {
                    var uc = _em.GetComponentData<UnderConstruction>(c);
                    progress = counted == 0 ? uc.Progress / math.max(0.01f, uc.Total) : progress;
                    counted++;
                }
            }
            // A cell finished (or began): it moves between its site and the bake.
            bool sitesChanged = counted != _builtSiteCount;
            if (counted == 0) progress = 1f;
            _progress = progress;

            ReadArtLevel();
            // A FINISHED wall changing level re-clads with the level-up wave
            // every other building gets: the current look is snapshotted
            // before the materials change, and the wave runs once the new
            // mesh is built (end of Rebuild — possibly a later frame).
            if (_tier != _builtTier && _builtProgress >= 1f && _waveOld == null)
                _waveOld = SnapshotForWave();
            if (_tier != _builtTier || (_art != null && OwnerColor() != _tintedFor)) ApplyMaterials();

            // The root is placed by SyncTransforms after we first build; the
            // mesh lives in the root's frame, so a moved root means a rebuild.
            bool moved = transform.localToWorldMatrix != _builtLocalToWorld;
            bool finished = progress >= 1f && _builtProgress < 1f;
            if (alive != _existCount || own != _ownCount || moved || _tier != _builtTier || finished || sitesChanged)
            {
                if (TakeRebuildBudget()) { _rebuildPending = false; Rebuild(); }
                else _rebuildPending = true;   // picked up on a later frame
            }
        }

        void Rebuild()
        {
            if (!_em.Exists(Segment)) return;
            _curve.Clear();
            if (_em.HasBuffer<WallCurvePoint>(Segment))
            {
                var buf = _em.GetBuffer<WallCurvePoint>(Segment);
                for (int i = 0; i < buf.Length; i++) _curve.Add(buf[i].Position);
            }
            _cells.Clear(); _openHalf.Clear(); _arcs.Clear();
            int exist = 0, own = 0;
            if (_em.HasBuffer<WallInstanceRef>(Segment))
            {
                // A cell's place on the curve comes from its STORED position:
                // a dead cell has no transform to read, and a split segment's
                // cells keep their spots while the curve under them changes.
                var cum = _curve.Count >= 2 ? TheWaningBorder.Entities.AlanthorWall.ArcTable(_curve) : null;
                _cum = cum;
                var buf = _em.GetBuffer<WallInstanceRef>(Segment);
                for (int i = 0; i < buf.Length; i++)
                {
                    var cell = buf[i].Instance;
                    _cells.Add(cell);
                    if (_em.Exists(cell)) { exist++; if (OwnMasonry(cell)) own++; }
                    _openHalf.Add(OpenHalfOf(cell));
                    _arcs.Add(cum != null ? TheWaningBorder.Entities.AlanthorWall.ArcLengthAlong(_curve, cum, buf[i].Position) : 0f);
                }
            }
            _existCount = exist;
            _ownCount = own;

            _builtLocalToWorld = transform.localToWorldMatrix;
            _builtProgress = _progress;
            _builtTier = _tier;

            if (_art == null) _art = WallModuleArt.For(_tier, _culture);
            if (_art != null && !_builtFromArt) { ApplyMaterials(); _builtFromArt = true; }

            if (_art == null) { ReportMissing(); _filter.sharedMesh = null; return; }
            if (_art.Painted != null)
            {
                _filter.sharedMesh = null;
                if (_painted == null) _painted = PaintedWallRun.Below(transform, Segment, _art.Painted);
                _painted.Lay(_em, _curve, _cum, TheWaningBorder.Entities.AlanthorWall.HubInsetMetres, _cells, _arcs, _openHalf, OwnerColor());
                _builtSiteCount = 0;
                foreach (var cell in _cells) if (IsSite(cell)) _builtSiteCount++;
                Wave();
                return;
            }
            if (_painted != null) { Destroy(_painted.gameObject); _painted = null; }
            // Full height: a cell still being built is left out of the bake
            // (OpenHalfOf) and drawn by its own site.
            _mesh = WallArtMesh.Build(_art, _curve, TheWaningBorder.Entities.AlanthorWall.HubInsetMetres,
                                      _arcs, i => i < _openHalf.Count ? _openHalf[i] : -1f,
                                      1f, _mesh, transform.worldToLocalMatrix);
            _filter.sharedMesh = _mesh;
            SyncSites();
            Wave();
        }

        /// <summary>The new look is built: the level-up passes over it.</summary>
        void Wave()
        {
            if (_waveOld == null) return;
            BuildingDissolveTransition.Begin(_waveOld, gameObject, 1.5f, OwnerColor());
            _waveOld = null;
        }

        /// <summary>The old look waiting for its level-up wave (null when none).</summary>
        GameObject _waveOld;

        /// <summary>
        /// A stand-alone copy of the curtain as it is drawn now — mesh,
        /// materials and the per-slot colours — for the wave to dissolve out.
        /// The copy owns its mesh (<see cref="OwnedMesh"/>), so it leaks
        /// nothing when the wave destroys it.
        /// </summary>
        GameObject SnapshotForWave()
        {
            if (_painted != null)
            {
                var sections = _painted.Leave(name + "_LevelUpOld");
                _painted = null;
                return sections;
            }
            if (_mesh == null || _mesh.vertexCount == 0 || _renderer == null) return null;
            var go = new GameObject(name + "_LevelUpOld");
            go.transform.SetPositionAndRotation(transform.position, transform.rotation);
            go.transform.localScale = transform.lossyScale;
            var copy = Instantiate(_mesh);
            go.AddComponent<MeshFilter>().sharedMesh = copy;
            go.AddComponent<OwnedMesh>().Mesh = copy;
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = _renderer.shadowCastingMode;
            var mats = _renderer.sharedMaterials;
            mr.sharedMaterials = mats;
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < mats.Length; i++)
            {
                _renderer.GetPropertyBlock(block, i);
                mr.SetPropertyBlock(block, i);
            }
            return go;
        }

        /// <summary>Destroys a snapshot's private mesh with it.</summary>
        sealed class OwnedMesh : MonoBehaviour
        {
            public Mesh Mesh;
            void OnDestroy() { if (Mesh != null) Destroy(Mesh); }
        }

        /// <summary>
        /// How much of the curve <paramref name="cell"/> leaves open. A dead
        /// cell opens its own span (the breach). A piece that draws its own
        /// masonry opens EXACTLY what it draws, so the curtain meets it edge
        /// to edge and never runs through it: the gatehouse its
        /// WallGateSpan (as BuildWallGatehouse sizes it - its two flanking
        /// modules were destroyed to make room), a tower or an emplacement
        /// one module (both are fitted to one module's length). A legacy
        /// gate-group flank draws one module too.
        /// </summary>
        float OpenHalfOf(Entity cell)
        {
            const float module = TheWaningBorder.Entities.AlanthorWall.InstanceSpacing;
            if (!_em.Exists(cell)) return 0f;
            if (_em.HasComponent<WallGateTag>(cell))
            {
                bool leader = !_em.HasComponent<WallGateGroup>(cell)
                    || _em.GetComponentData<WallGateGroup>(cell).Leader == cell;
                float span = leader && _em.HasComponent<WallGateSpan>(cell)
                    ? math.max(module, _em.GetComponentData<WallGateSpan>(cell).Metres)
                    : module;
                if (!leader) return span * 0.5f;
                // The gatehouse is drawn at the curtain's scale (2026-12-08)
                // and may be longer than its span: open as wide as its body,
                // so the two meet edge to edge.
                var curtain = WallModuleArt.For(_tier, _culture);
                // A painted stone wall runs into its gatehouse, whose base leans back at the ends too.
                if (curtain != null && curtain.Painted != null && _tier >= TheWaningBorder.Entities.WallTiers.Stone)
                    return TheWaningBorder.Entities.WallShape.GateHalf(_tier);
                var gate = curtain != null
                    ? WallModuleArt.ForTier(WallModuleArt.WallPart.Gate, _tier, span, orientAlongZ: true,
                                            explicitScale: curtain.Scale, culture: _culture)
                    : null;
                return gate != null ? math.max(span * 0.5f, gate.BodyHalfLength) : span * 0.5f;
            }
            if (_em.HasComponent<WallTowerTag>(cell) || _em.HasComponent<EmplacementTag>(cell))
                return module * 0.5f;
            if (_em.HasComponent<UnderConstruction>(cell))
                return module * 0.5f;   // drawn by its construction site
            return -1f;
        }

        bool OwnMasonry(Entity cell)
            => _em.HasComponent<WallGateTag>(cell) || _em.HasComponent<WallTowerTag>(cell) || _em.HasComponent<EmplacementTag>(cell);

        /// <summary>Is <paramref name="cell"/> a plain curtain cell being built?</summary>
        bool IsSite(Entity cell)
            => _em.Exists(cell) && _em.HasComponent<UnderConstruction>(cell)
               && !_em.HasComponent<WallGateTag>(cell) && !_em.HasComponent<WallTowerTag>(cell)
               && !_em.HasComponent<EmplacementTag>(cell);

        /// <summary>
        /// One site per cell under construction, placed on its spot on the
        /// curve and turned along it; sites of cells that finished or died go.
        /// Called after every rebuild (the bake and the sites always agree).
        /// </summary>
        void SyncSites()
        {
            int count = 0;
            var buf = _em.HasBuffer<WallInstanceRef>(Segment) ? _em.GetBuffer<WallInstanceRef>(Segment) : default;
            for (int i = 0; i < _cells.Count; i++)
            {
                var cell = _cells[i];
                if (!IsSite(cell)) continue;
                count++;
                if (_sites.TryGetValue(cell, out var site) && site.BuiltFrom == _art && site.Holder != null)
                {
                    Place(site, buf.IsCreated && i < buf.Length ? (Vector3)buf[i].Position : site.Holder.transform.position, i);
                    continue;
                }
                if (site != null) Kill(site);
                site = MakeSite(cell);
                if (site == null) { _sites.Remove(cell); continue; }
                _sites[cell] = site;
                Place(site, buf.IsCreated && i < buf.Length ? (Vector3)buf[i].Position : transform.position, i);
            }
            _gone.Clear();
            foreach (var kv in _sites) if (!IsSite(kv.Key) || !_cells.Contains(kv.Key)) _gone.Add(kv.Key);
            foreach (var c in _gone) { Kill(_sites[c]); _sites.Remove(c); }
            _builtSiteCount = count;
            DriveSites();
        }

        Site MakeSite(Entity cell)
        {
            if (_art == null) return null;
            var holder = new GameObject($"WallCellSite_{cell.Index}");
            holder.transform.SetParent(transform, false);
            var art = WallModuleArt.Instantiate(_art, holder.transform, "Art");
            if (art == null) { Destroy(holder); return null; }
            WallModuleArt.ApplyOwnerColor(art, OwnerColor());
            var seq = art.AddComponent<BuildingConstructionSequence>();
            seq.Build();
            if (!seq.HasSteps) { Destroy(seq); seq = null; }
            return new Site { Holder = holder, Art = art, Seq = seq, BuiltFrom = _art };
        }

        /// <summary>On the cell's spot, on the ground, along the curve.</summary>
        void Place(Site site, Vector3 at, int index)
        {
            var h = site.Holder.transform;
            at.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(at.x, at.z);
            Quaternion rot = h.rotation;
            if (_cum != null && _curve.Count >= 2 && index < _arcs.Count)
            {
                TheWaningBorder.Entities.AlanthorWall.SampleCurve(_curve, _cum, _arcs[index], out float3 tan);
                var f = new Vector3(tan.x, 0f, tan.z);
                if (f.sqrMagnitude > 1e-6f) rot = Quaternion.LookRotation(f.normalized, Vector3.up);
            }
            h.SetPositionAndRotation(at, rot);
            // The root carries the segment's scale; a site is drawn at 1.
            var ls = transform.lossyScale;
            h.localScale = new Vector3(1f / Mathf.Max(ls.x, 1e-4f), 1f / Mathf.Max(ls.y, 1e-4f), 1f / Mathf.Max(ls.z, 1e-4f));
        }

        /// <summary>Every frame: each site shows its cell's own progress.</summary>
        void DriveSites()
        {
            if (_sites.Count == 0) return;
            foreach (var kv in _sites)
            {
                var site = kv.Value;
                if (site.Holder == null || !_em.Exists(kv.Key)) continue;
                if (!_em.HasComponent<UnderConstruction>(kv.Key))
                {
                    // Finished: whole until the next rebuild hands it to the bake.
                    if (site.Seq != null) { site.Seq.Complete(); site.Seq = null; }
                    continue;
                }
                var uc = _em.GetComponentData<UnderConstruction>(kv.Key);
                float ratio = uc.Total > 0f ? Mathf.Clamp01(uc.Progress / uc.Total) : 1f;
                if (site.Seq != null) site.Seq.Apply(ratio);
                else
                {
                    // No authored groups: the module rises as a whole.
                    site.Art.SetActive(ratio > 0f);
                    var t = site.Art.transform;
                    var p = t.localPosition;
                    var baseY = site.BuiltFrom.Normalise.GetColumn(3).y;
                    t.localPosition = new Vector3(p.x, baseY - site.BuiltFrom.Height * (1f - ratio), p.z);
                }
            }
        }

        static void Kill(Site site)
        {
            if (site?.Holder != null) Destroy(site.Holder);
        }

        void OnDestroy()
        {
            foreach (var kv in _sites) Kill(kv.Value);
            _sites.Clear();
            if (_mesh != null) Destroy(_mesh);
            if (_waveOld != null) Destroy(_waveOld);
        }
    }
}
