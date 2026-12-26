// CurseGroundSystem.cs
// CURSED GROUND (Territory_Claims.md §6.9, 2026-10-16): the field the curse
// spreads over the map — the ONE answer to "is this ground cursed" for the
// hostile-ground debuff, the claim rule, the terrain crystal, the crystal
// shelf, the minimap and the AI's routes.
//
// The cells are TRIANGLES since 2026-12-26 (CurseLattice), not the build grid's
// squares: the curse's edge runs along their sides at every angle. A cell is
// clean or cursed; a cursed cell remembers the curse node that FEEDS it (by the
// index of the cell the node stands in, which is stable across saves where
// entity indices are not).
//
//   * a node curses its nodeAuraRadius circle at once when it rises;
//   * every groundCreepSeconds the front creeps — each clean passable cell
//     beside cursed ground turns cursed with groundCreepChance, varied by a
//     seeded coarse noise so the edge grows in fingers — up to
//     groundCreepMaxDistance from the feeding node. A cell the curse touches on
//     two sides, or on all three, turns much sooner (groundFillBias), and one
//     that clean ground touches so recedes much sooner: gaps close and single
//     points break off, and the front stays a broken edge instead of a comb;
//   * standing curse units stain the cells around them (no distance limit);
//   * a sacrifice curses a disk where the creature died (CurseDisk);
//   * when a node dies its ground is orphaned: adopted by a neighbouring cell
//     still fed by a living node, else receding from the clean edge inward;
//   * (2026-10-18) in a territory OWNED by a faction that has chosen a
//     culture other than Runai, cursed ground fades from its clean edge
//     inward the same way, even while its node lives -- but never inside a
//     living node's own circle (section 6.9.8);
//   * (2026-10-18) a Litharch's Cleanse keeps a growing circle free of curse
//     and thins a falloff band around it (section 6.9.7, LitharchCleanse),
//     applied after the step's creep and stains so the circle always ends clean.
//
// Simulation state: lockstep clock only, integer-hashed chances, fixed scan
// order, every change applied after the scan (so a pass never reads its own
// writes). The checksum goes into the lockstep state hash; the arrays are
// plain fields, which SnapshotState saves with the system.

using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.World.Regions;

