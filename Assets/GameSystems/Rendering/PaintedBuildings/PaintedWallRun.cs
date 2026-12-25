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
// While the player has a gate put into the wall, its site goes up here, and the
// sections it replaces make way for it. The finished gate's own view takes it over.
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

        /// <summary>A gate that is being put into the wall.</summary>
        private sealed class Gate
        {
            public Entity Leader;                       // the cell that becomes the gate
            public readonly List<Entity> Replaced = new List<Entity>();
            public Transform Place;
            public PaintedBuildingBody Shown;
            public MeshRenderer Body, Flames;
            public float Done;                          // seconds since the work on it was
        }

        private const float LookEvery = 0.15f;
        private const float Least = 0.5f;               // metres: what is left of a cell beside a gatehouse, or nothing is drawn there
        private const float MakesWay = 1.4f;            // seconds a section takes to sink away for a gate
        private const float MovesUp = 0.5f;             // metres an end of a section moves each second, when a gate beside it comes or goes
        private const float Awaited = 1f;               // seconds a gate's site waits for the finished gate's own view

        private static readonly HashSet<Entity> _drawn = new HashSet<Entity>();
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
        private float _nextLook;
        private Gate _gate;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin() => _drawn.Clear();

        /// <summary>This cell of a wall is drawn as a painted section: its dust, smoke and collapse are too (BuildingEffectSystem).</summary>
        public static bool Shows(Entity cell) => _drawn.Contains(cell);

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
                    if (at[j] < at[i]) from = Mathf.Max(from, at[j] + open[j]); else to = Mathf.Min(to, at[j] - open[j]);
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
            _drawn.Add(cell);
            return new Section { Cell = cell, Place = place.transform };
        }

        private void Place(Section s)
        {
            var bend = PaintedBend.Between(On(s.From), On((s.From + s.To) * 0.5f), On(s.To), out var at, out var turned);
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
            if (!_left && (look || _gate != null)) PutIn(em, dt);
            _gone.Clear();
            foreach (var s in _sections.Values)
            {
                if (s.Shown == null) continue;
                bool makesWay = _gate != null && _gate.Replaced.Contains(s.Cell);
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
            if (s.Shown.Rises || !em.HasComponent<Health>(s.Cell)) return false;
            var health = em.GetComponentData<Health>(s.Cell);
            if (health.Max > 0) s.Shown.Hurt((float)health.Value / health.Max, _unseen);
            return false;
        }

        // ─── A gate is put into it ────────────────────────────────────────

        /// <summary>The work on a gate goes on, is done, or was given up (WallSegmentUpgradeState).</summary>
        private void PutIn(EntityManager em, float dt)
        {
            bool work = em.Exists(_segment) && em.HasComponent<WallSegmentUpgradeState>(_segment);
            if (work)
            {
                var state = em.GetComponentData<WallSegmentUpgradeState>(_segment);
                if (_gate == null && !Begin(em, state.FocusInstance)) return;
                _gate.Shown.Build(state.Total > 0f ? Mathf.Clamp01(1f - state.Remaining / state.Total) : 1f, false);
                _gate.Shown.Tick(dt, true);
                return;
            }
            if (_gate == null) return;
            bool made = em.Exists(_gate.Leader) && em.HasComponent<WallGateTag>(_gate.Leader);
            if (made)
            {
                _gate.Shown.Build(1f, false);
                _gate.Shown.Finish();
                var views = EntityViewManager.Instance;
                if (views != null && views.TryGetView(_gate.Leader, out var view) && view != null && view.GetComponentInChildren<PaintedBuilding>() is PaintedBuilding painted)
                {
                    painted.Adopt(_gate.Shown, _gate.Body, _gate.Flames);
                    Destroy(_gate.Place.gameObject);
                    _gate = null;
                    return;
                }
                _gate.Shown.Tick(dt, true);
                if ((_gate.Done += dt) < Awaited) return;
            }
            // Given up, or its view shows something else: the site sinks away.
            if (made) _gate.Shown.Destroy(); else PaintedRemains.Of(_gate.Shown, _gate.Place);
            Destroy(_gate.Place.gameObject);
            _gate = null;
        }

        private bool Begin(EntityManager em, Entity focus)
        {
            byte level = WallTiers.ArtLevelOf(em, _segment), culture = WallTiers.ArtCultureOf(em, _segment);
            var art = WallModuleArt.ForTier(WallModuleArt.WallPart.Gate, level, AlanthorWall.GateSpanMetres, true, 1f, culture);
            if (art == null || art.Painted == null) return false;
            using var members = AlanthorWall.PickGateRegionInstances(em, _segment, focus, Unity.Collections.Allocator.Temp);
            if (members.Length == 0 || !_sections.TryGetValue(members[members.Length / 2], out var middle)) return false;
            var gate = new Gate { Leader = middle.Cell };
            for (int i = 0; i < members.Length; i++) gate.Replaced.Add(members[i]);
            // Where the gate's own view will stand: level, on the ground of its middle, turned as its cell is, and half round as
            // every building's view is (PresentationSpawnSystem.VisualRotation).
            var stands = em.GetComponentData<Unity.Transforms.LocalTransform>(middle.Cell);
            var place = new GameObject("Gate Site") { layer = gameObject.layer };
            place.transform.SetParent(transform, false);
            var at = (Vector3)stands.Position;
            at.y = TerrainUtility.GetHeight(at.x, at.z);
            place.transform.SetPositionAndRotation(at, (Quaternion)stands.Rotation * Quaternion.Euler(0f, 180f, 0f) * art.Normalise.rotation);
            place.transform.localScale = middle.Place.localScale;
            gate.Place = place.transform;
            gate.Body = Instantiate(art.Painted.body, place.transform);
            gate.Body.gameObject.layer = gameObject.layer;
            if (art.Painted.flames != null)
            {
                gate.Flames = Instantiate(art.Painted.flames, place.transform);
                gate.Flames.gameObject.layer = gameObject.layer;
            }
            gate.Shown = new PaintedBuildingBody(place.transform, art.Painted.model, gate.Body, gate.Flames);
            gate.Shown.Own(_owner);
            gate.Shown.Build(0f, false);
            gate.Shown.Stand();
            _gate = gate;
            return true;
        }

        private void OnDestroy()
        {
            _gate?.Shown.Destroy();
            foreach (var s in _sections.Values) s.Shown?.Destroy();
            foreach (var cell in _sections.Keys) _drawn.Remove(cell);
            foreach (var cell in _fallen) _drawn.Remove(cell);
        }
    }
}
