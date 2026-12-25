// MusicManager.Director.cs
// What the match is doing, for the mixer in MusicManager.cs
// (docs/Design/Music.md): is the local player fighting, did a battle just end
// and who won it, is the camera on a base, is an army marching across the
// screen, did something notable happen.
//
// Presentation only. It READS the world (and drains one count the simulation
// only writes, SimSignals.Fight), and nothing here is read back by the
// simulation, so it cannot affect lockstep.

using System.Collections.Generic;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Diagnostics;
using TheWaningBorder.Core.Replay;
using TheWaningBorder.Entities;
using TheWaningBorder.World.FogOfWar;
using TheWaningBorder.World.Regions;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace TheWaningBorder.Audio
{
    public partial class MusicManager
    {
        // What the mixer reads.
        private bool _inCombat;
        private bool _baseInView;
        private bool _marchOnScreen;

        // Match time, seconds: stands still while the game is paused, so a pause
        // neither ends a battle nor lets an event slip past the opening grace.
        private float _clock;
        private float _nextObserve;

        // Combat.
        private float _hitWindowStart;
        private int _hitsInWindow;
        private float _lastHit;
        private int _killsAtStart, _lossesAtStart;

        // Notable events: the last values seen, to tell a change.
        private bool _eventsBaselined;
        private int _territories;
        private bool _aged;
        private int _fallenLandmarks;

        // The marching army.
        private Entity _marchGroup;
        private readonly List<Army> _armies = new List<Army>();

        private struct Army
        {
            public int Convoy;
            public int Soldiers;
            /// <summary>The largest formation of the army: its leader carries the sound.</summary>
            public Entity Lead;
            public int LeadSoldiers;
            public float3 LeadPos;
            public Faction Faction;
        }

        static readonly ComponentType[] QT_Buildings =
        {
            ComponentType.ReadOnly<BuildingTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.Exclude<WallTag>(), ComponentType.Exclude<PalisadeTag>(),
        };
        static CachedEntityQuery QC_Buildings;

        static readonly ComponentType[] QT_Formations =
            { ComponentType.ReadOnly<FormationGroup>(), ComponentType.ReadOnly<FormationMember>() };
        static CachedEntityQuery QC_Formations;

        static readonly ComponentType[] QT_Rubble = { ComponentType.ReadOnly<KeystoneRubble>() };
        static CachedEntityQuery QC_Rubble;

        /// <summary>The local player is in a battle (the war theme is up).</summary>
        public static bool InCombat => _instance != null && _instance._inMatch && _instance._inCombat;

        /// <summary>The camera looks at a base (the base ambience is up).</summary>
        public static bool LooksAtBase => _instance != null && _instance._inMatch && _instance._baseInView;

        private void ResetDirector()
        {
            _inCombat = false;
            _baseInView = false;
            _marchOnScreen = false;
            _clock = 0f;
            _nextObserve = 0f;
            _hitWindowStart = 0f;
            _hitsInWindow = 0;
            _lastHit = 0f;
            _eventsBaselined = false;
            _marchGroup = Entity.Null;
            SimSignals.TakeFights();
        }

        /// <summary>Once a frame while a match scene is up.</summary>
        private void Direct()
        {
            int hits = SimSignals.TakeFights();

            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated || !MatchLifecycle.MapPopulated) return;
            var em = world.EntityManager;

            // A replay seek re-runs the match in an instant: nothing it does is an
            // event, and what it leaves behind is the new starting point.
            if (ReplaySession.FastForwarding)
            {
                _inCombat = false;
                _hitsInWindow = 0;
                _eventsBaselined = false;
                return;
            }

            _clock += Time.deltaTime;
            Faction local = GameSettings.LocalPlayerFaction;

            TrackCombat(hits, local);
            FollowMarch(em);

            if (_clock < _nextObserve) return;
            _nextObserve = _clock + Mathf.Max(0.1f, _cfg.observeIntervalSeconds);

            var cam = Camera.main;
            if (cam != null)
            {
                _baseInView = BaseInView(em, cam, local);
                FindMarch(em, cam, local);
            }
            WatchEvents(em, local);
        }

        // ═══════════════════════════════════════════════════════════════
        // COMBAT AND THE BATTLE'S RESULT
        // ═══════════════════════════════════════════════════════════════

        private void TrackCombat(int hits, Faction local)
        {
            if (hits > 0)
            {
                if (_clock - _hitWindowStart > _cfg.combatEnterWindowSeconds)
                {
                    _hitWindowStart = _clock;
                    _hitsInWindow = 0;
                }
                _hitsInWindow += hits;
                _lastHit = _clock;

                if (!_inCombat && _hitsInWindow >= _cfg.combatEnterHits)
                {
                    _inCombat = true;
                    _killsAtStart = MatchScore.KillsOf(local);
                    _lossesAtStart = MatchScore.DeathsOf(local);
                }
                return;
            }

            if (!_inCombat || _clock - _lastHit < _cfg.combatExitQuietSeconds) return;

            _inCombat = false;
            _hitsInWindow = 0;

            // The end of the match has its own fanfare (AlertSounds).
            if (MatchLifecycle.MatchDecided) return;

            int kills = MatchScore.KillsOf(local) - _killsAtStart;
            int losses = MatchScore.DeathsOf(local) - _lossesAtStart;
            if (kills + losses < _cfg.battleMinCasualties) return;
            if (kills >= losses * _cfg.battleDecisiveRatio) Sting(MusicStinger.BattleWon);
            else if (losses >= kills * _cfg.battleDecisiveRatio) Sting(MusicStinger.BattleLost);
        }

        // ═══════════════════════════════════════════════════════════════
        // NOTABLE EVENTS
        // ═══════════════════════════════════════════════════════════════

        private void WatchEvents(EntityManager em, Faction local)
        {
            int territories = TerritoryOwnership.Ready ? TerritoryOwnership.CountOf(local) : 0;
            bool aged = CultureConfig.GetCompletedCulture(em, local) != Cultures.None;
            int fallen = FallenLandmarks(em);

            // The opening claims and a start-age promotion are the match being
            // set up, and a loaded game arrives with all of this already true.
            if (!_eventsBaselined)
            {
                if (_clock < _cfg.eventGraceSeconds) return;
                _eventsBaselined = true;
            }
            else if (territories > _territories || (aged && !_aged) || fallen > _fallenLandmarks)
            {
                Sting(MusicStinger.NotableEvent);
            }

            _territories = territories;
            _aged = aged;
            _fallenLandmarks = fallen;
        }

        /// <summary>The landmarks lying in rubble, anyone's.</summary>
        private static int FallenLandmarks(EntityManager em)
        {
            var q = QC_Rubble.Get(em, QT_Rubble);
            if (q.IsEmptyIgnoreFilter) return 0;
            using var rubble = q.ToComponentDataArray<KeystoneRubble>(Allocator.Temp);
            int n = 0;
            for (int i = 0; i < rubble.Length; i++)
                if (BuildingFactory.IsChoiceBuilding(rubble[i].BuildingId.ToString())) n++;
            return n;
        }

        // ═══════════════════════════════════════════════════════════════
        // A BASE IN VIEW
        // ═══════════════════════════════════════════════════════════════

        /// <summary>The ground point at the middle of the screen.</summary>
        internal static Vector3 LookPoint(Camera cam)
        {
            var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            var terrain = UnityEngine.Terrain.activeTerrain;
            float y = terrain != null ? terrain.transform.position.y : 0f;
            Vector3 p = cam.transform.position;
            // Twice: the second pass uses the ground height found by the first.
            for (int pass = 0; pass < 2; pass++)
            {
                if (ray.direction.y > -0.01f) break;
                p = ray.origin + ray.direction * ((y - ray.origin.y) / ray.direction.y);
                if (terrain == null) break;
                y = terrain.SampleHeight(p) + terrain.transform.position.y;
            }
            p.y = y;
            return p;
        }

        /// <summary>A side's buildings stand round the point the camera looks at:
        /// the player's own, an ally's, or another side's that the player can see
        /// right now (ground under fog never answers).</summary>
        private bool BaseInView(EntityManager em, Camera cam, Faction local)
        {
            Vector3 look = LookPoint(cam);
            float r2 = _cfg.baseRadius * _cfg.baseRadius;
            bool seeAll = GameSettings.IsSpectating;

            var q = QC_Buildings.Get(em, QT_Buildings);
            using var factions = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var places = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);

            const int Sides = 8;   // the player slots; the curse's nodes are not a base
            var counts = new NativeArray<int>(Sides, Allocator.Temp);
            bool found = false;
            for (int i = 0; i < factions.Length && !found; i++)
            {
                int side = (int)factions[i].Value;
                if (side < 0 || side >= Sides) continue;
                float3 p = places[i].Position;
                float dx = p.x - look.x, dz = p.z - look.z;
                if (dx * dx + dz * dz > r2) continue;
                if (!seeAll && Alliances.AreHostile(local, factions[i].Value)
                    && !FogOfWarSystem.IsVisibleToFaction(local, p)) continue;
                if (++counts[side] >= _cfg.baseMinBuildings) found = true;
            }
            counts.Dispose();
            return found;
        }

        // ═══════════════════════════════════════════════════════════════
        // A MARCHING ARMY
        // ═══════════════════════════════════════════════════════════════

        /// <summary>Pick the army whose march is heard: formations still on the
        /// move, summed per order (one order splits a large army into several
        /// formations that share a convoy number), large enough, with the leader on
        /// screen and in sight. The one nearest the middle of the screen wins.</summary>
        private void FindMarch(EntityManager em, Camera cam, Faction local)
        {
            _armies.Clear();
            var q = QC_Formations.Get(em, QT_Formations);
            if (!q.IsEmptyIgnoreFilter)
            {
                using var groups = q.ToEntityArray(Allocator.Temp);
                using var states = q.ToComponentDataArray<FormationGroup>(Allocator.Temp);
                for (int i = 0; i < groups.Length; i++)
                {
                    if (states[i].State != 0) continue;   // arrived
                    int soldiers = SoldiersIn(em, groups[i]);
                    if (soldiers <= 0) continue;

                    int slot = -1;
                    if (states[i].Convoy != 0)
                        for (int a = 0; a < _armies.Count; a++)
                            if (_armies[a].Convoy == states[i].Convoy
                                && (int)_armies[a].Faction == states[i].FactionIdx) { slot = a; break; }

                    if (slot < 0)
                    {
                        _armies.Add(new Army
                        {
                            Convoy = states[i].Convoy, Soldiers = soldiers,
                            Lead = groups[i], LeadSoldiers = soldiers,
                            LeadPos = states[i].LeaderPos, Faction = (Faction)states[i].FactionIdx,
                        });
                        continue;
                    }
                    var army = _armies[slot];
                    army.Soldiers += soldiers;
                    if (soldiers > army.LeadSoldiers)
                    {
                        army.Lead = groups[i];
                        army.LeadSoldiers = soldiers;
                        army.LeadPos = states[i].LeaderPos;
                    }
                    _armies[slot] = army;
                }
            }

            bool seeAll = GameSettings.IsSpectating;
            Entity best = Entity.Null;
            float3 bestPos = default;
            float bestOffCentre = float.MaxValue;
            for (int a = 0; a < _armies.Count; a++)
            {
                var army = _armies[a];
                if (army.Soldiers < _cfg.marchMinSoldiers) continue;
                Vector3 view = cam.WorldToViewportPoint(LeaderWorld(army.LeadPos));
                if (view.z <= 0f || view.x < 0f || view.x > 1f || view.y < 0f || view.y > 1f) continue;
                if (!seeAll && Alliances.AreHostile(local, army.Faction)
                    && !FogOfWarSystem.IsVisibleToFaction(local, army.LeadPos)) continue;
                float off = (view.x - 0.5f) * (view.x - 0.5f) + (view.y - 0.5f) * (view.y - 0.5f);
                // Keep the army already heard unless another is clearly nearer the middle.
                if (army.Lead == _marchGroup) off *= 0.5f;
                if (off >= bestOffCentre) continue;
                bestOffCentre = off;
                best = army.Lead;
                bestPos = army.LeadPos;
            }

            if (best != Entity.Null && (best != _marchGroup || _march.Gain <= 0f) && _marchAnchor != null)
            {
                // A new army, or the same one after silence: the source starts AT
                // the leader. An army changing under a sounding source glides there.
                if (_march.Gain <= 0f) _marchAnchor.position = LeaderWorld(bestPos);
            }
            _marchGroup = best;
            _marchOnScreen = best != Entity.Null;
        }

        /// <summary>Living soldiers on a formation's roster. Workers walking in
        /// formation are not an army.</summary>
        private static int SoldiersIn(EntityManager em, Entity group)
        {
            var members = em.GetBuffer<FormationMember>(group, true);
            int n = 0;
            for (int i = 0; i < members.Length; i++)
            {
                Entity unit = members[i].Unit;
                if (!em.Exists(unit) || em.HasComponent<WorkerTag>(unit)) continue;
                n++;
            }
            return n;
        }

        /// <summary>A formation's leader has no height of its own: put it on the ground.</summary>
        private static Vector3 LeaderWorld(float3 leader)
        {
            var p = new Vector3(leader.x, 0f, leader.z);
            var terrain = UnityEngine.Terrain.activeTerrain;
            if (terrain != null) p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
            return p;
        }

        /// <summary>Every frame: keep the marching source on the leader it follows.</summary>
        private void FollowMarch(EntityManager em)
        {
            if (_marchGroup == Entity.Null || _marchAnchor == null) return;
            if (!em.Exists(_marchGroup) || !em.HasComponent<FormationGroup>(_marchGroup))
            {
                _marchGroup = Entity.Null;
                _marchOnScreen = false;
                return;
            }
            var group = em.GetComponentData<FormationGroup>(_marchGroup);
            if (group.State != 0)
            {
                // Arrived: the march is over.
                _marchGroup = Entity.Null;
                _marchOnScreen = false;
                return;
            }
            Vector3 target = LeaderWorld(group.LeaderPos);
            _marchAnchor.position = Vector3.Lerp(_marchAnchor.position, target,
                1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
        }
    }
}