namespace TheWaningBorder.Border
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(VeilExposureSystem))]
    public partial class CurseGroundSystem : SystemBase
    {
        private const float NoiseMetres = 10f;   // between two points of the creep noise

        private static CurseGroundSystem _instance;

        // ── State (saved with the system) ───────────────────────────────
        private bool _ready;
        private int _epoch = int.MinValue;
        private int _w, _h;           // triangles in a strip, strips
        private float _minX, _minZ, _sizeX, _sizeZ;
        private int[] _feed;          // 0 = clean, else feeding node's cell index + 1
        private int[] _region;        // territory cache: int.MinValue unknown
        private int[] _regionCursed;  // cursed cells per territory
        private byte[] _near;         // cursed cells that reach into each square of 2 m: most questions end there
        private byte[] _ground;       // what ground each cell has (Ground); 0 = not asked yet
        private int _groundMask;      // the PassabilityGrid's mask it was asked of
        private int[] _knownNodes = System.Array.Empty<int>();   // sorted node keys seen alive
        private float2[] _knownAt = System.Array.Empty<float2>();  // where each of them stands
        private int _step;
        private float _clock;
        private int _version;
        private uint _checksum;
        private uint _seed;

        private EntityQuery _nodeQuery;
        private EntityQuery _curseUnitQuery;
        private readonly byte[] _cultures = new byte[64];
        private bool[] _fades = System.Array.Empty<bool>();
        private readonly uint[] _creepQ = new uint[4], _recedeQ = new uint[4];   // by sides at the front
        private readonly List<int> _changeIdx = new List<int>(1024);
        private readonly List<int> _changeFeed = new List<int>(1024);

        // ── Public read API ──────────────────────────────────────────────

        /// <summary>The field exists this match.</summary>
        public static bool Ready => _instance != null && _instance._ready;
        /// <summary>Bumped on every change; presentation repaints on it.</summary>
        public static int Version => _instance != null ? _instance._version : 0;
        /// <summary>Order-independent hash of every cursed cell and its feed.</summary>
        public static uint Checksum => _instance != null && _instance._ready ? _instance._checksum : 0u;
        /// <summary>The map the field lies over: its south-west corner, and how large it is.</summary>
        public static float2 Origin => _instance != null ? new float2(_instance._minX, _instance._minZ) : float2.zero;
        public static float2 Size => _instance != null ? new float2(_instance._sizeX, _instance._sizeZ) : float2.zero;
        /// <summary>The triangles it is kept in; null while there is no field.</summary>
        public static CurseLattice Lattice => Ready ? _instance.Cells : null;

        /// <summary>Is this cell of the lattice cursed?</summary>
        public static bool CursedCell(int cell)
        {
            var s = _instance;
            return s != null && s._ready && (uint)cell < (uint)s._feed.Length && s._feed[cell] != 0;
        }

        /// <summary>Every cell of the lattice, 1 where it is cursed. Returns how many are.</summary>
        public static int CopyCursed(NativeArray<byte> into)
        {
            var s = _instance;
            if (s == null || !s._ready || into.Length != s._feed.Length) return 0;
            int cursed = 0;
            for (int i = 0; i < s._feed.Length; i++)
            {
                byte c = s._feed[i] != 0 ? (byte)1 : (byte)0;
                cursed += c;
                into[i] = c;
            }
            return cursed;
        }

        /// <summary>Is the ground at world (x, z) cursed?</summary>
        public static bool IsCursed(float x, float z)
        {
            var s = _instance;
            if (s == null || !s._ready) return false;
            var cells = s.Cells;
            int square = cells.SquareAt(x, z);
            return square >= 0 && s._near[square] != 0 && s._feed[cells.At(x, z)] != 0;
        }

        /// <summary>Does territory <paramref name="t"/> have ANY cursed ground
        /// (§6.9.4: then it cannot gain claim for a player)?</summary>
        public static bool TerritoryHasCurse(int t)
        {
            var s = _instance;
            return s != null && s._ready && s._regionCursed != null
                   && (uint)t < (uint)s._regionCursed.Length && s._regionCursed[t] > 0;
        }

        /// <summary>
        /// Curse every passable cell within <paramref name="radius"/> of
        /// <paramref name="pos"/> at once — a sacrifice (§6.9.5). Fed by the
        /// nearest living curse node; with none alive, nothing happens (there
        /// is no node for the ground to belong to). Called from the
        /// simulation (the ability executor), so it is deterministic.
        /// </summary>
        public static void CurseDisk(float3 pos, float radius)
        {
            var s = _instance;
            if (s == null || !s._ready || radius <= 0f) return;
            s.StampDisk(pos.xz, radius, nodeKey: -1);
        }

        /// <summary>
        /// Clear every cursed cell within <paramref name="radius"/> of
        /// <paramref name="pos"/> at once -- a Litharch's Cleanse landing
        /// (section 6.9.7), with its <paramref name="falloff"/> band thinned
        /// at once too (2026-10-19: the cast is immediate). Called from the
        /// simulation (the ability executor), so it is deterministic.
        /// Returns the cursed cells it cleared - what the cleansing act is
        /// paid for in religion points (Religion.md section 1.2).
        /// </summary>
        public static int ClearDisk(float3 pos, float radius, float falloff = 0f)
        {
            var s = _instance;
            if (s == null || !s._ready || radius <= 0f) return 0;
            return s.ClearCircle(pos.xz, radius, falloff);
        }

        /// <summary>
        /// The cursed cell nearest <paramref name="from"/> within
        /// <paramref name="radius"/> whose territory passes
        /// <paramref name="territoryOk"/> — where an AI Litharch should aim
        /// its Cleanse: a cell in whose middle one can stand. A bounded window,
        /// scanned in a fixed order (ties go to the first found), so every peer
        /// picks the same cell.
        /// </summary>
        public static bool TryNearestCursed(float3 from, float radius, System.Func<int, bool> territoryOk,
                                            out float3 cell)
        {
            cell = default;
            var s = _instance;
            if (s == null || !s._ready || radius <= 0f) return false;
            var cells = s.Cells;
            cells.Window(from.xz, radius, out int2 lo, out int2 hi);
            float best = radius * radius;
            bool found = false;
            for (int y = lo.y; y <= hi.y; y++)
            for (int x = lo.x; x <= hi.x; x++)
            {
                int i = y * s._w + x;
                if (s._feed[i] == 0) continue;
                float2 centre = cells.Centre(i);
                float d2 = math.distancesq(centre, from.xz);
                if (d2 >= best || !OpenGround(centre)) continue;
                if (territoryOk != null && !territoryOk(s.RegionOf(i))) continue;
                best = d2;
                cell = new float3(centre.x, from.y, centre.y);
                found = true;
            }
            return found;
        }

        // ── Lifecycle ────────────────────────────────────────────────────

        protected override void OnCreate()
        {
            _instance = this;
            _nodeQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<SmallNodeTag, FactionTag, LocalTransform, Health>()
                .Build(this);
            _curseUnitQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<BorderUnitTag, LocalTransform, Health>()
                .Build(this);
        }

        protected override void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        protected override void OnUpdate()
        {
            _instance = this;
            var lockstep = TheWaningBorder.Multiplayer.LockstepManager.Instance;
            if (lockstep != null && !lockstep.IsSimulationRunning) return;

            // A new match in the same process: everything starts over. So does a
            // field in other cells than these (a game saved before 2026-12-26).
            if (_epoch != SimCadence.Epoch || (_ready && (_near == null || _ground == null || _feed.Length != Cells.Count)))
            {
                _epoch = SimCadence.Epoch;
                _ready = false;
            }
            if (!_ready && !TryInit()) return;

            var cfg = TheWaningBorder.Data.Border.BorderSettings.Get();
            float interval = cfg != null ? math.max(0.5f, cfg.groundCreepSeconds) : 2f;
            _clock += SystemAPI.Time.DeltaTime;
            if (_clock < interval) return;
            _clock -= interval;
            _step++;
            Step(cfg);
        }

        private bool TryInit()
        {
            if (!RegionMap.Ready || !TheWaningBorder.Influence.PlayerInfluenceMap.Ready) return false;
            // Passable() reads the terrain mask: wait for it, so the first
            // stamp never lands on a mountain on one peer and not another.
            var grid = TheWaningBorder.World.Terrain.PassabilityGrid.Instance;
            if (grid != null && !grid.IsMaskReady) return false;
            var min = TheWaningBorder.Influence.PlayerInfluenceMap.WorldMin;
            var size = TheWaningBorder.Influence.PlayerInfluenceMap.WorldSize;
            if (size.x <= 0f || size.y <= 0f) return false;

            _minX = min.x;
            _minZ = min.y;
            _sizeX = size.x;
            _sizeZ = size.y;
            var cells = Cells;
            _w = cells.Width;
            _h = cells.Height;
            int n = cells.Count;
            _feed = new int[n];
            _region = new int[n];
            for (int i = 0; i < n; i++) _region[i] = int.MinValue;
            _regionCursed = new int[math.max(1, RegionMap.Count)];
            _near = new byte[cells.SquaresX * cells.SquaresZ];
            _ground = new byte[n];
            _groundMask = 0;
            _knownNodes = System.Array.Empty<int>();
            _knownAt = System.Array.Empty<float2>();
            _step = 0;
            _clock = 0f;
            _checksum = 0u;
            _version++;
            _seed = (uint)GameSettings.SpawnSeed ^ 0x9E3779B9u;
            _ready = true;
            UnityEngine.Debug.Log($"[CurseGround] field ready: {_h} strips of {_w} triangles over {_sizeX:F0} x {_sizeZ:F0} m from ({_minX:F0},{_minZ:F0}).");
            return true;
        }

        // ── One step ─────────────────────────────────────────────────────

        private void Step(TheWaningBorder.Data.Border.BorderSettingsSO cfg)
        {
            float radius = cfg != null ? cfg.nodeAuraRadius : 20f;
            float creepChance = cfg != null ? cfg.groundCreepChance : 0.08f;
            float creepMax = cfg != null ? cfg.groundCreepMaxDistance : 40f;
            float stainRadius = cfg != null ? cfg.groundStainRadius : 3f;
            float stainChance = cfg != null ? cfg.groundStainChance : 0.35f;
            float recedeChance = cfg != null ? cfg.groundRecedeChance : 0.1f;
            float bias = cfg != null ? cfg.groundFillBias : 3f;
            var cells = Cells;

            // Living curse nodes, by cell key, in key order.
            var nodes = LivingNodes(out var nodePos);

            // 1. A node that rose since the last step curses its circle at once.
            for (int k = 0; k < nodes.Length; k++)
                if (System.Array.BinarySearch(_knownNodes, nodes[k]) < 0)
                    StampDisk(nodePos[k], radius, nodes[k]);
            _knownNodes = nodes;
            _knownAt = nodePos;

            // Territories whose owner has chosen a culture other than Runai:
            // their cursed ground fades from the edge (section 6.9.8).
            ComputeFades();

            // 2. Creep, adoption and receding: one scan, changes applied after.
            Chances(_creepQ, creepChance, bias);
            Chances(_recedeQ, recedeChance, bias);
            _changeIdx.Clear();
            _changeFeed.Clear();

            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                int i = y * _w + x;
                int f = _feed[i];
                if (f != 0)
                {
                    if (IsAlive(f - 1))
                    {
                        // Owned by a cultured faction: the clean edge eats inward,
                        // but never inside the living node's own circle.
                        int t = RegionOf(i);
                        if ((uint)t < (uint)_fades.Length && _fades[t]
                            && Roll(i, 5u) < _recedeQ[CleanSides(x, y)]
                            && cells.Reach(i, NodeAt(f - 1)) > radius)
                        { _changeIdx.Add(i); _changeFeed.Add(0); }
                        continue;
                    }
                    // Orphaned: adopt a living neighbour's feed, else recede at the clean edge.
                    int adopt = LivingNeighbourFeed(x, y, out _);
                    if (adopt != 0) { _changeIdx.Add(i); _changeFeed.Add(adopt); continue; }
                    if (Roll(i, 2u) < _recedeQ[CleanSides(x, y)])
                    { _changeIdx.Add(i); _changeFeed.Add(0); }
                    continue;
                }

                int g = LivingNeighbourFeed(x, y, out int sides);
                if (g == 0) continue;
                uint chance = (uint)((ulong)_creepQ[sides] * (uint)(64 + Noise(cells.Centre(i))) / 192u);
                if (Roll(i, 1u) >= chance) continue;
                if (cells.Reach(i, NodeAt(g - 1)) > creepMax || !Passable(i)) continue;
                _changeIdx.Add(i);
                _changeFeed.Add(g);
            }

            // 3. Standing curse units stain the ground around them.
            Stain(stainRadius, ToQ16(stainChance));

            for (int c = 0; c < _changeIdx.Count; c++) SetFeed(_changeIdx[c], _changeFeed[c]);

            // 4. Litharchs' Cleanse: last, so a channelled circle ends every step clean.

            if (_step % 30 == 1)
            {
                int cursed = 0;
                for (int i = 0; i < _feed.Length; i++) if (_feed[i] != 0) cursed++;
                UnityEngine.Debug.Log($"[CurseGround] step {_step}: {cursed} cursed cells, {nodes.Length} living node(s).");
            }
        }

        /// <summary>The chance of a cell by how many of its three sides are at the front: none, the
        /// setting's own at one, <paramref name="bias"/> times as much for each further side.</summary>
        private static void Chances(uint[] q, float chance, float bias)
        {
            q[0] = 0u;
            for (int sides = 1; sides <= 3; sides++, chance *= bias) q[sides] = ToQ16(chance);
        }

        /// <summary>Per territory: is it owned by a faction whose chosen
        /// culture lets its ground shed the curse (any culture but Runai --
        /// the Runai make their peace with the curse instead)?</summary>
        private void ComputeFades()
        {
            int n = RegionMap.Count;
            if (_fades.Length != n) _fades = new bool[n];
            CultureConfig.GetCompletedCultures(EntityManager, _cultures);
            for (int t = 0; t < n; t++)
            {
                int owner = TerritoryOwnership.OwnerOf(t);
                byte culture = owner >= 0 && owner < _cultures.Length ? _cultures[owner] : Cultures.None;
                _fades[t] = culture != Cultures.None && culture != Cultures.Runai;
            }
        }

        /// <summary>Clear the cursed cells within <paramref name="radius"/>; in
        /// the <paramref name="falloff"/> band beyond it the chance falls from 1
        /// at the circle to 0 at the band's outer edge. The dice fall for each
        /// CORNER, and a cell goes when all of its three do: so the clean ground
        /// ends in one ragged line, and leaves no crumbs.</summary>
        private int ClearCircle(float2 p, float radius, float falloff)
        {
            var cells = Cells;
            int cleared = 0;
            falloff = math.max(0f, falloff);
            cells.Window(p, radius + falloff, out int2 lo, out int2 hi);
            for (int y = lo.y; y <= hi.y; y++)
            for (int x = lo.x; x <= hi.x; x++)
            {
                int i = y * _w + x;
                if (_feed[i] == 0) continue;
                CurseLattice.CornersOf(i, _w, out int a, out int b, out int c);
                if (!Goes(cells, a, p, radius, falloff) || !Goes(cells, b, p, radius, falloff) || !Goes(cells, c, p, radius, falloff)) continue;
                SetFeed(i, 0);
                cleared++;
            }
            return cleared;
        }

        private bool Goes(CurseLattice cells, int corner, float2 p, float radius, float falloff)
        {
            float beyond = cells.CornerReach(corner, p) - radius;
            return beyond <= 0f || (beyond < falloff && Roll(corner, 6u) < ToQ16(1f - beyond / falloff));
        }

        /// <summary>Where the living node keyed <paramref name="nodeKey"/> stands.</summary>
        private float2 NodeAt(int nodeKey) => _knownAt[System.Array.BinarySearch(_knownNodes, nodeKey)];

        private int[] LivingNodes(out float2[] positions)
        {
            using var xfs = _nodeQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var facs = _nodeQuery.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var hps = _nodeQuery.ToComponentDataArray<Health>(Allocator.Temp);
            var cells = Cells;
            var keys = new List<int>(xfs.Length);
            var pos = new List<float2>(xfs.Length);
            for (int i = 0; i < xfs.Length; i++)
            {
                if (facs[i].Value != Faction.Border || hps[i].Value <= 0) continue;
                int key = cells.At(xfs[i].Position.x, xfs[i].Position.z);
                if (key < 0) continue;
                keys.Add(key);
                pos.Add(new float2(xfs[i].Position.x, xfs[i].Position.z));
            }
            // Sort by key so the result does not depend on chunk order.
            var order = new int[keys.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            System.Array.Sort(order, (a, b) => keys[a].CompareTo(keys[b]));
            var outKeys = new int[order.Length];
            positions = new float2[order.Length];
            int n = 0;
            for (int i = 0; i < order.Length; i++)
            {
                if (n > 0 && outKeys[n - 1] == keys[order[i]]) continue;   // two nodes in one cell
                outKeys[n] = keys[order[i]];
                positions[n] = pos[order[i]];
                n++;
            }
            if (n != outKeys.Length)
            {
                System.Array.Resize(ref outKeys, n);
                System.Array.Resize(ref positions, n);
            }
            return outKeys;
        }

        private void Stain(float radius, uint chanceQ)
        {
            if (radius <= 0f || chanceQ == 0u || _knownNodes.Length == 0) return;
            using var ents = _curseUnitQuery.ToEntityArray(Allocator.Temp);
            using var xfs = _curseUnitQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var hps = _curseUnitQuery.ToComponentDataArray<Health>(Allocator.Temp);
            // Unit order follows the query; each unit's cells are rolled with
            // cell-and-step hashes, and the change list resolves duplicates by
            // first write — so the result is order-independent anyway.
            var em = EntityManager;
            var cells = Cells;
            for (int u = 0; u < ents.Length; u++)
            {
                if (hps[u].Value <= 0 || !IsStanding(em, ents[u])) continue;
                float2 p = xfs[u].Position.xz;
                cells.Window(p, radius, out int2 lo, out int2 hi);
                for (int y = lo.y; y <= hi.y; y++)
                for (int x = lo.x; x <= hi.x; x++)
                {
                    int i = y * _w + x;
                    if (_feed[i] != 0 || Roll(i, 3u) >= chanceQ) continue;
                    if (cells.Reach(i, p) > radius || !Passable(i)) continue;
                    int g = LivingNeighbourFeed(x, y, out _);
                    if (g == 0) g = NearestNodeKey(cells.Centre(i)) + 1;
                    if (g == 0) continue;
                    _changeIdx.Add(i);
                    _changeFeed.Add(g);
                }
            }
        }

        /// <summary>§6.2's standing rule: idle, or ordered somewhere within
        /// a few metres of where it is (a unit marching through stains nothing).</summary>
        private static bool IsStanding(EntityManager em, Entity e)
        {
            float3 here = em.GetComponentData<LocalTransform>(e).Position;
            float3 dest;
            if (em.HasComponent<MoveCommand>(e) && em.IsComponentEnabled<MoveCommand>(e))
                dest = em.GetComponentData<MoveCommand>(e).Destination;
            else if (em.HasComponent<DesiredDestination>(e) && em.GetComponentData<DesiredDestination>(e).Has != 0)
                dest = em.GetComponentData<DesiredDestination>(e).Position;
            else
                return true;
            float dx = dest.x - here.x, dz = dest.z - here.z;
            return dx * dx + dz * dz < 36f;
        }

        // ── Cell helpers ─────────────────────────────────────────────────

        /// <summary>The same triangles for every match on this map, so the lattice keeps them and no save does.</summary>
        private CurseLattice Cells => CurseLattice.Over(new float2(_minX, _minZ), new float2(_sizeX, _sizeZ));

        private bool IsAlive(int nodeKey) => System.Array.BinarySearch(_knownNodes, nodeKey) >= 0;

        /// <summary>The cell below one that points up, above one that points down.</summary>
        private int Across(int x, int y)
        {
            int i = y * _w + x + (CurseLattice.PointsUp(x, y) ? -_w : _w);
            return (uint)i < (uint)_feed.Length ? i : -1;
        }

        /// <summary>Feed (key + 1) of a neighbour fed by a LIVING node, in a
        /// fixed order (before, after, across); 0 when there is none. And on how
        /// many sides there is one. Only where one can walk from it to here: the
        /// curse creeps round a cliff, never through it.</summary>
        private int LivingNeighbourFeed(int x, int y, out int sides)
        {
            int i = y * _w + x, j, f, first = 0, after = CurseLattice.PointsUp(x, y) ? 1 : 2;
            sides = 0;
            if (x > 0 && (f = _feed[i - 1]) != 0 && IsAlive(f - 1) && Reaches(i - 1, i, 3 - after)) { sides++; first = f; }
            if (x < _w - 1 && (f = _feed[i + 1]) != 0 && IsAlive(f - 1) && Reaches(i + 1, i, after)) { sides++; if (first == 0) first = f; }
            if ((j = Across(x, y)) >= 0 && (f = _feed[j]) != 0 && IsAlive(f - 1) && Reaches(j, i, 0)) { sides++; if (first == 0) first = f; }
            return first;
        }

        /// <summary>Does the curse creep from a cell to the one across <paramref name="side"/> of it? That side
        /// has to be open somewhere. And ground a cliff cuts in two hands nothing on: it lies on both sides of it.</summary>
        private bool Reaches(int from, int cell, int side) => (Ground(cell) & (OpenSide << side)) != 0 && (Ground(from) & CutInTwo) == 0;

        /// <summary>On how many of its sides a cell touches clean ground, or the field's end.</summary>
        private int CleanSides(int x, int y)
        {
            int i = y * _w + x, j = Across(x, y);
            return (x == 0 || _feed[i - 1] == 0 ? 1 : 0) + (x == _w - 1 || _feed[i + 1] == 0 ? 1 : 0) + (j < 0 || _feed[j] == 0 ? 1 : 0);
        }

        private int NearestNodeKey(float2 p)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int k = 0; k < _knownNodes.Length; k++)
            {
                float d = math.distancesq(_knownAt[k], p);
                if (d < bestD) { bestD = d; best = _knownNodes[k]; }
            }
            return best;
        }

        /// <summary>Unclaimable ground (no territory) is never cursed, and
        /// neither is UNWALKABLE ground inside a territory (2026-10-17):
        /// mountains, cliff faces, deep water, forest — anything the
        /// PassabilityGrid's terrain mask blocks. The terrain mask is built once
        /// from the map, so every peer reads the same answer. Buildings are no
        /// obstacle (their cells are stamped, not terrain-blocked). A cell with
        /// any walkable ground in it can be cursed: no clean slivers are left
        /// along the foot of a cliff.</summary>
        private bool Passable(int i) => RegionOf(i) != RegionMap.None && (Ground(i) & Walkable) != 0;

        private const byte Asked = 1, Walkable = 2, CutInTwo = 4, OpenSide = 8;     // OpenSide << 0, 1, 2: the cell's three sides
        private const int Steps = 6;                                                // of its sides between two points it is asked of

        /// <summary>What ground a cell has: whether there is any to walk on, whether a cliff cuts that in
        /// two, and which of its sides are open somewhere. Asked of 28 points about half a metre apart,
        /// once for as long as the mask stays the same.</summary>
        private byte Ground(int i)
        {
            var grid = TheWaningBorder.World.Terrain.PassabilityGrid.Instance;
            if (grid == null || !grid.IsMaskReady) return Walkable | OpenSide | OpenSide << 1 | OpenSide << 2;
            if (_groundMask != grid.MaskGeneration)
            {
                System.Array.Clear(_ground, 0, _ground.Length);
                _groundMask = grid.MaskGeneration;
            }
            byte known = _ground[i];
            if (known != 0) return known;

            // Points (u, v), u + v <= Steps: v rows up from side 0, u steps along it. One bit each, 8 bits a row.
            Cells.Corners(i, out float2 a, out float2 b, out float2 c);
            ulong open = 0ul, all = 0ul;
            for (int v = 0; v <= Steps; v++)
            for (int u = 0; u <= Steps - v; u++)
            {
                float2 p = a + (b - a) * (u / (float)Steps) + (c - a) * (v / (float)Steps);
                ulong bit = 1ul << (v * 8 + u);
                all |= bit;
                if (Open(grid, p)) open |= bit;
                else continue;
                if (v == 0) known |= OpenSide;
                if (u + v == Steps) known |= OpenSide << 1;
                if (u == 0) known |= OpenSide << 2;
            }
            if (open != 0ul) known |= Walkable;
            if (open != 0ul && open != all)
            {
                // From one of them to all it is joined to; are any left?
                ulong joined = open & (~open + 1ul), before;
                do
                {
                    before = joined;
                    joined |= (joined << 1 | joined >> 1 | joined << 8 | joined >> 8 | joined << 7 | joined >> 7) & open;
                } while (joined != before);
                if (joined != open) known |= CutInTwo;
            }
            return _ground[i] = (byte)(known | Asked);
        }

        /// <summary>Can the ground there be walked on?</summary>
        private static bool OpenGround(float2 p)
        {
            var grid = TheWaningBorder.World.Terrain.PassabilityGrid.Instance;
            return grid == null || !grid.IsMaskReady || Open(grid, p);
        }

        private static bool Open(TheWaningBorder.World.Terrain.PassabilityGrid grid, float2 p)
        {
            int2 square = grid.WorldToCell(new float3(p.x, 0f, p.y));
            // A bridge over a chasm is a way across, not ground to curse (maps
            // with overpasses; elsewhere a deck-only cell reads as it always did).
            if (TheWaningBorder.World.Terrain.BridgeSurface.HasOverpass && grid.IsBridgeDeckOnly(square)) return false;
            return grid.GetCell(square) != TheWaningBorder.World.Terrain.PassabilityGrid.TerrainBlocked;
        }

        /// <summary>The territory a cell lies in: the one in its middle, or where there is none (it
        /// hangs over the territory's outer edge) the one nearest its corners.</summary>
        private int RegionOf(int i)
        {
            int r = _region[i];
            if (r != int.MinValue) return r;
            var cells = Cells;
            float2 centre = cells.Centre(i);
            cells.Corners(i, out float2 a, out float2 b, out float2 c);
            r = RegionAt(centre);
            if (r == RegionMap.None) r = RegionAt(math.lerp(centre, a, 0.6f));
            if (r == RegionMap.None) r = RegionAt(math.lerp(centre, b, 0.6f));
            if (r == RegionMap.None) r = RegionAt(math.lerp(centre, c, 0.6f));
            _region[i] = r;
            return r;
        }

        private int RegionAt(float2 p) => p.x < _minX || p.y < _minZ || p.x > _minX + _sizeX || p.y > _minZ + _sizeZ ? RegionMap.None : RegionMap.RegionAt(p.x, p.y);

        private void StampDisk(float2 p, float radius, int nodeKey)
        {
            int key = nodeKey >= 0 ? nodeKey : NearestNodeKey(p);
            if (key < 0) return;
            var cells = Cells;
            cells.Window(p, radius, out int2 lo, out int2 hi);
            for (int y = lo.y; y <= hi.y; y++)
            for (int x = lo.x; x <= hi.x; x++)
            {
                int i = y * _w + x;
                if (cells.Reach(i, p) > radius) continue;
                int f = _feed[i];
                if (f != 0 && IsAlive(f - 1)) continue;   // never steal a living node's ground
                if (!Passable(i)) continue;
                SetFeed(i, key + 1);
            }
        }

        private void SetFeed(int i, int feed)
        {
            int old = _feed[i];
            if (old == feed) return;
            unchecked
            {
                if (old != 0) _checksum ^= Mix((uint)i, (uint)old);
                if (feed != 0) _checksum ^= Mix((uint)i, (uint)feed);
            }
            int t = RegionOf(i);
            if ((uint)t < (uint)_regionCursed.Length)
            {
                if (old == 0 && feed != 0) _regionCursed[t]++;
                else if (old != 0 && feed == 0) _regionCursed[t]--;
            }
            if (old == 0 || feed == 0) Near(i, feed != 0 ? 1 : -1);
            _feed[i] = feed;
            _version++;
        }

        /// <summary>One cursed cell more or less in every square of 2 m it can reach into.</summary>
        private void Near(int i, int by)
        {
            var cells = Cells;
            cells.Corners(i, out float2 a, out float2 b, out float2 c);
            cells.Squares(math.min(a, math.min(b, c)), math.max(a, math.max(b, c)), out int2 lo, out int2 hi);
            for (int z = lo.y; z <= hi.y; z++)
            for (int x = lo.x; x <= hi.x; x++)
                _near[z * cells.SquaresX + x] = (byte)(_near[z * cells.SquaresX + x] + by);
        }

        // ── Deterministic randomness ─────────────────────────────────────

        private static uint ToQ16(float chance) => (uint)math.clamp((int)(chance * 65536f), 0, 65536);

        /// <summary>A number from 0 to 65535 for a cell, or a corner, in this step.</summary>
        private uint Roll(int i, uint salt) =>
            Mix(Mix((uint)i, salt), (uint)_step * 2654435761u ^ _seed) & 0xFFFFu;

        /// <summary>Coarse value noise, 0..255, bilinear between points
        /// NoiseMetres apart — the organic variation of the creep.</summary>
        private int Noise(float2 p)
        {
            p = (p - new float2(_minX, _minZ)) / NoiseMetres;
            float2 g = math.floor(p), f = p - g;
            int gx = (int)g.x, gy = (int)g.y;
            uint a = Mix((uint)gx, (uint)gy ^ _seed) & 255u;
            uint b = Mix((uint)(gx + 1), (uint)gy ^ _seed) & 255u;
            uint c = Mix((uint)gx, (uint)(gy + 1) ^ _seed) & 255u;
            uint d = Mix((uint)(gx + 1), (uint)(gy + 1) ^ _seed) & 255u;
            return (int)math.lerp(math.lerp(a, b, f.x), math.lerp(c, d, f.x), f.y);
        }

        internal static uint Mix(uint a, uint b)
        {
            unchecked
            {
                uint h = a * 0x85EBCA6Bu ^ (b + 0x9E3779B9u + (a << 6) + (a >> 2));
                h ^= h >> 16; h *= 0x7FEB352Du;
                h ^= h >> 15; h *= 0x846CA68Bu;
                h ^= h >> 16;
                return h;
            }
        }
    }
}
