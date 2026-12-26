// PaintedWallRun.cs
// One stretch of a painted wall (docs/Design/Art_Direction.md § 6.8): a section
// for every cell of its segment, on the ground that cell holds, following the
// wall's line (PaintedBend). WallCurveVisual lays them whenever the line, the
// cells or a gatehouse beside them change; everything else happens here. A section
// goes up when its own cell does, breaks when that one is hurt, and falls when it
// dies (PaintedBuildingBody), while its neighbours stand as they stood.
//
// All sections share one mesh; what is their own is a few numbers. Nothing is
// baked, so a breach, a repair or a finished cell costs nothing for the rest of
// the wall. A section that just stands is not looked at from frame to frame.
//
// Whatever the player has put into the wall goes up here: a gate, for which the
// sections it replaces make way, a tower, an engine's tower with its machine, or a
// hub, which are built round the section that stands there. The finished one's own
// view takes it over.
//
// On a rampart (level 3) the sections' battlements are open where a hub stands on
// them (PaintedWallGaps).
//
// Presentation only: it reads the simulation and writes nothing.

using System.Collections.Generic;
using TheWaningBorder.Entities;
using TheWaningBorder.World.Terrain;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.Rendering
{
    public sealed class PaintedWallRun : MonoBehaviour
    {
        private sealed class Section
        {
            public Entity Cell;
            public Transform Place;                     // on the wall's line, its front out
            public PaintedBuildingBody Shown;           // none once it has fallen: PaintedRemains has it
            public bool Laid;
            public float From, To, GoalFrom, GoalTo;    // metres along the wall: now, and as soon as it has moved up
            public Vector3 At;
            public float Sunk;                          // 0..1: a gate is put in its place
        }

        /// <summary>Something that is being put into the wall.</summary>
        private sealed class Site
        {
            public byte Kind;                           // WallUpgradeState.UpgradeType
            public Entity Cell;                         // the cell that becomes it
            public readonly List<Entity> Replaced = new List<Entity>();     // a gate's: what makes way for it
            public Transform Place;
            public PaintedBuildingBody Shown;
            public MeshRenderer Body, Flames;
            public float Done;                          // seconds since the work on it was
        }

        private const byte Tower = 1, Gate = 2, Hub = 3, Ballista = 4, Cannon = 5;

        private const float LookEvery = 0.15f;
        private const float Least = 0.5f;               // metres: what is left of a cell beside a gatehouse, or nothing is drawn there
        private const float MakesWay = 1.4f;            // seconds a section takes to sink away for a gate
        private const float MovesUp = 0.5f;             // metres an end of a section moves each second, when a gate beside it comes or goes
        private const float Awaited = 1f;               // seconds a site waits for the finished piece's own view
        private const float Machine = 0.72f;            // the platform of an engine's tower is laid when the work is so far

        private static readonly Dictionary<Entity, PaintedWallRun> _drawn = new Dictionary<Entity, PaintedWallRun>();
        private static readonly List<int> _order = new List<int>();
        private static readonly List<Entity> _gone = new List<Entity>();

        private readonly Dictionary<Entity, Section> _sections = new Dictionary<Entity, Section>();
        private readonly HashSet<Entity> _fallen = new HashSet<Entity>();
        private readonly List<(Entity Cell, float From, float To)> _waiting = new List<(Entity, float, float)>();     // for their turn to be built
        private readonly List<float3> _line = new List<float3>();
        private float[] _along;
        private Entity _segment;
        private PaintedBuildingModel _model;
        private MeshRenderer _pattern;                  // the prefab's own
        private Color _owner;
        private bool _unseen = true, _left;
        private float _nextLook, _hubA = Nowhere, _hubB = Nowhere, _long;
        private bool _walk;                             // a rampart: its sections are open where a hub stands
        private readonly List<Site> _sites = new List<Site>();

        private const float Nowhere = -1000f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin() => _drawn.Clear();

        /// <summary>This cell of a wall is drawn as a painted section: its dust, smoke and collapse are too (BuildingEffectSystem).</summary>
        public static bool Shows(Entity cell) => _drawn.ContainsKey(cell);

        /// <summary>The sections of a segment, below its view. section: the painted prefab of one.</summary>
        public static PaintedWallRun Below(Transform view, Entity segment, PaintedBuilding section)
        {
            var go = new GameObject("Sections") { layer = view.gameObject.layer };
            go.transform.SetParent(view, false);
            var run = go.AddComponent<PaintedWallRun>();
            run._segment = segment;
            run._model = section.model;
            run._pattern = section.body;
            return run;
        }

        // ─── Where they stand ─────────────────────────────────────────────

        /// <summary>
        /// Every cell gets the ground half way to its neighbours, as WallOpenings has it, less what a gatehouse beside it covers.
        /// </summary>
        /// <param name="line">The wall's line, hub centre to hub centre.</param>
        /// <param name="along">Its length up to each of its points.</param>
        /// <param name="inset">Metres of it at either end that belong to the hubs.</param>
        /// <param name="cells">The segment's cells, dead ones too.</param>
        /// <param name="at">Where each cell is along the line.</param>
        /// <param name="open">Half the length of a piece that draws its own masonry, or anything less than that.</param>
        public void Lay(EntityManager em, List<float3> line, float[] along, float inset, List<Entity> cells, List<float> at, List<float> open, Color owner)
        {
            _line.Clear();
            _line.AddRange(line);
            _along = along;
            _owner = owner;
            _long = along != null ? along[along.Length - 1] : 0f;
            Hubs(em);
            foreach (var s in _sections.Values) s.Laid = false;
            _waiting.Clear();
            _order.Clear();
            for (int i = 0; i < cells.Count; i++) _order.Add(i);
            _order.Sort((a, b) => at[a] != at[b] ? at[a].CompareTo(at[b]) : a.CompareTo(b));
            float end = along != null ? along[along.Length - 1] - inset : 0f;
            for (int k = 0; along != null && k < _order.Count; k++)
            {
                int i = _order[k];
                var cell = cells[i];
                if (_fallen.Contains(cell) || !IsSection(em, cell)) continue;
                float from = k == 0 ? inset : (at[_order[k - 1]] + at[i]) * 0.5f, to = k == _order.Count - 1 ? end : (at[i] + at[_order[k + 1]]) * 0.5f;
                for (int j = 0; j < cells.Count; j++)
                {
                    if (j == i || open[j] <= 0f || !em.Exists(cells[j]) || IsSection(em, cells[j])) continue;
                    // Up to the gatehouse itself, whose neighbours made way for it.
                    if (k > 0 && at[j] < at[i]) from = at[_order[k - 1]] - at[j] < open[j] ? at[j] + open[j] : Mathf.Max(from, at[j] + open[j]);
                    else if (k < _order.Count - 1) to = at[j] - at[_order[k + 1]] < open[j] ? at[j] - open[j] : Mathf.Min(to, at[j] - open[j]);
                }
                if (to - from < Least) continue;
                // The cells of a new wall wait for their turn: there is nothing to see of them before.
                if (!_sections.ContainsKey(cell) && Waits(em, cell)) _waiting.Add((cell, from, to));
                else Put(cell, from, to);
            }
            _gone.Clear();
            foreach (var s in _sections.Values) if (!s.Laid) _gone.Add(s.Cell);
            foreach (var cell in _gone) Remove(cell);
        }

        private static bool Waits(EntityManager em, Entity cell)
            => em.HasComponent<UnderConstruction>(cell) && em.GetComponentData<UnderConstruction>(cell).Progress <= 0f;

        private void Put(Entity cell, float from, float to)
        {
            bool made = !_sections.TryGetValue(cell, out var s);
            if (made) _sections[cell] = s = Make(cell);
            s.Laid = true;
            s.GoalFrom = from;
            s.GoalTo = to;
            // Another wall under it (the line was cut or drawn anew), or no more than a step of its neighbour's.
            if (made || Mathf.Abs(s.From - from) > 1f || Mathf.Abs(s.To - to) > 1f) { s.From = from; s.To = to; }
            Place(s);
        }

        private bool MoveUp(Section s, float dt)
        {
            if (s.From == s.GoalFrom && s.To == s.GoalTo) return false;
            s.From = Mathf.MoveTowards(s.From, s.GoalFrom, MovesUp * dt);
            s.To = Mathf.MoveTowards(s.To, s.GoalTo, MovesUp * dt);
            return true;
        }

        /// <summary>A plain cell of the wall, standing or being built: no gatehouse, no tower, no engine.</summary>
        private static bool IsSection(EntityManager em, Entity cell)
            => em.Exists(cell) && !em.HasComponent<WallGateTag>(cell) && !em.HasComponent<WallTowerTag>(cell) && !em.HasComponent<EmplacementTag>(cell);

        private Section Make(Entity cell)
        {
            var place = new GameObject("Section " + cell.Index) { layer = gameObject.layer };
            place.transform.SetParent(transform, false);
            var standing = Instantiate(_pattern, place.transform);
            standing.gameObject.layer = gameObject.layer;
            _drawn[cell] = this;
            return new Section { Cell = cell, Place = place.transform };
        }

        private void Place(Section s)
        {
            var bend = PaintedBend.Between(On(s.From), On((s.From + s.To) * 0.5f), On(s.To), out var at, out var turned);
            bend.y += 2f * Lap(s, in bend, turned) / PaintedBend.Section;
            // The view carries the segment's scale; a section is as large as it was made.
            Vector3 whole = transform.lossyScale;
            s.At = at;
            s.Place.SetPositionAndRotation(at + Vector3.down * Under(s), turned);
            s.Place.localScale = new Vector3(1f / Mathf.Max(whole.x, 1e-4f), 1f / Mathf.Max(whole.y, 1e-4f), 1f / Mathf.Max(whole.z, 1e-4f));
            // It looks round for its land where it stands, so it is made only now.
            if (s.Shown == null)
            {
                s.Shown = new PaintedBuildingBody(s.Place, _model, s.Place.GetComponentInChildren<MeshRenderer>(), null, true);
                s.Shown.Own(_owner);
            }
            s.Shown.Follow(bend);
            Open(s);
        }

        /// <summary>The wall's line is drawn from point to point: where it has a corner two sections meet at an angle, and on the outside a
        /// slit would stay open. So far does each of them reach into the other.</summary>
        private float Lap(Section s, in Vector4 bend, Quaternion turned)
        {
            const float Next = PaintedBend.Section, Most = 0.3f;
            float corner = 0f;
            for (int side = -1; side <= 1; side += 2)
            {
                float end = side > 0 ? s.To : s.From;
                if (end + side * Next < 0f || end + side * Next > _long) continue;          // that is the hub's
                var next = PaintedBend.Between(On(side > 0 ? end : end - Next), On(end + side * Next * 0.5f), On(side > 0 ? end + Next : end), out _, out var its);
                corner = Mathf.Max(corner, Vector3.Angle(Runs(in bend, turned, side), Runs(in next, its, -side)));
            }
            return Mathf.Min(Most, 0.5f * (_model.body.bounds.extents.z - PaintedBuildingMesh.Room) * Mathf.Tan(corner * Mathf.Deg2Rad));
        }

        /// <summary>The way the wall runs at the end of a section: 1 its right one, -1 its left one.</summary>
        private static Vector3 Runs(in Vector4 bend, Quaternion turned, int side)
        {
            float turn = bend.x * bend.y * PaintedBend.Section * 0.5f * side;
            return turned * PaintedBuildingMesh.FromOwn(new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0f));
        }

        /// <summary>Where the hubs at its ends stand, along the line. True: that is another than before.</summary>
        private bool Hubs(EntityManager em)
        {
            _walk = em.Exists(_segment) && WallTiers.IsWalkable(WallTiers.Of(em, _segment));
            float a = Nowhere, b = Nowhere;
            if (_walk && em.HasComponent<WallConnection>(_segment))
            {
                var ends = em.GetComponentData<WallConnection>(_segment);
                if (PaintedWallGaps.Stands(em, ends.HubA)) a = 0f;
                if (ends.HubB != ends.HubA && PaintedWallGaps.Stands(em, ends.HubB)) b = _long;     // a seal ends at a rock
            }
            if (a == _hubA && b == _hubB) return false;
            _hubA = a;
            _hubB = b;
            return true;
        }

        /// <summary>Its battlements make way for the hub it runs into.</summary>
        private void Open(Section s)
        {
            if (s.Shown != null) s.Shown.Gaps(_walk ? PaintedWallGaps.OfSection(s.From, s.To, _hubA, _hubB) : Vector4.zero);
        }

        /// <summary>How far below its place a section is that makes way.</summary>
        private float Under(Section s) => s.Sunk * s.Sunk * (3f - 2f * s.Sunk) * (_model.height + 0.3f);

        private Vector3 On(float metres)
        {
            float3 p = AlanthorWall.SampleCurve(_line, _along, metres, out _);
            return new Vector3(p.x, TerrainUtility.GetHeight(p.x, p.z), p.z);
        }

        private void Remove(Entity cell)
        {
            if (!_sections.TryGetValue(cell, out var s)) return;
            s.Shown?.Destroy();
            if (s.Place != null) Destroy(s.Place.gameObject);
            _sections.Remove(cell);
        }

        /// <summary>Its owner plays in another colour now.</summary>
        public void Own(Color owner)
        {
            _owner = owner;
            foreach (var s in _sections.Values) s.Shown?.Own(owner);
        }

        /// <summary>A level-up has put another in its place: it stays as it is until the wave has passed.</summary>
        public void Hold() => _left = true;

        /// <summary>A level-up puts something else in its place: it stays as it is, in an object of its own, until the wave has passed.</summary>
        public GameObject Leave(string name)
        {
            var old = new GameObject(name) { layer = gameObject.layer };
            old.transform.SetPositionAndRotation(transform.position, transform.rotation);
            transform.SetParent(old.transform, true);
            _left = true;
            return old;
        }

        // ─── Every frame ──────────────────────────────────────────────────

        private void OnEnable() => _unseen = true;

        private void LateUpdate()
        {
            var world = EntityWorld.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;
            // Nothing changes on a wall out of the player's sight (LastSeenBuildings).
            if (!_left && LastSeenBuildings.IsFrozen(_segment)) { _unseen = true; return; }
            bool look = _unseen || Time.time >= _nextLook;
            if (look) _nextLook = Time.time + LookEvery;
            for (int i = _waiting.Count - 1; look && !_left && i >= 0; i--)
            {
                var (cell, from, to) = _waiting[i];
                if (em.Exists(cell) && Waits(em, cell)) continue;
                _waiting.RemoveAt(i);
                if (IsSection(em, cell)) Put(cell, from, to);
            }
            float dt = Time.deltaTime;
            if (!_left && look && Hubs(em)) foreach (var s in _sections.Values) Open(s);
            if (!_left && look) Begin(em);
            for (int i = _sites.Count - 1; i >= 0; i--) if (!_left && Work(em, _sites[i], dt)) _sites.RemoveAt(i);
            _gone.Clear();
            foreach (var s in _sections.Values)
            {
                if (s.Shown == null) continue;
                bool makesWay = GivesWay(s.Cell);
                if (makesWay ? s.Sunk < 1f : s.Sunk > 0f)
                {
                    s.Sunk = Mathf.MoveTowards(s.Sunk, makesWay ? 1f : 0f, dt / MakesWay);
                    s.Place.position = s.At + Vector3.down * Under(s);
                }
                if (MoveUp(s, dt)) Place(s);
                if (!_left && (look || s.Shown.Rises) && em.Exists(s.Cell) && See(em, s)) { _gone.Add(s.Cell); continue; }
                if (!s.Shown.Idle) s.Shown.Tick(dt, true);
            }
            foreach (var cell in _gone) { _fallen.Add(cell); Remove(cell); }
            if (!_left) _unseen = false;
        }

        /// <summary>What has become of its cell. True: it falls, and is no longer this one's.</summary>
        private bool See(EntityManager em, Section s)
        {
            if (em.HasComponent<BuildingCollapseState>(s.Cell))
            {
                PaintedRemains.Of(s.Shown, s.Place);
                s.Shown = null;
                return true;
            }
            if (em.HasComponent<UnderConstruction>(s.Cell))
            {
                var work = em.GetComponentData<UnderConstruction>(s.Cell);
                s.Shown.Build(work.Total > 0f ? Mathf.Clamp01(work.Progress / work.Total) : 1f, _unseen && s.Shown.IsSite);
                return false;
            }
            if (s.Shown.IsSite) s.Shown.Finish();
            if (s.Shown.IsSite || !em.HasComponent<Health>(s.Cell)) return false;
            var health = em.GetComponentData<Health>(s.Cell);
            if (health.Max > 0) s.Shown.Hurt((float)health.Value / health.Max, _unseen);
            return false;
        }

        // ─── Something is put into it ─────────────────────────────────────

        private bool GivesWay(Entity cell)
        {
            foreach (var site in _sites) if (site.Replaced.Contains(cell)) return true;
            return false;
        }

        /// <summary>Is there work on something new?</summary>
        private void Begin(EntityManager em)
        {
            if (!em.Exists(_segment)) return;
            if (em.HasComponent<WallSegmentUpgradeState>(_segment) && !_sites.Exists(x => x.Kind == Gate))
            {
                using var members = AlanthorWall.PickGateRegionInstances(em, _segment, em.GetComponentData<WallSegmentUpgradeState>(_segment).FocusInstance, Unity.Collections.Allocator.Temp);
                if (members.Length > 0)
                {
                    var gate = Put(em, members[members.Length / 2], Gate);
                    for (int i = 0; gate != null && i < members.Length; i++) gate.Replaced.Add(members[i]);
                }
            }
            _gone.Clear();
            foreach (var cell in _sections.Keys)
                if (em.Exists(cell) && em.HasComponent<WallUpgradeState>(cell) && !_sites.Exists(x => x.Cell == cell)) _gone.Add(cell);
            foreach (var cell in _gone) Put(em, cell, em.GetComponentData<WallUpgradeState>(cell).UpgradeType);
        }

        /// <summary>The site of one, where the finished one's own view will stand: level, on the ground of its cell, turned as that
        /// is, and half round as every building's view is (PresentationSpawnSystem.VisualRotation). Null: its art is not painted.</summary>
        private Site Put(EntityManager em, Entity cell, byte kind)
        {
            if (!_sections.ContainsKey(cell)) return null;
            byte level = WallTiers.ArtLevelOf(em, _segment), culture = WallTiers.ArtCultureOf(em, _segment);
            var part = kind == Gate ? WallModuleArt.WallPart.Gate : kind == Tower ? WallModuleArt.WallPart.Tower : kind == Hub ? WallModuleArt.WallPart.Hub
                     : kind == Ballista ? WallModuleArt.WallPart.BallistaMount : WallModuleArt.WallPart.TrebuchetMount;
            var art = WallModuleArt.ForTier(part, level, kind == Gate ? AlanthorWall.GateSpanMetres : AlanthorWall.InstanceSpacing, kind != Hub, 1f, culture);
            if (art == null || art.Painted == null) return null;
            var stands = em.GetComponentData<Unity.Transforms.LocalTransform>(cell);
            var place = new GameObject(part + " Site") { layer = gameObject.layer };
            place.transform.SetParent(transform, false);
            var at = (Vector3)stands.Position;
            at.y = TerrainUtility.GetHeight(at.x, at.z);
            place.transform.SetPositionAndRotation(at, (kind == Hub ? Quaternion.identity : (Quaternion)stands.Rotation) * Quaternion.Euler(0f, 180f, 0f) * art.Normalise.rotation);
            Vector3 whole = transform.lossyScale;
            place.transform.localScale = new Vector3(1f / Mathf.Max(whole.x, 1e-4f), 1f / Mathf.Max(whole.y, 1e-4f), 1f / Mathf.Max(whole.z, 1e-4f));
            var site = new Site { Kind = kind, Cell = cell, Place = place.transform, Body = Instantiate(art.Painted.body, place.transform) };
            site.Body.gameObject.layer = gameObject.layer;
            if (art.Painted.flames != null)
            {
                site.Flames = Instantiate(art.Painted.flames, place.transform);
                site.Flames.gameObject.layer = gameObject.layer;
            }
            site.Shown = new PaintedBuildingBody(place.transform, art.Painted.model, site.Body, site.Flames);
            site.Shown.Own(_owner);
            site.Shown.Build(0f, false);
            site.Shown.Stand();
            _sites.Add(site);
            return site;
        }

        /// <summary>The work on it goes on, is done, or was given up. True: it is no longer this one's.</summary>
        private bool Work(EntityManager em, Site site, float dt)
        {
            if (Goes(em, site, out float progress))
            {
                site.Shown.Build(progress, false);
                site.Shown.Tick(dt, true);
                // Its machine comes when there is a platform to put it on.
                if ((site.Kind == Ballista || site.Kind == Cannon) && progress > Machine)
                    PaintedEngineSite.Work(em, site.Cell, site.Kind == Cannon ? EmplacedTrebuchet.Id : EmplacedBallista.Id,
                                           WallShape.MountHeight(WallTiers.Of(em, _segment)), (progress - Machine) / (1f - Machine));
                return false;
            }
            var piece = Finished(em, site);
            if (piece != Entity.Null)
            {
                site.Shown.Build(1f, false);
                site.Shown.Finish();
                var views = EntityViewManager.Instance;
                if (views != null && views.TryGetView(piece, out var view) && view != null && view.GetComponentInChildren<PaintedBuilding>() is PaintedBuilding painted)
                {
                    painted.Adopt(site.Shown, site.Body, site.Flames);
                    Destroy(site.Place.gameObject);
                    Remove(site.Cell);                  // it stands where the section stood
                    return true;
                }
                site.Shown.Tick(dt, true);
                if ((site.Done += dt) < Awaited) return false;
                site.Shown.Destroy();
            }
            // Given up: the site sinks away.
            else PaintedRemains.Of(site.Shown, site.Place);
            Destroy(site.Place.gameObject);
            return true;
        }

        /// <summary>Is it being worked on, and how far is that?</summary>
        private bool Goes(EntityManager em, Site site, out float progress)
        {
            progress = 0f;
            float whole, left;
            if (site.Kind == Gate)
            {
                if (!em.Exists(_segment) || !em.HasComponent<WallSegmentUpgradeState>(_segment)) return false;
                var state = em.GetComponentData<WallSegmentUpgradeState>(_segment);
                whole = state.Total;
                left = state.Remaining;
            }
            else
            {
                if (!em.Exists(site.Cell) || !em.HasComponent<WallUpgradeState>(site.Cell)) return false;
                var state = em.GetComponentData<WallUpgradeState>(site.Cell);
                whole = state.Duration;
                left = state.Remaining;
            }
            progress = whole > 0f ? Mathf.Clamp01(1f - left / whole) : 1f;
            return true;
        }

        /// <summary>What it has become; nothing, when the work was given up.</summary>
        private Entity Finished(EntityManager em, Site site)
        {
            if (site.Kind == Hub)
            {
                // Another building, at an end of what is left of this segment now (AlanthorWall.ConvertInstanceToHub).
                if (!em.Exists(_segment) || !em.HasComponent<WallConnection>(_segment)) return Entity.Null;
                var ends = em.GetComponentData<WallConnection>(_segment);
                foreach (var hub in new[] { ends.HubA, ends.HubB })
                    if (em.Exists(hub) && em.HasComponent<WallHubTag>(hub) && Vector3.Distance(site.Place.position, em.GetComponentData<Unity.Transforms.LocalTransform>(hub).Position) < 1.5f) return hub;
                return Entity.Null;
            }
            if (!em.Exists(site.Cell)) return Entity.Null;
            bool made = site.Kind == Gate ? em.HasComponent<WallGateTag>(site.Cell) : site.Kind == Tower ? em.HasComponent<WallTowerTag>(site.Cell) : em.HasComponent<EmplacementTag>(site.Cell);
            return made ? site.Cell : Entity.Null;
        }

        private void OnDestroy()
        {
            foreach (var site in _sites) site.Shown.Destroy();
            foreach (var s in _sections.Values) s.Shown?.Destroy();
            // After a level-up another one may show them by now.
            foreach (var cell in _sections.Keys) if (_drawn.TryGetValue(cell, out var run) && run == this) _drawn.Remove(cell);
            foreach (var cell in _fallen) if (_drawn.TryGetValue(cell, out var run) && run == this) _drawn.Remove(cell);
        }
    }
}
