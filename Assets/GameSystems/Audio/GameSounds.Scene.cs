// GameSounds.Scene.cs
// The sounds nobody asks for by name (docs/Design/Sound_Effects.md): the
// simulation's sound events (a building finished, a unit trained, a node run
// dry, a building fallen), and the scene under the camera: hammering at a
// building site, hooves and boots of units on the move, a village's animals
// over a base, birds over the wilds.
//
// Presentation only: it reads the world and drains a queue the simulation only
// writes.

using System.Collections.Generic;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Replay;
using TheWaningBorder.World.FogOfWar;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheWaningBorder.Audio
{
    public partial class GameSounds
    {
        static readonly ComponentType[] QT_Sites =
        {
            ComponentType.ReadOnly<UnderConstruction>(), ComponentType.ReadOnly<BuildingTag>(),
            ComponentType.ReadOnly<FactionTag>(), ComponentType.ReadOnly<LocalTransform>(),
        };
        static CachedEntityQuery QC_Sites;

        static readonly ComponentType[] QT_Units =
        {
            ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<UnitTagsData>(),
        };
        static CachedEntityQuery QC_Units;

        // Match time, seconds: stands still while the game is paused.
        private float _clock;
        private int _epoch = -1;
        private string _sceneName;
        private bool _inMatchScene;

        private float _nextScene;
        private float _nextVillage, _nextWild;

        // Where each unit near the look point stood at the last look, to tell
        // who is on the move.
        private Dictionary<Entity, float3> _stood = new Dictionary<Entity, float3>();
        private Dictionary<Entity, float3> _stoodNow = new Dictionary<Entity, float3>();

        private void Update()
        {
            // Is this scene a map? Asked once per scene.
            var scene = SceneManager.GetActiveScene();
            if (scene.name != _sceneName)
            {
                _sceneName = scene.name;
                _inMatchScene = TheWaningBorder.Core.Maps.MapRegistry.IsGameplayScene(_sceneName);
                _listener = null;
            }

            if (!_inMatchScene || !MatchLifecycle.MapPopulated)
            {
                while (SimSignals.TryDrainSound(out _)) { }
                return;
            }
            if (_epoch != MatchLifecycle.MatchEpoch)
            {
                _epoch = MatchLifecycle.MatchEpoch;
                _clock = 0f;
                _nextScene = 0f;
                _nextVillage = _nextWild = 0f;
                _stood.Clear();
            }
            _clock += Time.deltaTime;

            DrainSimSounds();
            if (ReplaySession.FastForwarding) return;

            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            var cam = Camera.main;
            if (world == null || !world.IsCreated || cam == null) return;

            Vector3 look = MusicManager.LookPoint(cam);
            Ambience(look);

            if (_clock < _nextScene) return;
            _nextScene = _clock + Mathf.Max(0.1f, _cfg.sceneIntervalSeconds);
            var em = world.EntityManager;
            Faction local = GameSettings.LocalPlayerFaction;
            BuildingWork(em, look, local);
            UnitsOnTheMove(em, look, local);
        }

        // ═══════════════════════════════════════════════════════════════
        // THE SIMULATION'S EVENTS
        // ═══════════════════════════════════════════════════════════════

        private void DrainSimSounds()
        {
            // The opening seconds finish many things at once (a start-age
            // promotion, a loaded game); a replay seek does the same.
            bool quiet = _clock < _cfg.eventGraceSeconds || ReplaySession.FastForwarding;
            Faction local = GameSettings.LocalPlayerFaction;
            while (SimSignals.TryDrainSound(out var sound))
            {
                if (quiet) continue;
                switch (sound.Kind)
                {
                    case SimSound.ConstructionComplete: PlayFlat(Sfx.ConstructionComplete); break;
                    case SimSound.UnitReady:            PlayFlat(Sfx.UnitReady); break;
                    case SimSound.ResearchComplete:     PlayFlat(Sfx.ResearchComplete); break;
                    case SimSound.ResourceDepleted:     PlayFlat(Sfx.ResourceDepleted); break;
                    case SimSound.TerritoryLost:        PlayFlat(Sfx.TerritoryLost); break;
                    case SimSound.TerritoryGained:      PlayFlat(Sfx.TerritoryGained); break;
                    case SimSound.Trade:                PlayFlat(Sfx.Trade); break;
                    case SimSound.BuildingDestroyed:
                        // The player's own is heard even when nothing of theirs is
                        // left there to see it.
                        PlayInWorld(Sfx.BuildingDestroyed, sound.Position,
                            seen: !Alliances.AreHostile(local, sound.Faction));
                        break;
                }
            }
        }

        // ═══════════════════════════════════════════════════════════════
        // AMBIENCE
        // ═══════════════════════════════════════════════════════════════

        /// <summary>A village's animals over a base, birds over the wilds, neither
        /// during a battle. Each sounds from somewhere near the look point.</summary>
        private void Ambience(Vector3 look)
        {
            if (MusicManager.InCombat) return;
            bool village = MusicManager.LooksAtBase;

            if (village && _clock >= _nextVillage)
            {
                _nextVillage = _clock + UnityEngine.Random.Range(_cfg.villageMinSeconds, _cfg.villageMaxSeconds);
                PlayInWorld(Sfx.Village, Near(look), seen: true);
            }
            if (!village && _clock >= _nextWild)
            {
                _nextWild = _clock + UnityEngine.Random.Range(_cfg.wildMinSeconds, _cfg.wildMaxSeconds);
                PlayInWorld(Sfx.Wild, Near(look), seen: true);
            }
        }

        private Vector3 Near(Vector3 look)
        {
            Vector2 off = UnityEngine.Random.insideUnitCircle * (_cfg.sceneRadius * 0.5f);
            return new Vector3(look.x + off.x, look.y, look.z + off.y);
        }

        // ═══════════════════════════════════════════════════════════════
        // BUILDING WORK
        // ═══════════════════════════════════════════════════════════════

        /// <summary>Hammering from one of the building sites near the look point.
        /// A site exists only once a Worker has broken ground on its plan.</summary>
        private void BuildingWork(EntityManager em, Vector3 look, Faction local)
        {
            if (!Ready(Sfx.BuildWork)) return;
            var q = QC_Sites.Get(em, QT_Sites);
            if (q.IsEmptyIgnoreFilter) return;
            using var places = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);

            float r2 = _cfg.sceneRadius * _cfg.sceneRadius;
            int seenSites = 0;
            float3 chosen = default;
            for (int i = 0; i < places.Length; i++)
            {
                float3 p = places[i].Position;
                float dx = p.x - look.x, dz = p.z - look.z;
                if (dx * dx + dz * dz > r2) continue;
                // Reservoir pick: every site near the camera is as likely.
                seenSites++;
                if (UnityEngine.Random.Range(0, seenSites) == 0) chosen = p;
            }
            if (seenSites > 0) PlayInWorld(Sfx.BuildWork, chosen, seen: false);
        }

        // ═══════════════════════════════════════════════════════════════
        // UNITS ON THE MOVE
        // ═══════════════════════════════════════════════════════════════

        /// <summary>Hooves where riders are moving, boots where enough men on foot
        /// are. A unit is moving when it stands somewhere else than at the last
        /// look.</summary>
        private void UnitsOnTheMove(EntityManager em, Vector3 look, Faction local)
        {
            var q = QC_Units.Get(em, QT_Units);
            using var units = q.ToEntityArray(Allocator.Temp);
            using var places = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var tags = q.ToComponentDataArray<UnitTagsData>(Allocator.Temp);
            using var factions = q.ToComponentDataArray<FactionTag>(Allocator.Temp);

            float r2 = _cfg.sceneRadius * _cfg.sceneRadius;
            float moved2 = _cfg.movedDistance * _cfg.movedDistance;
            bool seeAll = GameSettings.IsSpectating;
            int riders = 0, walkers = 0;
            float3 ridersAt = default, walkersAt = default;

            _stoodNow.Clear();
            for (int i = 0; i < units.Length; i++)
            {
                float3 p = places[i].Position;
                float dx = p.x - look.x, dz = p.z - look.z;
                if (dx * dx + dz * dz > r2) continue;
                _stoodNow[units[i]] = p;
                if (!_stood.TryGetValue(units[i], out var before)) continue;
                if (math.distancesq(before, p) < moved2) continue;
                if (!seeAll && Alliances.AreHostile(local, factions[i].Value)
                    && !FogOfWarSystem.IsVisibleToFaction(local, p)) continue;

                uint mask = tags[i].Mask;
                if ((mask & (uint)UnitTagBits.Cavalry) != 0) { riders++; ridersAt += p; }
                else if ((mask & ((uint)UnitTagBits.Siege | (uint)UnitTagBits.Ship)) == 0) { walkers++; walkersAt += p; }
            }
            (_stood, _stoodNow) = (_stoodNow, _stood);

            if (riders > 0)
                PlayInWorld(riders >= _cfg.cavalryBodyMinUnits ? Sfx.CavalryBody : Sfx.Hooves,
                    (Vector3)(ridersAt / riders), seen: true);
            if (walkers >= _cfg.footstepsMinUnits)
                PlayInWorld(Sfx.Footsteps, (Vector3)(walkersAt / walkers), seen: true);
        }
    }
}
