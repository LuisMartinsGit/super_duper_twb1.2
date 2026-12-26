// ScenarioSetup.cs
// Bootstrap for predefined combat scenarios

using UnityEngine;
using TheWaningBorder.Core;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Entities;
using TheWaningBorder.Rendering;
using TheWaningBorder.Input;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.UI.World;
using TheWaningBorder.UI.Data;
using TheWaningBorder.UI.Common;
using TheWaningBorder.Navigation;
using TheWaningBorder.World.Terrain;
using TheWaningBorder.World.MapMarkers;
using TheWaningBorder.UI.Menus;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Economy;
using EntityWorld = Unity.Entities.World;
using TheWaningBorder.CameraRig;

namespace TheWaningBorder.Bootstrap
{
    /// <summary>
    /// Standalone bootstrap for Scenario game mode.
    /// Spawns predefined battalion layouts for testing combat scenarios.
    /// Skips economy, AI, fog-of-war.
    /// </summary>
    public static class ScenarioSetup
    {
        static readonly ComponentType[] QT_GuardPoint =
        {
            ComponentType.ReadOnly<GuardPoint>(),
        };
        static CachedEntityQuery QC_GuardPoint;
        static readonly ComponentType[] QT_AttackMoveCommand =
        {
            ComponentType.ReadOnly<AttackMoveCommand>(),
        };
        static CachedEntityQuery QC_AttackMoveCommand;
        static readonly ComponentType[] QT_DesiredDestination =
        {
            ComponentType.ReadOnly<DesiredDestination>(),
        };
        static CachedEntityQuery QC_DesiredDestination;
        static readonly ComponentType[] QT_LocalTransform =
        {
            ComponentType.ReadOnly<LocalTransform>(),
        };
        static CachedEntityQuery QC_LocalTransform;
        static readonly ComponentType[] QT_WallInstanceTagFactionTagLocalTransform =
        {
            ComponentType.ReadOnly<WallInstanceTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<Unity.Transforms.LocalTransform>(),
        };
        static CachedEntityQuery QC_WallInstanceTagFactionTagLocalTransform;

        static readonly ComponentType[] QT_WallSegments =
        {
            ComponentType.ReadOnly<WallSegmentTag>(),
            ComponentType.ReadWrite<WallConnection>(),
            ComponentType.ReadWrite<WallInstanceRef>(),
        };
        static CachedEntityQuery QC_WallSegments;

        #region Cached queries

        // CreateEntityQuery registers a NEW query with the world on every
        // call and this one was never disposed. See Core/CachedEntityQuery.cs.

        static readonly ComponentType[] QT_UnitTagFactionTag =
        {
            ComponentType.ReadOnly<UnitTag>(),
            ComponentType.ReadOnly<FactionTag>(),
        };
        static CachedEntityQuery QC_UnitTagFactionTag;

        #endregion
        private const float ArmySpacing = 12f;   // space between battalions in a row
        private const float RowSpacing = 10f;     // space between rows
        private const float ArmySeparation = 60f; // distance between the two armies

        /// <summary>
        /// Camera focus target for the active scenario. Defaults to world
        /// origin; scenarios that build their layout away from origin (e.g.
        /// anchored to a player start) override it so the post-spawn FocusOn
        /// frames their content instead of empty terrain.
        /// </summary>
        private static float3 _scenarioFocus = float3.zero;

        /// <summary>
        /// Set scenario-specific GameSettings BEFORE the main world init runs
        /// (so fog-of-war state, player count, observer flag are correct when
        /// GameBootstrap.InitializeWorld and InitializeAI run).
        /// </summary>
        public static void PreInit()
        {
            bool fourPlayer =
                GameSettings.ActiveScenario == ScenarioType.FourWayCultures ||
                GameSettings.ActiveScenario == ScenarioType.BuildingShowcase;

            // The sandbox lets you place units for ANY of the eight factions,
            // so all eight need economy banks up front — EconomyBootstrap only
            // creates TotalPlayers of them, and a unit whose faction has no
            // bank trips every system that reads one. Not an observer: the
            // whole point is to select and order the units you drop.
            bool sandbox = GameSettings.ActiveScenario == ScenarioType.Sandbox;

            GameSettings.TotalPlayers = sandbox ? 8 : (fourPlayer ? 4 : 2);
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.FogOfWarEnabled = false;
            GameSettings.IsObserver = fourPlayer;

            // The Shardroot trial needs a field, not the 100 m stage the
            // template ships: two armies 160 m apart plus the Hall/Temple
            // behind the king. Grown HERE, before the nav grid bakes on the
            // first sim update -- growing it at spawn time (as the building
            // showcase does) would leave units on an unbaked outer ring.
            if (GameSettings.ActiveScenario == ScenarioType.ShardrootTrial)
                EnsureShowcaseTerrain(ShardrootTrialFieldSize);
            // The gallop lanes are 160 m long; same reason as above.
            if (GameSettings.ActiveScenario == ScenarioType.GallopTest)
                EnsureShowcaseTerrain(GallopTestFieldSize);
            if (GameSettings.ActiveScenario == ScenarioType.BoundTrial)
                EnsureShowcaseTerrain(BoundTrialDriver.FieldSize);
            if (GameSettings.ActiveScenario == ScenarioType.WallClimbTest)
                EnsureShowcaseTerrain(WallClimbTestSetup.FieldSize);
            if (GameSettings.ActiveScenario == ScenarioType.GreatUnitStand)
                EnsureShowcaseTerrain(GreatUnitStand.FieldSize);
        }

        /// <summary>Side of the gallop test's square field, metres.</summary>
        private const float GallopTestFieldSize = 240f;

        /// <summary>Side of the Shardroot trial's square field, metres.</summary>
        private const float ShardrootTrialFieldSize = 360f;

        /// <summary>
        /// Place the scenario's predefined entities. Called by GameBootstrap
        /// AFTER the world / managers / terrain have been set up the same way
        /// they are for skirmish — only the unit/building placement differs.
        /// </summary>
        public static void SpawnScenarioEntities()
        {
            // Default camera target; a spawner may override (see _scenarioFocus).
            _scenarioFocus = float3.zero;

            var world = EntityWorld.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                Debug.LogError("[ScenarioSetup] No ECS world — bootstrap order is wrong");
                return;
            }
            var em = world.EntityManager;

            // Scenarios skip GameBootstrap.InitializeFactions, which is where a
            // skirmish gets its faction banks — so until 2026-09-18 a scenario
            // world had NO bank entity and every FactionEconomy.Spend refused:
            // the Wall Drawing scenario could not raise a single hub while the
            // HUD read 99999. Idempotent (FactionBankExists), honours
            // MaxStartingResources, and PreInit has already set TotalPlayers.
            EconomyBootstrap.EnsureFactionBanks(GameSettings.TotalPlayers);

            switch (GameSettings.ActiveScenario)
            {
                case ScenarioType.LargeMelee:
                    SpawnLargeMelee(em);
                    break;
                case ScenarioType.LargeRanged:
                    SpawnLargeRanged(em);
                    break;
                case ScenarioType.LargeMixed:
                    SpawnLargeMixed(em);
                    break;
                case ScenarioType.HealerTest:
                    SpawnHealerTest(em);
                    break;
                case ScenarioType.FourWayCultures:
                    SpawnFourWayCultures(em);
                    break;
                case ScenarioType.FullArmy:
                    SpawnFullArmy(em);
                    break;
                case ScenarioType.WallSiege:
                    SpawnWallSiege(em);
                    break;
                case ScenarioType.GarrisonRangeLadder:
                    SpawnGarrisonRangeLadder(em);
                    break;
                case ScenarioType.WallDrawing:
                    SpawnWallDrawing(em);
                    break;
                case ScenarioType.SectShowcase:
                    SpawnSectShowcase(em);
                    break;
                case ScenarioType.BuildingShowcase:
                    SpawnBuildingShowcase(em);
                    break;
                case ScenarioType.BorderCombatTest:
                    SpawnBorderCombatTest(em);
                    break;
                case ScenarioType.PatrolDefense:
                    SpawnPatrolDefense(em);
                    break;
                case ScenarioType.AlanthorVsBorder:
                    SpawnAlanthorVsBorder(em);
                    break;
                case ScenarioType.WallClimbTest:
                    SpawnAlanthorHome(em, new float3(-60f, 0f, 0f));
                    WallClimbTestSetup.SpawnScenarioEntities(em);
                    break;
                case ScenarioType.LongbowmanShowcase:
                    SpawnLongbowmanShowcase(em);
                    break;
                case ScenarioType.LongbowmanBattle:
                    SpawnLongbowmanBattle(em);
                    break;
                case ScenarioType.BuildingDamageTest:
                    SpawnBuildingDamageTest(em);
                    break;
                case ScenarioType.BuildingDamageShowcase:
                    SpawnBuildingDamageShowcase(em);
                    break;
                case ScenarioType.GuildDefenseTest:
                    SpawnGuildDefenseTest(em);
                    break;
                case ScenarioType.SpellShowcase:
                    SpawnSpellShowcase(em);
                    break;
                case ScenarioType.HutEvolution:
                    SpawnHutEvolution(em);
                    break;
                case ScenarioType.FormationOctagon:
                    SpawnFormationOctagon(em);
                    break;
                case ScenarioType.Sandbox:
                    SpawnSandbox();
                    break;
                case ScenarioType.ArrowTrails:
                    SpawnArrowTrails(em);
                    break;
                case ScenarioType.ShardrootTrial:
                    SpawnShardrootTrial(em);
                    break;
                case ScenarioType.GallopTest:
                    SpawnGallopTest(em);
                    break;
                case ScenarioType.BoundTrial:
                    _scenarioFocus = BoundTrialDriver.Spawn(em);
                    break;
                case ScenarioType.GreatUnitStand:
                    _scenarioFocus = GreatUnitStand.Spawn(em);
                    break;
            }

            // Re-center the entire scenario onto player 1's designed start.
            // Scenarios author their layout around world origin; on hand-authored
            // maps that origin can be unplayable (e.g. underwater), so shift
            // everything the scenario produced — entity transforms, their pre-set
            // move/guard targets, and the runtime spawners — onto the player-1
            // start, then point the camera there.
            float3 origin = GetPlayer1StartPosition();
            if (math.lengthsq(new float2(origin.x, origin.z)) > 0.01f)
            {
                RecenterScenario(em, origin.x, origin.z);
                _scenarioFocus = origin;
            }

            CameraController.FocusOn(
                new Vector3(_scenarioFocus.x, _scenarioFocus.y, _scenarioFocus.z),
                instant: true);
            LoadingScreen.NotifyReady();
        }

        // ═══════════════════════════════════════════════════════════════
        // SCENARIO SPAWNERS
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// 6v6 Swordsman battalions in two rows of 3.
        /// </summary>
        private static void SpawnLargeMelee(EntityManager em)
        {
            string unitId = "Spearman";
            SpawnArmyGrid(em, unitId, unitId, Faction.Blue, 3, 2, new float3(0, 0, -ArmySeparation * 0.5f));
            SpawnArmyGrid(em, unitId, unitId, Faction.Red, 3, 2, new float3(0, 0, ArmySeparation * 0.5f));

            // Longbowman support line behind each melee block.
            SpawnArmyRow(em, "Alanthor_Longbowman", Faction.Blue, 3, new float3(0, 0, -ArmySeparation * 0.5f - RowSpacing * 2f));
            SpawnArmyRow(em, "Alanthor_Longbowman", Faction.Red, 3, new float3(0, 0, ArmySeparation * 0.5f + RowSpacing * 2f));
        }

        /// <summary>
        /// 6v6 Archer battalions in two rows of 3.
        /// </summary>
        private static void SpawnLargeRanged(EntityManager em)
        {
            string unitId = "Alanthor_Archer";
            SpawnArmyGrid(em, unitId, unitId, Faction.Blue, 3, 2, new float3(0, 0, -ArmySeparation * 0.5f));
            SpawnArmyGrid(em, unitId, unitId, Faction.Red, 3, 2, new float3(0, 0, ArmySeparation * 0.5f));

            // Longbowman line behind each archer block (longer range than Archer).
            SpawnArmyRow(em, "Alanthor_Longbowman", Faction.Blue, 3, new float3(0, 0, -ArmySeparation * 0.5f - RowSpacing * 2f));
            SpawnArmyRow(em, "Alanthor_Longbowman", Faction.Red, 3, new float3(0, 0, ArmySeparation * 0.5f + RowSpacing * 2f));
        }

        /// <summary>
        /// 6v6 mixed: front row Swordsman, back row Archer.
        /// </summary>
        private static void SpawnLargeMixed(EntityManager em)
        {
            // Blue army: front row melee, back row ranged
            SpawnArmyRow(em, "Spearman", Faction.Blue, 3, new float3(0, 0, -ArmySeparation * 0.5f));
            SpawnArmyRow(em, "Alanthor_Archer", Faction.Blue, 3, new float3(0, 0, -ArmySeparation * 0.5f - RowSpacing));
            SpawnArmyRow(em, "Alanthor_Longbowman", Faction.Blue, 3, new float3(0, 0, -ArmySeparation * 0.5f - RowSpacing * 2f));

            // Red army: front row melee, mid row archers, back row longbowmen
            SpawnArmyRow(em, "Spearman", Faction.Red, 3, new float3(0, 0, ArmySeparation * 0.5f));
            SpawnArmyRow(em, "Alanthor_Archer", Faction.Red, 3, new float3(0, 0, ArmySeparation * 0.5f + RowSpacing));
            SpawnArmyRow(em, "Alanthor_Longbowman", Faction.Red, 3, new float3(0, 0, ArmySeparation * 0.5f + RowSpacing * 2f));
        }

        /// <summary>
        /// 1 Swordsman battalion with all members at 50% HP + 1 Litharch healer.
        /// </summary>
        private static void SpawnHealerTest(EntityManager em)
        {
            // Spawn a cluster of Swordsmen at center, each at 50% HP, for the
            // Litharch to heal.
            for (int i = 0; i < 9; i++)
            {
                float3 pos = new float3((i % 3) * 1.5f - 1.5f, 0, (i / 3) * 1.5f - 1.5f);
                pos = TerrainUtility.SnapToTerrain(pos);
                Entity unit = UnitFactory.Create(em, "Spearman", pos, Faction.Blue);
                if (em.HasComponent<Health>(unit))
                {
                    var hp = em.GetComponentData<Health>(unit);
                    hp.Value = hp.Max / 2;
                    em.SetComponentData(unit, hp);
                }
            }

            // Spawn a Litharch healer nearby
            float3 healerPos = new float3(-8f, 0, 0);
            healerPos = TerrainUtility.SnapToTerrain(healerPos);
            UnitFactory.Create(em, "Litharch", healerPos, Faction.Blue);

        }

        /// <summary>
        /// Guild defense test: a fully-upgraded Alanthor "Guild" (Gatherer's Hut
        /// at L3 with the whole Survey + reinforcement research line) at the
        /// centre, pre-damaged, swarmed by a Red group ordered to attack-move
        /// onto it. Once the swarm chews the Guild below 50% HP it fires its
        /// Shard-Pylons Stop burst (the fully-upgraded tier) on everyone
        /// inside its gather radius, then goes on a 90 s cooldown while
        /// auto-repair (Iron reinforcements) ticks between hits. Lets the
        /// Slow/Stop cast trigger + VFX be reviewed live.
        /// </summary>
        /// <summary>
        /// Hut Evolution showcase (win conditions are already off for every
        /// scenario — VictoryConditionSystem skips GameMode.Scenario):
        /// a Gatherer's Hut self-constructs with NO workers over 10 s
        /// (numbered Lv0 rise), then every 5 s the driver plays the next
        /// step of the full Guild evolution — level dissolves AND each tech
        /// visual (Iron Reinforcements, survey tiers, Veilstone Walls,
        /// Shard Pylons) — while the camera orbits the building at
        /// half the RTS distance. See HutEvolutionDriver for the step list.
        /// The faction culture is deliberately left None so the finished hut
        /// stays on Lv0 until the driver plays each transition (and so no
        /// culture-reactive systems fire); the driver switches the visual
        /// variants directly.
        /// </summary>
        private static void SpawnHutEvolution(EntityManager em)
        {
            var faction = Faction.Blue;

            float3 hutPos = new float3(0f, 0f, 0f);
            hutPos = TerrainUtility.SnapToTerrain(hutPos);
            Entity hut = TheWaningBorder.Entities.GatherersHut.Create(em, hutPos, faction);
            if (hut == Entity.Null) return;

            // Worker-less construction: the auto-construct tag makes
            // BuildingConstructionSystem/AutoConstructionSystem advance the
            // site at 1.0 progress/s with zero workers.
            var uc = new UnderConstruction { Progress = 0f, Total = 10f };
            if (em.HasComponent<UnderConstruction>(hut)) em.SetComponentData(hut, uc);
            else em.AddComponentData(hut, uc);
            if (!em.HasComponent<AutoConstructTag>(hut))
                em.AddComponent<AutoConstructTag>(hut);
            if (em.HasComponent<Health>(hut))
            {
                var hp = em.GetComponentData<Health>(hut);
                em.SetComponentData(hut, new Health { Value = 1, Max = hp.Max });
            }

            var driverGo = new GameObject("HutEvolutionDriver");
            var driver = driverGo.AddComponent<TheWaningBorder.Rendering.HutEvolutionDriver>();
            driver.Configure(hut, Cultures.Alanthor, upgradeInterval: 5f);

            _scenarioFocus = hutPos;
        }

        private static void SpawnGuildDefenseTest(EntityManager em)
        {
            var faction = Faction.Blue;

            // Mark Blue as having researched the whole Guild line so the hut's
            // income + reinforcement systems are fully active (read live from
            // FactionResearchState). Deliberately NOT setting the faction
            // culture — that would trip the Alanthor hut age-up / self-destruct
            // path; the Guild powers only need the research flags + level.
            var research = TheWaningBorder.Economy.FactionResearchState.Instance;
            if (research != null)
            {
                // Walls (Slow ward) but NOT Pylons — so this scenario fires the
                // SLOW cast (AuraCircling power-up + AuraSimple aura + per-enemy
                // AuraSlowdown). Add "VeilsteelPylons" back to test the Stop ward.
                string[] guildTechs =
                {
                    "IronReinforcements",
                };
                foreach (var tech in guildTechs)
                    research.CompleteResearch(faction, tech);
            }

            // The Guild itself, fully built at the origin.
            float3 hutPos = new float3(0f, 0f, 0f);
            hutPos = TerrainUtility.SnapToTerrain(hutPos);
            Entity guild = TheWaningBorder.Entities.GatherersHut.Create(em, hutPos, faction);

            if (guild != Entity.Null)
            {
                // Fully upgrade to Guild L3 via the same path the in-game
                // upgrade uses (capture base stats, then apply each level).
                UpgradeBuildingCommandHelper.EnsureUpgradeStateBase(em, guild);
                for (byte lvl = 1; lvl <= 3; lvl++)
                    TheWaningBorder.Buildings.BuildingUpgradeSystem.ApplyLevel(em, guild, lvl);
                // Levels are faction-wide per type (2026-10-19).
                TheWaningBorder.Buildings.FactionBuildingLevels.Raise(em, faction, "GatherersHut", 3);

                // Start it damaged so the swarm pushes it under 50% quickly and
                // the Stop burst fires early in the fight.
                if (em.HasComponent<Health>(guild))
                {
                    var hp = em.GetComponentData<Health>(guild);
                    hp.Value = (int)(hp.Max * 0.6f);
                    em.SetComponentData(guild, hp);
                }
            }

            // Seven SINGLE Red units (4 Swordsman + 3 Longbowman) — spawned via
            // UnitFactory.Create, not SpawnArmyRow/SpawnBattalion, so each is one
            // individual unit rather than a full battalion. Fanned across an arc
            // just outside the gather radius (19.5) and each ordered to
            // attack-move onto the Guild. Kept small so it wears the Guild below
            // 50% HP gradually — a bigger force deletes it inside a single 0.5 s
            // tick before the defensive cast can fire.
            const float ring = 24f;
            string[] attackers = { "Spearman", "Spearman", "Spearman", "Spearman", "Alanthor_Longbowman", "Alanthor_Longbowman", "Alanthor_Longbowman" };
            for (int i = 0; i < attackers.Length; i++)
            {
                float t = attackers.Length > 1 ? (float)i / (attackers.Length - 1) : 0.5f;
                float ang = math.lerp(-math.PI * 0.5f, math.PI * 0.5f, t); // 180° arc
                float3 pos = new float3(math.sin(ang) * ring, 0f, math.cos(ang) * ring);
                pos = TerrainUtility.SnapToTerrain(pos);
                Entity attacker = UnitFactory.Create(em, attackers[i], pos, Faction.Red);
                if (attacker != Entity.Null)
                    AttackMoveCommandHelper.Execute(em, attacker, hutPos);
            }

            _scenarioFocus = hutPos;
        }

        /// <summary>
        /// Spell VFX showcase: a flat, textureless plane laid over the map's
        /// hidden terrain, on which every spell prefab (Resources/Spells) is
        /// placed in a labelled grid and repeat-cast. Spawns no ECS units — the
        /// whole thing is driven by a single SpellShowcaseDriver MonoBehaviour so
        /// its per-frame recast + world labels run without a gameplay sim.
        /// </summary>
        private static void SpawnSpellShowcase(EntityManager em)
        {
            // Build everything around player 1's start so it lines up with the
            // post-spawn camera focus / RecenterScenario below.
            float3 p1 = GetPlayer1StartPosition();

            var go = new UnityEngine.GameObject("SpellShowcase");
            var driver = go.AddComponent<TheWaningBorder.Abilities.Vfx.SpellShowcaseDriver>();
            // Leaves spellPrefabs empty → the driver auto-loads every Spell
            // prefab under Resources/Spells.
            driver.center = new UnityEngine.Vector3(p1.x, p1.y, p1.z);
            driver.hideSceneTerrain = true;   // flat textureless plane is the only ground
            driver.buildGround = true;
            driver.buildCamera = false;       // reuse the RTS GameCamera
            driver.buildLight = false;        // the map scene already has lighting

            _scenarioFocus = p1;
        }

        /// <summary>
        /// Four-way battle: Basic (Blue/south), Alanthor (Red/east), Runai (Green/north), Feraldis (Yellow/west).
        /// All armies attack-move toward center at game start.
        /// </summary>
        private static void SpawnFourWayCultures(EntityManager em)
        {
            float offset = ArmySeparation * 0.7f;
            float3 center = float3.zero;

            // Blue (south) — basic: Swordsman front, Archer back
            var blueCenter = new float3(0, 0, -offset);
            SpawnArmyRow(em, "Spearman", Faction.Blue, 4, blueCenter);
            SpawnArmyRow(em, "Alanthor_Archer", Faction.Blue, 4, blueCenter + new float3(0, 0, -RowSpacing));
            SpawnArmyRow(em, "Alanthor_Longbowman", Faction.Blue, 4, blueCenter + new float3(0, 0, -RowSpacing * 2f));
            AttackMoveAllBattalions(em, Faction.Blue, center);

            // Red (east) — Alanthor: Swordsman front, Crossbowman behind, Cataphract flankers
            // Fewer battalions (expensive pop 2 units) but higher quality
            var redCenter = new float3(offset, 0, 0);
            SpawnArmyRow(em, "Alanthor_Swordsman", Faction.Red, 2, redCenter);
            SpawnArmyRow(em, "Alanthor_Crossbowman", Faction.Red, 2, redCenter + new float3(RowSpacing, 0, 0));
            SpawnArmyRow(em, "Alanthor_Cataphract", Faction.Red, 2, redCenter + new float3(RowSpacing * 0.5f, 0, ArmySpacing));
            SpawnArmyRow(em, "Alanthor_Longbowman", Faction.Red, 2, redCenter + new float3(RowSpacing * 2f, 0, 0));
            AttackMoveAllBattalions(em, Faction.Red, center);

            // Green (north) — Runai: Spearman front, Skirmisher mid, Raider (mounted archer) flanks
            var greenCenter = new float3(0, 0, offset);
            SpawnArmyRow(em, "Runai_Spearman", Faction.Green, 3, greenCenter);
            SpawnArmyRow(em, "Runai_Skirmisher", Faction.Green, 3, greenCenter + new float3(0, 0, RowSpacing));
            SpawnArmyRow(em, "Runai_Raider", Faction.Green, 2, greenCenter + new float3(0, 0, RowSpacing * 2));
            SpawnArmyRow(em, "Alanthor_Longbowman", Faction.Green, 3, greenCenter + new float3(0, 0, RowSpacing * 3f));
            AttackMoveAllBattalions(em, Faction.Green, center);

            // Yellow (west) — Feraldis: Berserker horde front, Hunter (axe thrower) mid, WarboarRider rear
            var yellowCenter = new float3(-offset, 0, 0);
            SpawnArmyRow(em, "Berserker", Faction.Yellow, 4, yellowCenter);
            SpawnArmyRow(em, "Feraldis_Hunter", Faction.Yellow, 3, yellowCenter + new float3(-RowSpacing, 0, 0));
            SpawnArmyRow(em, "Feraldis_WarboarRider", Faction.Yellow, 2, yellowCenter + new float3(-RowSpacing * 2, 0, 0));
            SpawnArmyRow(em, "Alanthor_Longbowman", Faction.Yellow, 3, yellowCenter + new float3(-RowSpacing * 3f, 0, 0));
            AttackMoveAllBattalions(em, Faction.Yellow, center);

        }

        /// <summary>
        /// Issue attack-move toward a destination for all units of the given faction.
        /// </summary>
        internal static void AttackMoveAllBattalions(EntityManager em, Faction faction, float3 destination)
        {
            var query = QC_UnitTagFactionTag.Get(em, QT_UnitTagFactionTag);

            using var entities = query.ToEntityArray(Allocator.Temp);
            using var factions = query.ToComponentDataArray<FactionTag>(Allocator.Temp);

            for (int i = 0; i < entities.Length; i++)
            {
                if (factions[i].Value != faction) continue;
                AttackMoveCommandHelper.Execute(em, entities[i], destination);
            }
        }

        /// <summary>
        /// Full army: 3 Archer battalions, 3 Swordsman battalions, 6 Litharchs, 2 Ballistas per side.
        /// Layout: Front row = 3 Swordsman battalions, Back row = 3 Archer battalions,
        /// Litharchs spread behind archers, Ballistas on flanks behind everything.
        /// </summary>
        private static void SpawnFullArmy(EntityManager em)
        {
            foreach (var faction in new[] { Faction.Blue, Faction.Red })
            {
                float sign = (faction == Faction.Blue) ? -1f : 1f;
                float3 armyCenter = new float3(0, 0, sign * ArmySeparation * 0.5f);

                // Row 1 (front): 3 Swordsman battalions
                SpawnArmyRow(em, "Spearman", faction, 3, armyCenter);

                // Row 2 (behind front): 3 Archer battalions
                SpawnArmyRow(em, "Alanthor_Archer", faction, 3, armyCenter + new float3(0, 0, sign * RowSpacing));

                // Row 2.5 (just behind the archers): 3 Longbowman battalions
                SpawnArmyRow(em, "Alanthor_Longbowman", faction, 3, armyCenter + new float3(0, 0, sign * RowSpacing * 1.5f));

                // Row 3 (behind archers): 6 Litharchs spread across the line
                for (int i = 0; i < 6; i++)
                {
                    float x = (i - 2.5f) * 4f;
                    float3 pos = armyCenter + new float3(x, 0, sign * RowSpacing * 2f);
                    pos = TerrainUtility.SnapToTerrain(pos);
                    UnitFactory.Create(em, "Litharch", pos, faction);
                }

                // Row 4 (flanks, furthest back): 2 Ballistas on left and right
                for (int i = 0; i < 2; i++)
                {
                    float x = (i == 0) ? -ArmySpacing : ArmySpacing;
                    float3 pos = armyCenter + new float3(x, 0, sign * RowSpacing * 2.5f);
                    pos = TerrainUtility.SnapToTerrain(pos);
                    UnitFactory.Create(em, "Alanthor_Catapult", pos, faction);
                }
            }

        }

        /// <summary>
        /// Wall Siege scenario: Blue has walls with gates and towers defending a position.
        /// Blue has swordsmen behind walls and ballistas on towers.
        /// Red has siege rams and swordsmen attacking the walls.
        /// Tests: wall passability, gate auto-open for friendlies, siege destruction of walls.
        /// </summary>
        /// <summary>
        /// Wall drawing test (docs/Design/Age_1_Alanthor.md § Drawing walls):
        /// Blue is an Alanthor Age 1 faction — a Hall stamped with the culture
        /// so the worker palette offers the Wall Hub — with three Workers
        /// beside it on flat open ground. The bank is maxed by
        /// ScenarioCatalog.Prepare. Nothing else: the point is the tool.
        /// </summary>
        private static void SpawnWallDrawing(EntityManager em)
        {
            EnsureShowcaseTerrain(240f);
            SpawnAlanthorHome(em, float3.zero);

            // Foot units to put INTO a reinforced wall once the two Hall
            // techs are bought (docs/Design/Age_1_Alanthor.md § Garrison
            // slots) — four spears and four archers, off to one side.
            for (int i = 0; i < 4; i++)
            {
                var p = new float3(-20f + i * 2.5f, 0f, -20f);
                p = TerrainUtility.SnapToTerrain(p);
                UnitFactory.Create(em, "Spearman", p, Faction.Blue);

                var q = new float3(-20f + i * 2.5f, 0f, -24f);
                q = TerrainUtility.SnapToTerrain(q);
                UnitFactory.Create(em, "Archer", q, Faction.Blue);
            }

            // One of each emplacement, already standing, so the platform +
            // engine pair can be watched without waiting on a build.
            var ballista = new float3(20f, 0f, -16f);
            ballista = TerrainUtility.SnapToTerrain(ballista);
            BuildingFactory.Create(em, "Alanthor_BallistaEmplacement", ballista, Faction.Blue);

            var trebuchet = new float3(30f, 0f, -16f);
            trebuchet = TerrainUtility.SnapToTerrain(trebuchet);
            BuildingFactory.Create(em, "Alanthor_TrebuchetEmplacement", trebuchet, Faction.Blue);
        }

        /// <summary>A Hall stamped with the culture, so that the wall is Blue's to build, and three Workers beside it.</summary>
        private static void SpawnAlanthorHome(EntityManager em, float3 at)
        {
            FactionColors.SetFactionCulture(Faction.Blue, Cultures.Alanthor);
            var hall = BuildingFactory.Create(em, "Fortress", TerrainUtility.SnapToTerrain(at), Faction.Blue);
            if (hall != Entity.Null)
                StampCulture(em, hall, Cultures.Alanthor);

            for (int i = 0; i < 3; i++)
            {
                var p = at + new float3(-6f + i * 6f, 0f, -14f);
                p = TerrainUtility.SnapToTerrain(p);
                UnitFactory.Create(em, "Worker", p, Faction.Blue);
            }
        }

        private static void SpawnWallSiege(EntityManager em)
        {
            // ── Blue (defender) — south side ──
            // Wall line running east-west at z = -10, with hubs at the ends and middle
            float wallZ = -10f;
            float wallExtent = 24f; // total wall width
            int hubCount = 5; // 5 hubs across = 4 segments
            float hubSpacing = wallExtent / (hubCount - 1);

            var hubs = new Entity[hubCount];
            for (int i = 0; i < hubCount; i++)
            {
                float x = -wallExtent * 0.5f + i * hubSpacing;
                float3 pos = new float3(x, 0, wallZ);
                pos = TerrainUtility.SnapToTerrain(pos);
                hubs[i] = AlanthorWall.CreateHub(em, pos, Faction.Blue);
            }

            // Connect hubs with segments (which auto-spawn wall instances)
            for (int i = 0; i < hubCount - 1; i++)
            {
                AlanthorWall.CreateSegment(em, hubs[i], hubs[i + 1], Faction.Blue);
            }

            // Upgrade center instances to gates (find instances near the center gap)
            // We'll upgrade 2 instances closest to x=0 to gates, and 2 near flanks to towers
            //
            // task-109 Phase 7: this remains the legacy per-instance single-cell gate
            // for backwards-compat verification (the IMGUI EntityActionPanel still
            // drives the per-instance path). The 5-wide gate region — the new
            // BFME2-style path Phase 5 added — is seeded on the Red wall below,
            // where the 16 m hub spacing leaves room for 5 contiguous instances.
            UpgradeWallInstancesNear(em, Faction.Blue, new float3(0, 0, wallZ), 3f,
                upgradeType: 2); // Gate at center (legacy 1-instance gate)

            UpgradeWallInstancesNear(em, Faction.Blue, new float3(-wallExtent * 0.35f, 0, wallZ), 2f,
                upgradeType: 1); // Tower on left
            UpgradeWallInstancesNear(em, Faction.Blue, new float3(wallExtent * 0.35f, 0, wallZ), 2f,
                upgradeType: 1); // Tower on right

            // Blue defenders behind the wall
            SpawnArmyRow(em, "Spearman", Faction.Blue, 2, new float3(0, 0, wallZ - 12f));
            SpawnArmyRow(em, "Alanthor_Archer", Faction.Blue, 2, new float3(0, 0, wallZ - 18f));
            SpawnArmyRow(em, "Alanthor_Longbowman", Faction.Blue, 2, new float3(0, 0, wallZ - 24f));

            // 2 Ballistas behind the wall on the flanks
            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0) ? -10f : 10f;
                float3 pos = new float3(x, 0, wallZ - 14f);
                pos = TerrainUtility.SnapToTerrain(pos);
                UnitFactory.Create(em, "Alanthor_Catapult", pos, Faction.Blue);
            }

            // ── Red (attacker) — north side, with enemy walls to show destruction ──

            // Red has a small wall section (for Blue to tear down)
            float redWallZ = 30f;
            var redHub1Pos = new float3(-8f, 0, redWallZ);
            var redHub2Pos = new float3(8f, 0, redWallZ);
            redHub1Pos = TerrainUtility.SnapToTerrain(redHub1Pos);
            redHub2Pos = TerrainUtility.SnapToTerrain(redHub2Pos);
            var redHub1 = AlanthorWall.CreateHub(em, redHub1Pos, Faction.Red);
            var redHub2 = AlanthorWall.CreateHub(em, redHub2Pos, Faction.Red);
            AlanthorWall.CreateSegment(em, redHub1, redHub2, Faction.Red);

            // task-109 Phase 7: seed a 5-wide gate region on the Red wall
            // for testing battalion throughput end-to-end. The Red hubs are
            // 16 m apart (x=-8 to x=+8) so the segment spawns 8 wall
            // instances; PickGateRegionInstances selects the centre 5 and
            // tags them as a region. This exercises:
            //   - Phase 5's WallGateRegionTag + WallGateGroup archetype.
            //   - WallGatePassabilitySystem's RegionDetectRadius = 6.0 branch
            //     (so all 5 cells open in unison when a friendly battalion
            //     approaches from either end).
            //   - PassabilityGrid's per-cell Block/Unblock on Phase 5's
            //     WallGateState toggles.
            // Bypasses the 8 s ConvertSegmentToGate timer + the faction-
            // bank spend (scenarios run without a seeded economy) by
            // instant-tagging — same archetype changes WallUpgradeSystem
            // Loop 2 applies on completion.
            SeedFiveWideGateOnSegment(em, redHub1, redHub2, Faction.Red);

            // Red attackers — siege rams + swordsmen approaching Blue's wall
            SpawnArmyRow(em, "Spearman", Faction.Red, 3, new float3(0, 0, 15f));
            SpawnArmyRow(em, "Alanthor_Longbowman", Faction.Red, 3, new float3(0, 0, 28f));

            // Siege Rams aimed at the wall
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 8f;
                float3 pos = new float3(x, 0, 20f);
                pos = TerrainUtility.SnapToTerrain(pos);
                UnitFactory.Create(em, "Feraldis_SiegeRam", pos, Faction.Red);
            }

            // Catapults behind the attackers
            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0) ? -12f : 12f;
                float3 pos = new float3(x, 0, 25f);
                pos = TerrainUtility.SnapToTerrain(pos);
                UnitFactory.Create(em, "Runai_Catapult", pos, Faction.Red);
            }

        }

        /// <summary>
        /// Find wall instances near a position and instantly complete an upgrade on them.
        /// upgradeType: 1 = Tower, 2 = Gate.
        /// </summary>
        private static void UpgradeWallInstancesNear(EntityManager em, Faction faction,
            float3 searchPos, float radius, byte upgradeType)
        {
            var query = QC_WallInstanceTagFactionTagLocalTransform.Get(em, QT_WallInstanceTagFactionTagLocalTransform);

            using var entities = query.ToEntityArray(Allocator.Temp);
            using var factions = query.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var transforms = query.ToComponentDataArray<Unity.Transforms.LocalTransform>(Allocator.Temp);

            float radiusSq = radius * radius;
            // upgraded tracking removed

            for (int i = 0; i < entities.Length; i++)
            {
                if (factions[i].Value != faction) continue;
                if (em.HasComponent<WallTowerTag>(entities[i]) || em.HasComponent<WallGateTag>(entities[i]))
                    continue;

                float distSq = math.distancesq(
                    new float2(transforms[i].Position.x, transforms[i].Position.z),
                    new float2(searchPos.x, searchPos.z));

                if (distSq > radiusSq) continue;

                // Instantly apply upgrade (skip timer)
                if (upgradeType == 1)
                {
                    em.AddComponentData(entities[i], new WallTowerTag());
                    em.AddComponentData(entities[i], new BuildingRangedAttack
                    {
                        Range = 16f,
                        Damage = 12,
                        Cooldown = 2.5f,
                        Timer = 0f,
                        MaxTargets = 1
                    });
                    em.AddComponentData(entities[i], new DamageTypeData { Value = DamageType.Ranged });
                    var hp = em.GetComponentData<Health>(entities[i]);
                    em.SetComponentData(entities[i], new Health { Value = 500, Max = 500 });
                    em.SetComponentData(entities[i], new PresentationId
                        { Id = AlanthorWall.TowerPresentationID });
                }
                else if (upgradeType == 2)
                {
                    em.AddComponentData(entities[i], new WallGateTag());
                    em.AddComponentData(entities[i], new WallGateState { IsOpen = 0, RecheckTimer = 0f });
                    em.SetComponentData(entities[i], new PresentationId
                        { Id = AlanthorWall.GatePresentationID });
                }


                break; // Upgrade one instance per call
            }

        }

        /// <summary>
        /// task-109 Phase 7: instantly seed a 5-wide gate region on the
        /// segment between <paramref name="hubA"/> and <paramref name="hubB"/>.
        /// Mirrors the archetype changes <c>WallUpgradeSystem.Loop2</c> applies
        /// on a player-initiated segment→gate conversion, but bypasses the
        /// 8 s timer and the faction-bank spend (scenarios run without a
        /// seeded economy). Behaviour:
        ///   1. Find the segment entity (via the hub's <c>WallHubLink</c> buffer).
        ///   2. Call <c>AlanthorWall.PickGateRegionInstances</c> with a null
        ///      focus to pick the segment-midpoint 5 (cap-at-length).
        ///   3. Tag each picked instance with <c>WallGateTag</c> +
        ///      <c>WallGateRegionTag</c> + <c>WallGateGroup{ Leader = centre }</c>
        ///      + <c>WallGateState</c>, and swap PresentationId to gate visual.
        /// No-op (logs a warning) if the segment can't be found or has zero
        /// live instances.
        /// </summary>
        private static void SeedFiveWideGateOnSegment(EntityManager em,
            Entity hubA, Entity hubB, Faction faction)
        {
            // Resolve the segment via hub A's link buffer.
            if (!em.HasBuffer<WallHubLink>(hubA))
            {
                UnityEngine.Debug.LogWarning(
                    "[ScenarioSetup] SeedFiveWideGateOnSegment: hubA has no WallHubLink buffer");
                return;
            }

            Entity segment = Entity.Null;
            var links = em.GetBuffer<WallHubLink>(hubA);
            for (int i = 0; i < links.Length; i++)
            {
                if (links[i].ConnectedHub == hubB)
                {
                    segment = links[i].Segment;
                    break;
                }
            }
            if (segment == Entity.Null || !em.Exists(segment))
            {
                UnityEngine.Debug.LogWarning(
                    "[ScenarioSetup] SeedFiveWideGateOnSegment: no segment between provided hubs");
                return;
            }

            // PickGateRegionInstances allocates a NativeList we own; we Dispose
            // after the loop. Entity.Null focus → centre-anchored window.
            using var members = AlanthorWall.PickGateRegionInstances(
                em, segment, Entity.Null, Allocator.Temp);

            if (members.Length == 0)
            {
                UnityEngine.Debug.LogWarning(
                    "[ScenarioSetup] SeedFiveWideGateOnSegment: segment has no live instances");
                return;
            }

            int leaderIdx = members.Length / 2;
            Entity leader = members[leaderIdx];

            for (int i = 0; i < members.Length; i++)
            {
                Entity inst = members[i];
                if (!em.Exists(inst)) continue;

                if (!em.HasComponent<WallGateTag>(inst))
                    em.AddComponentData(inst, new WallGateTag());
                if (!em.HasComponent<WallGateRegionTag>(inst))
                    em.AddComponentData(inst, new WallGateRegionTag());
                if (em.HasComponent<WallGateGroup>(inst))
                    em.SetComponentData(inst, new WallGateGroup { Leader = leader });
                else
                    em.AddComponentData(inst, new WallGateGroup { Leader = leader });
                if (!em.HasComponent<WallGateState>(inst))
                    em.AddComponentData(inst, new WallGateState { IsOpen = 0, RecheckTimer = 0f });

                em.SetComponentData(inst, new PresentationId
                {
                    Id = AlanthorWall.GatePresentationID
                });
            }
        }

        /// <summary>
        /// Sect Showcase: 12 test areas arranged in a 4x3 grid, one per sect.
        /// Each area has 3 friendly sect units (Blue) facing 5 enemy Swordsmen (Red).
        /// Player can select sect units and test their abilities.
        /// Layout: Alanthor sects (top row), Runai sects (middle row), Feraldis sects (bottom row).
        /// </summary>
        private static void SpawnSectShowcase(EntityManager em)
        {
            GameSettings.TotalPlayers = 2;
            GameSettings.IsObserver = false;

            // 12 sects: 4 columns x 3 rows
            var sects = new (string unitId, string label)[]
            {
                // Row 0 — Alanthor (4 sects)
                ("Sect_ScarGuard",         "Renewal: ScarGuard\nRapidMend (self-heal)"),
                ("Sect_Collector",        "Antiquity: GolemAutark\nArcanePulse (AOE dmg)"),
                ("Sect_Sallyguard",        "LivingStone: StoneWarden\nFortify (armor+root self)"),
                ("Sect_ArchivistAdept",     "VeiledMemory: ArchivistAdept\nDispel (strip buffs)"),
                // Row 1 — Runai (4 sects)
                ("Sect_FlameWarden",        "StillFlame: FlameWarden\nSanction (root enemy)"),
                ("Sect_VaultKeeper",        "QuietVault: VaultKeeper\nSafeguard (AOE armor)"),
                ("Sect_GlassmarkArcanist",  "MirrorRite: GlassmarkArcanist\nMirrorShield (reflect)"),
                ("Sect_Judicator",          "ShardJudgment: Judicator\nCondemn (+25% dmg taken)"),
                // Row 2 — Feraldis (4 sects)
                ("Sect_Ashblade",           "EmberAsh: Ashblade\nIgnite (fire dmg x3)"),
                ("Sect_Brandbreaker",       "HollowBrand: Brandbreaker\nWarCry (AOE slow)"),
                ("Sect_Chaincaster",        "FlamewroughtChains: Chaincaster\nChainBind (root)"),
                ("Sect_Nullblade",          "UnmakersGrasp: Nullblade\nVoidStrike (+40 next hit)"),
            };

            float colSpacing = 30f;  // distance between area centers in X
            float rowSpacing = 30f;  // distance between area centers in Z
            float gridOffsetX = -colSpacing * 1.5f; // center the 4-column grid
            float gridOffsetZ = -rowSpacing * 1f;    // center the 3-row grid

            for (int i = 0; i < sects.Length; i++)
            {
                int col = i % 4;
                int row = i / 4;

                float3 areaCenter = new float3(
                    gridOffsetX + col * colSpacing,
                    0f,
                    gridOffsetZ + row * rowSpacing);
                areaCenter = TerrainUtility.SnapToTerrain(areaCenter);

                // Spawn 3 friendly sect units (Blue) on the south side of the area
                for (int u = 0; u < 3; u++)
                {
                    float x = (u - 1) * 2.5f;
                    float3 pos = areaCenter + new float3(x, 0, -4f);
                    pos = TerrainUtility.SnapToTerrain(pos);
                    UnitFactory.Create(em, sects[i].unitId, pos, Faction.Blue);
                }

                // Spawn 5 enemy Swordsmen (Red) on the north side as targets
                for (int u = 0; u < 5; u++)
                {
                    float x = (u - 2) * 2.5f;
                    float3 pos = areaCenter + new float3(x, 0, 6f);
                    pos = TerrainUtility.SnapToTerrain(pos);
                    UnitFactory.Create(em, "Spearman", pos, Faction.Red);
                }
            }

            // Focus camera on center of grid
            CameraController.FocusOn(new UnityEngine.Vector3(0, 0, 0), instant: true);

        }

        /// <summary>
        /// Building Showcase: one of each building type, organised by culture.
        /// Five rows centred on origin, each row a different faction colour for
        /// quick visual separation:
        ///   Row 0 (Blue,    south): Era-1 generic buildings.
        ///   Row 1 (Teal):           Era-2 choice buildings (pre-culture).
        ///   Row 2 (Green):          Runai culture buildings.
        ///   Row 3 (Yellow):         Feraldis culture buildings.
        ///   Row 4 (Red,     north): Alanthor culture buildings.
        /// </summary>
        private static void SpawnBuildingShowcase(EntityManager em)
        {
            // Review grid: every building in every upgrade state on a flat,
            // empty map (victory conditions are already off in Scenario mode).
            //
            //   Age 0 column (Blue, no culture): each Age 0 building in its
            //     TRUE Lv0 state — a cultured faction can never show Lv0 on a
            //     completed building (the presentation clamps to culture L1),
            //     which is why this section runs under a culture-less faction.
            //     The Temple of Ridan sits at the bottom with all 6 chapel
            //     statues docked in its heptagon ring, and a Worker stands
            //     beside it for scale.
            //   One section per culture (Alanthor / Runai / Feraldis): rows
            //     are that culture's buildings, columns are L1 | L2 | L3 via
            //     BuildingUpgradeState — the same path a real level-up takes,
            //     so the variant switch and the footprint refit are exercised
            //     exactly as in a match.
            //
            // A bright-green 2 m build-grid overlay (the Gatherer's Hut
            // area-circle green) covers the whole layout so every footprint
            // can be read against real cells.
            const float Col = 22f;   // roomy for the largest footprints (12 m) + chapel ring
            const float Row = 22f;
            const float TopZ = 110f;

            EnsureShowcaseTerrain(360f);

            FactionColors.SetFactionCulture(Faction.Blue,   Cultures.None);
            FactionColors.SetFactionCulture(Faction.Red,    Cultures.Alanthor);
            FactionColors.SetFactionCulture(Faction.Green,  Cultures.Runai);
            FactionColors.SetFactionCulture(Faction.Yellow, Cultures.Feraldis);

            // ── Age 0 section (X = -150): true Lv0 states ────────────────
            string[] age0 = { "Fortress", "Hut", "GatherersHut", "Barracks",
                              "TempleOfRidan", "VaultOfAlmierra" };
            for (int i = 0; i < age0.Length; i++)
                PlaceShowcaseBuilding(em, age0[i], Faction.Blue,
                    new float3(-150f, 0f, TopZ - i * Row), level: 0);

            // Temple of Ridan, beside the Age 0 row.
            float3 templePos = new float3(-150f, 0f, TopZ - 7.5f * Row);
            templePos = TerrainUtility.SnapToTerrain(templePos);
            BuildingFactory.Create(em, "TempleOfRidan", templePos, Faction.Blue);

            // The size-reference Worker, beside the Temple.
            float3 workerPos = new float3(-134f, 0f, templePos.z + 10f);
            workerPos = TerrainUtility.SnapToTerrain(workerPos);
            UnitFactory.Create(em, "Worker", workerPos, Faction.Blue);

            // ── Culture sections: rows x (L1 | L2 | L3) ──────────────────
            // Alanthor_Wall is intentionally absent: it is a multi-entity hub
            // set, not a single upgradeable building (same rule as the
            // damage-test scenarios).
            var sections = new (Faction faction, float startX, string[] buildings)[]
            {
                (Faction.Red, -100f, new[] {
                    "Fortress", "Hut", "GatherersHut", "Barracks",
                    "Alanthor_Tower", "Alanthor_SiegeYard" }),
                (Faction.Green, -22f, new[] {
                    "Fortress", "Hut", "GatherersHut", "Barracks",
                    "ThessarasBazaar", "Runai_Outpost", "Runai_TradeHub",
                    "Runai_Vault", "Runai_SiegeWorkshop" }),
                (Faction.Yellow, 56f, new[] {
                    "Fortress", "Hut", "GatherersHut", "Barracks",
                    "FiendstoneKeep", "Feraldis_HuntingLodge", "Feraldis_LoggingStation",
                    "Feraldis_Foundry", "Feraldis_Tower", "Feraldis_Longhouse",
                    "Feraldis_SiegeYard" }),
            };

            foreach (var (faction, startX, buildings) in sections)
            {
                for (int r = 0; r < buildings.Length; r++)
                {
                    for (byte level = 1; level <= 3; level++)
                    {
                        var pos = new float3(startX + (level - 1) * Col, 0f, TopZ - r * Row);
                        var e = PlaceShowcaseBuilding(em, buildings[r], faction, pos, level);

                        // The completed-culture read
                        // (CultureConfig.GetCompletedCulture) resolves off the
                        // faction's Hall, so the culture must be stamped on
                        // the Hall entities as they appear — every later
                        // visual in the section then renders its culture
                        // branch.
                        if (r == 0 && e != Entity.Null)
                            StampCulture(em, e, FactionColors.GetFactionCulture(faction));
                    }
                }
            }

            // ── The green build-grid over the whole layout ───────────────
            ScenarioGridOverlay.Create(-170f, -140f, 120f, 130f);

            _scenarioFocus = new float3(-30f, 0f, 20f);
        }

        /// <summary>
        /// Garrison / Archery Range ladder (2026-11-01): three Alanthor
        /// factions side by side — Blue at L1, Red at L2, Green at L3 — each
        /// with its Fortress at the back, its Barracks (the Garrison) in the
        /// middle row and its Archery Range in front, every one on the same
        /// 8 x 8 m footprint under the green build grid, so the two ladders'
        /// scale and facing read cell for cell. One faction per level because
        /// a building level is FACTION-WIDE (Overview.md § Building levels):
        /// a single faction can only ever show one level of a type.
        /// </summary>
        private static void SpawnGarrisonRangeLadder(EntityManager em)
        {
            // 8 m footprints one 2 m cell apart: 10 m pitch both ways.
            const float Col = 10f;
            const float Row = 10f;
            EnsureShowcaseTerrain(200f);

            var factions = new[] { Faction.Blue, Faction.Red, Faction.Green };
            // Prepare sets TotalPlayers to 2; the third faction needs a bank
            // too, or its level row has nowhere to live (idempotent).
            EconomyBootstrap.EnsureFactionBanks(factions.Length);
            for (int i = 0; i < factions.Length; i++)
            {
                var f = factions[i];
                byte level = (byte)(i + 1);
                float x = (i - 1) * Col;
                FactionColors.SetFactionCulture(f, Cultures.Alanthor);

                // The completed-culture read resolves off the faction's Hall;
                // the Fortresses stand well behind the grid being reviewed.
                var hall = PlaceShowcaseBuilding(em, "Fortress", f, new float3((i - 1) * 18f, 0f, 26f), level);
                if (hall != Entity.Null) StampCulture(em, hall, Cultures.Alanthor);
                PlaceShowcaseBuilding(em, "Barracks", f, new float3(x, 0f, 0.5f * Row), level);
                PlaceShowcaseBuilding(em, "ArcheryRange", f, new float3(x, 0f, -0.5f * Row), level);

                // The level the presentation reads is the faction's, not the entity's.
                TheWaningBorder.Buildings.FactionBuildingLevels.Raise(em, f, "Barracks", level);
                TheWaningBorder.Buildings.FactionBuildingLevels.Raise(em, f, "ArcheryRange", level);
                TWBLog.Log($"[ScenarioSetup] ladder: {f} Barracks L{TheWaningBorder.Buildings.FactionBuildingLevels.Get(em, f, "Barracks")} " +
                           $"ArcheryRange L{TheWaningBorder.Buildings.FactionBuildingLevels.Get(em, f, "ArcheryRange")}");
            }

            ScenarioGridOverlay.Create(-30f, -24f, 60f, 70f);
            _scenarioFocus = new float3(0f, 0f, 0f);
        }

        /// <summary>
        /// Spawn one showcase building and stamp its upgrade level. Level 1-3
        /// drives the same BuildingUpgradeState the real upgrade flow uses, so
        /// BuildingPrefabSwapSystem performs the authentic variant switch;
        /// level 0 leaves the state unstamped (the culture-less faction shows
        /// the true Lv0 model).
        /// </summary>
        private static Entity PlaceShowcaseBuilding(EntityManager em, string buildingId,
            Faction faction, float3 pos, byte level)
        {
            pos = TerrainUtility.SnapToTerrain(pos);
            var e = BuildingFactory.Create(em, buildingId, pos, faction);
            if (e == Entity.Null || level == 0) return e;

            var st = em.HasComponent<BuildingUpgradeState>(e)
                ? em.GetComponentData<BuildingUpgradeState>(e)
                : default;
            st.Level = level;
            if (st.BaseHpMax == 0 && em.HasComponent<Health>(e))
                st.BaseHpMax = em.GetComponentData<Health>(e).Max;
            if (em.HasComponent<BuildingUpgradeState>(e)) em.SetComponentData(e, st);
            else em.AddComponentData(e, st);
            return e;
        }

        /// <summary>
        /// Grow the scenario's flat terrain to fit the showcase grid. The
        /// authored Scenario_BuildingShowcase terrain is 100 x 100 m — smaller
        /// than the layout — so widen it in place and re-centre it on the
        /// origin. Heightmap is all zeros, so resizing keeps it flat.
        /// </summary>
        private static void EnsureShowcaseTerrain(float size)
        {
            var terrain = Terrain.activeTerrain;
            if (terrain == null || terrain.terrainData == null) return;

            var td = terrain.terrainData;
            if (td.size.x < size)
                td.size = new Vector3(size, Mathf.Max(1f, td.size.y), size);
            terrain.transform.position = new Vector3(-size * 0.5f, 0f, -size * 0.5f);
            terrain.Flush();
        }

        /// <summary>
        /// Building-damage shader test. Places a row of Alanthor buildings and
        /// tags each with <see cref="DebugBuildingDamageTarget"/> so
        /// DebugBuildingDamageSystem drains 5% of their max HP per second, so the
        /// normal collapse plays when each building hits 0 HP (~20 s after
        /// spawn). (The progressive damage shader this once reviewed was removed
        /// from the game on 2026-10-30.)
        /// </summary>
        private static void SpawnBuildingDamageTest(EntityManager em)
        {
            FactionColors.SetFactionCulture(Faction.Red, Cultures.Alanthor);

            // Single-entity Alanthor buildings (Alanthor_Wall is a multi-entity
            // hub, so it's intentionally left out of the damage row).
            var buildings = new[]
            {
                "Fortress", "Barracks", "Alanthor_Tower",
                "Alanthor_SiegeYard",
            };

            const float ColSpacing = 16f;
            float startX = -((buildings.Length - 1) * 0.5f) * ColSpacing;

            for (int c = 0; c < buildings.Length; c++)
            {
                float3 pos = new float3(startX + c * ColSpacing, 0f, 0f);
                pos = TerrainUtility.SnapToTerrain(pos);
                var e = BuildingFactory.Create(em, buildings[c], pos, Faction.Red);
                if (e != Entity.Null)
                    em.AddComponentData(e, new DebugBuildingDamageTarget { Accumulator = 0f });
            }

            _scenarioFocus = float3.zero;
        }

        /// <summary>
        /// Building-damage showcase. A grid of buildings — one row per culture
        /// (generic / Runai / Feraldis / Alanthor) — each tagged with
        /// <see cref="DebugBuildingDamageTarget"/> so DebugBuildingDamageSystem
        /// drains 5% of their max HP per second. Exercises the collapse across many
        /// building meshes at once. Multi-entity hubs (e.g. Alanthor_Wall) are left out so every
        /// placed building is a single damageable entity.
        /// </summary>
        private static void SpawnBuildingDamageShowcase(EntityManager em)
        {
            const float ColSpacing = 16f;
            const float RowZSpacing = 24f;

            FactionColors.SetFactionCulture(Faction.Blue,   Cultures.None);
            FactionColors.SetFactionCulture(Faction.Green,  Cultures.Runai);
            FactionColors.SetFactionCulture(Faction.Yellow, Cultures.Feraldis);
            FactionColors.SetFactionCulture(Faction.Red,    Cultures.Alanthor);

            var rows = new (Faction faction, string[] buildings)[]
            {
                (Faction.Blue,   new[] { "Fortress", "Hut", "GatherersHut", "Barracks" }),
                (Faction.Green,  new[] { "Runai_Outpost", "Runai_TradeHub", "ThessarasBazaar", "Runai_Vault" }),
                (Faction.Yellow, new[] { "Feraldis_HuntingLodge", "Feraldis_Longhouse", "Feraldis_Tower", "Feraldis_Foundry" }),
                (Faction.Red,    new[] { "Alanthor_Tower", "Alanthor_SiegeYard" }),
            };

            float startZ = -((rows.Length - 1) * 0.5f) * RowZSpacing;

            for (int r = 0; r < rows.Length; r++)
            {
                var (faction, buildings) = rows[r];
                float rowZ = startZ + r * RowZSpacing;
                float startX = -((buildings.Length - 1) * 0.5f) * ColSpacing;

                for (int c = 0; c < buildings.Length; c++)
                {
                    float3 pos = new float3(startX + c * ColSpacing, 0f, rowZ);
                    pos = TerrainUtility.SnapToTerrain(pos);
                    var e = BuildingFactory.Create(em, buildings[c], pos, faction);
                    if (e != Entity.Null)
                        em.AddComponentData(e, new DebugBuildingDamageTarget { Accumulator = 0f });
                }
            }

            _scenarioFocus = float3.zero;
        }

        /// <summary>
        /// The Border Combat Test: five attacker/target pairs, each row a
        /// single Border unit hitting an "invincible" Hall (HP = 1e9) so the
        /// attack reads continuously. Row spacing 35 m keeps each
        /// Veilstinger/Godsplinter's secondary-target search inside its own
        /// row (no cross-row leakage with a 24 m max range).
        ///
        ///   Row 0 (z = -70): Crystalling melee  vs Hall   (start 5 m apart)
        ///   Row 1 (z = -35): Veilstinger max    vs Hall   (24 m — laser cap)
        ///   Row 2 (z =   0): Veilstinger middle vs Hall   (16 m — mid-band)
        ///   Row 3 (z = +35): Godsplinter max    vs Hall   (22 m — laser cap)
        ///   Row 4 (z = +70): Godsplinter middle vs Hall   (13 m — mid-band)
        /// </summary>
        private static void SpawnBorderCombatTest(EntityManager em)
        {
            // Camera focuses on origin (middle row by default).
            SpawnBorderTestPair(em, "Crystalling",  5f,  -70f);
            SpawnBorderTestPair(em, "Veilstinger", 24f, -35f);
            SpawnBorderTestPair(em, "Veilstinger", 16f,   0f);
            SpawnBorderTestPair(em, "Godsplinter", 22f,  35f);
            SpawnBorderTestPair(em, "Godsplinter", 13f,  70f);

            // Starter veilstone patch placed between rows 3 (z=0) and 4 (z=35),
            // off the firing line at x=0 z=17.5 so it sits in clear camera view.
            SpawnBattleSiteVeilstoneOutcropping(em, new float3(0f, 0f, 17.5f));
        }

        /// <summary>
        /// Spawn one row of the Border Combat Test: an invincible invisible
        /// dummy on the right and a Red Border unit on the left. The dummy
        /// has just enough ECS components for TargetingSystem to lock onto
        /// it (LocalTransform + FactionTag + BuildingTag + Health) and no
        /// PresentationId, so the projectile and its impact VFX play out in
        /// full view rather than being clipped by a building mesh.
        /// </summary>
        private static void SpawnBorderTestPair(EntityManager em, string unitId, float distance, float rowZ)
        {
            float halfDist = distance * 0.5f;

            // Invincible invisible target on the right.
            float3 dummyPos = new float3(halfDist, 0f, rowZ);
            dummyPos = TerrainUtility.SnapToTerrain(dummyPos);
            CreateInvincibleDummy(em, dummyPos, Faction.Blue);

            // Attacker: Border unit on the left, facing the dummy.
            float3 attackerPos = new float3(-halfDist, 0f, rowZ);
            attackerPos = TerrainUtility.SnapToTerrain(attackerPos);
            UnitFactory.Create(em, unitId, attackerPos, Faction.Red);
        }

        /// <summary>
        /// Spawn a barebones invincible test dummy: just enough ECS state for
        /// the targeting + combat systems to engage it. No PresentationId, so
        /// no visual is ever spawned — the explosion VFX has an unobstructed
        /// stage. HP is 1 × 10⁹ so it can't die in any practical session.
        /// </summary>
        /// <summary>
        /// A target that is a real unit (a Swordsman) so hit effects have a
        /// body to land on, but cannot die, cannot move and cannot fight back:
        /// a billion HP, held in place, no damage. Not Invulnerable — that
        /// skips the hit path, and the hit is the point.
        /// </summary>
        private static Entity CreateInvincibleUnitDummy(EntityManager em, float3 position, Faction faction)
        {
            var e = UnitFactory.Create(em, "Alanthor_Swordsman", position, faction);
            if (e == Entity.Null) return CreateInvincibleDummy(em, position, faction);
            MakeImmortal(em, e);
            if (em.HasComponent<Damage>(e)) em.SetComponentData(e, new Damage { Value = 0 });
            TransientState.SetFlag<HoldPositionTag>(em, e);
            return e;
        }

        private static Entity CreateInvincibleDummy(EntityManager em, float3 position, Faction faction)
        {
            var entity = em.CreateEntity(
                typeof(LocalTransform),
                typeof(FactionTag),
                typeof(BuildingTag),
                typeof(Health),
                typeof(Radius)
            );
            em.SetComponentData(entity, LocalTransform.FromPosition(position));
            em.SetComponentData(entity, new FactionTag { Value = faction });
            em.SetComponentData(entity, new Health { Value = 1_000_000_000, Max = 1_000_000_000 });
            // Small radius so attackers stop at the right distance and the
            // projectile-hit XZ check (HitRadius = 0.8 m) lands on the point.
            em.SetComponentData(entity, new Radius { Value = 0.5f });
            return entity;
        }

        /// <summary>
        /// Seed a starter resource patch for the battle-site test scenarios.
        /// Purely a fixed mineable field — veilstone does not regrow or
        /// respawn (it behaves exactly like iron).
        /// </summary>
        private static void SpawnBattleSiteVeilstoneOutcropping(EntityManager em, float3 center)
        {
            center = TerrainUtility.SnapToTerrain(center);

            const int NodeCount = 44;
            const int VeilstonePerNode = 60;

            // Hex grid for an even, packed cluster — same approach as
            // VeilstoneOutcroppingBootstrap's near patch. 3 rings yield 37 slots;
            // 4 rings yield 61; we walk slot-by-slot until we've placed 44.
            const int Rings = 4;
            const float Spacing = 2.6f;     // hex-cell spacing; 2.6 m node-to-node hops stay under PatchClusterRadius (3 m adjacency) so the whole grid floods as one patch
            const float SQRT3_OVER_2 = 0.8660254f;

            int placed = 0;

            // Centre cell first.
            PlaceNode(em, center, 0f, 0f);
            placed++;

            // Ring walk.
            int[,] hexDirs = new int[,]
            {
                {  1,  0 }, {  1, -1 }, {  0, -1 },
                { -1,  0 }, { -1,  1 }, {  0,  1 }
            };

            for (int ring = 1; ring <= Rings && placed < NodeCount; ring++)
            {
                int q = -ring;
                int r = ring;
                for (int side = 0; side < 6 && placed < NodeCount; side++)
                {
                    for (int step = 0; step < ring && placed < NodeCount; step++)
                    {
                        float ox = Spacing * (q + r * 0.5f);
                        float oz = Spacing * r * SQRT3_OVER_2;
                        PlaceNode(em, center, ox, oz);
                        placed++;
                        q += hexDirs[side, 0];
                        r += hexDirs[side, 1];
                    }
                }
            }

            TWBLog.Log($"[ScenarioSetup] seeded {placed}-node resource patch at ({center.x:F1}, {center.z:F1}) — one border-unit death will tip it past {placed + 1}.");

            static void PlaceNode(EntityManager em, float3 center, float ox, float oz)
            {
                float x = center.x + ox;
                float z = center.z + oz;
                float y = TerrainUtility.GetHeight(x, z);
                VeilstoneOutcropping.Create(em, new float3(x, y, z), VeilstonePerNode);
            }
        }

        /// <summary>
        /// Patrol Defense: six Veilstingers walk a 15 m radius circle clockwise
        /// while a wave of passive soldiers spawns every 3 s from a 35 m outer
        /// ring and walks toward the centre. Veilstingers fire while moving
        /// and split their two guns across the two nearest soldiers when
        /// available (single soldier → both guns on it; two+ → one each).
        /// Soldiers don't shoot back — their Damage and Target components are
        /// stripped right after creation, so combat queries can't match them.
        /// </summary>
        private static void SpawnPatrolDefense(EntityManager em)
        {
            const float CircleRadius = 15f;
            const int   VeilstingerCount = 6;
            const int   WaypointCount = 12;  // 30° spacing
            const float OuterSpawnRadius = 35f;
            const float InnerTargetRadius = 5f;
            const float WaveInterval = 3f;

            Vector3 center = Vector3.zero;

            // Generate the patrol loop — N points spaced evenly on the circle.
            var waypoints = new Vector3[WaypointCount];
            for (int i = 0; i < WaypointCount; i++)
            {
                float ang = (i / (float)WaypointCount) * Mathf.PI * 2f;
                float x = center.x + Mathf.Cos(ang) * CircleRadius;
                float z = center.z + Mathf.Sin(ang) * CircleRadius;
                waypoints[i] = new Vector3(x, TerrainUtility.GetHeight(x, z), z);
            }

            // Patrol controller GameObject — drives DesiredDestination every
            // LateUpdate so the standard movement systems carry the units.
            var patrolGo = new GameObject("ScenarioPatrolController");
            var patrol = patrolGo.AddComponent<ScenarioPatrolController>();

            // 6 Veilstingers, each starting at every other waypoint so they
            // stay roughly evenly spaced as they walk the loop.
            int stride = WaypointCount / VeilstingerCount; // 2
            for (int i = 0; i < VeilstingerCount; i++)
            {
                int startIdx = i * stride;
                Vector3 spawn = waypoints[startIdx];
                var entity = Veilstinger.Create(em,
                    new float3(spawn.x, spawn.y, spawn.z), Faction.Red);
                if (entity == Entity.Null) continue;

                // HoldPositionTag prevents the Veilstinger combat system's
                // chase branch from overwriting the patrol's DesiredDestination
                // when a soldier exits maxRange. The in-range branch no
                // longer touches movement on its own.
                TransientState.SetFlag<HoldPositionTag>(em, entity);

                // PatrolTag flags the unit as an "active scanner" in
                // TargetingSystem — without it, the auto-acquire skips any
                // unit whose DesiredDestination.Has is set, and the patrol
                // controller writes that every frame. The result without
                // this tag is that the Veilstingers never get a target
                // assigned and never fire.
                if (!em.HasComponent<PatrolTag>(entity))
                    em.AddComponent<PatrolTag>(entity);

                patrol.Units.Add(new ScenarioPatrolController.PatrolUnit
                {
                    Entity = entity,
                    Waypoints = waypoints,
                    // Walk toward the NEXT waypoint so the unit starts moving.
                    CurrentWaypoint = (startIdx + 1) % WaypointCount,
                });
            }

            // Wave spawner GameObject — passive Faction.Blue soldiers spawn
            // on the outer ring and head for a random point near the centre.
            var spawnerGo = new GameObject("ScenarioWaveSpawner");
            var spawner = spawnerGo.AddComponent<ScenarioWaveSpawner>();
            spawner.Center = center;
            spawner.SpawnRadius = OuterSpawnRadius;
            spawner.InnerTargetRadius = InnerTargetRadius;
            spawner.Interval = WaveInterval;
            spawner.UnitId = "Spearman";
            spawner.SoldierFaction = Faction.Blue;

            // Starter 44-node resource patch east of the patrol ring (just past
            // the 35 m outer spawn) — a fixed mineable field for the scenario.
            SpawnBattleSiteVeilstoneOutcropping(em, new float3(50f, 0f, 0f));
        }

        /// <summary>
        /// Alanthor Vs Veilstone Horde: 2 battalions of each Alanthor battalion-tier
        /// unit (Swordsman / Crossbowman / Cataphract = 6 battalions total) on the
        /// south side facing a 50-unit Veilstone horde — 30 Crystallings, 15
        /// Veilstingers, 5 Godsplinters — on the north side. Both armies
        /// attack-move toward the centre on spawn.
        /// </summary>
        private static void SpawnAlanthorVsBorder(EntityManager em)
        {
            // Set the Red player faction to the Alanthor culture so the
            // battalion units render with the right cultural treatment.
            FactionColors.SetFactionCulture(Faction.Red, Cultures.Alanthor);

            float3 center = float3.zero;
            float armyOffset = ArmySeparation * 0.5f;

            // ── Alanthor (Red, south) ──
            // Three rows of 2 battalions: Swordsman front, Crossbowman behind,
            // Cataphract at the back (cavalry held in reserve / flank).
            var redCenter = new float3(0, 0, -armyOffset);
            SpawnArmyRow(em, "Alanthor_Swordsman",    Faction.Red, 2, redCenter);
            SpawnArmyRow(em, "Alanthor_Crossbowman", Faction.Red, 2, redCenter + new float3(0, 0, -RowSpacing));
            SpawnArmyRow(em, "Alanthor_Cataphract",  Faction.Red, 2, redCenter + new float3(0, 0, -RowSpacing * 2f));
            SpawnArmyRow(em, "Alanthor_Longbowman",           Faction.Red, 2, redCenter + new float3(0, 0, -RowSpacing * 3f));
            AttackMoveAllBattalions(em, Faction.Red, center);

            // ── Veilstone Horde (Blue, north) ──
            // 30 Crystallings (melee front), 15 Veilstingers (mid),
            // 5 Godsplinters (siege rear). Spawned as loose units; each
            // gets an AttackMoveCommand toward centre so they march in.
            var blueCenter = new float3(0, 0, armyOffset);
            const float HordeUnitSpacing = 2f;

            // Row depths relative to blueCenter (positive Z = farther from centre).
            float crystallingDepth = 0f;
            float veilstingerDepth = RowSpacing;
            float godsplinterDepth = RowSpacing * 2f;

            // 30 Crystallings — two rows of 15.
            for (int i = 0; i < 30; i++)
            {
                int col = i % 15;
                int row = i / 15;
                float x = (col - 7f) * HordeUnitSpacing;
                float3 pos = blueCenter + new float3(x, 0, crystallingDepth + row * HordeUnitSpacing);
                pos = TerrainUtility.SnapToTerrain(pos);
                var e = UnitFactory.Create(em, "Crystalling", pos, Faction.Blue);
                if (e != Entity.Null) AttackMoveCommandHelper.Execute(em, e, center);
            }

            // 15 Veilstingers — one row.
            for (int i = 0; i < 15; i++)
            {
                float x = (i - 7f) * HordeUnitSpacing * 1.5f;
                float3 pos = blueCenter + new float3(x, 0, veilstingerDepth);
                pos = TerrainUtility.SnapToTerrain(pos);
                var e = UnitFactory.Create(em, "Veilstinger", pos, Faction.Blue);
                if (e != Entity.Null) AttackMoveCommandHelper.Execute(em, e, center);
            }

            // 5 Godsplinters — one row, spaced wider (siege-class).
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2f) * HordeUnitSpacing * 3f;
                float3 pos = blueCenter + new float3(x, 0, godsplinterDepth);
                pos = TerrainUtility.SnapToTerrain(pos);
                var e = UnitFactory.Create(em, "Godsplinter", pos, Faction.Blue);
                if (e != Entity.Null) AttackMoveCommandHelper.Execute(em, e, center);
            }

            // Starter 44-node resource patch east of the battle line — a fixed
            // mineable field for the scenario.
            SpawnBattleSiteVeilstoneOutcropping(em, new float3(40f, 0f, 0f));
        }

        /// <summary>
        /// Longbowman animation showcase. Spawns the Longbowman in each of the
        /// states the game drives so its idle / run / shoot / death clips can be
        /// reviewed live, exactly as gameplay produces them:
        ///   1. one idle Longbowman (Target stripped, so it never engages);
        ///   2. one patrolling back and forth between two waypoints;
        ///   3. two Longbowmen firing on an invincible dummy from ~16 m and ~34 m;
        ///   4. a spawner that sends a Longbowman every 5 s at an immortal
        ///      attacking enemy, where each one walks in and dies — then the
        ///      next one spawns.
        /// All showcase units are Blue (local player); targets/enemy are Red.
        /// </summary>
        private static void SpawnLongbowmanShowcase(EntityManager em)
        {
            // Authored around origin; SpawnScenarioEntities re-centers the whole
            // scenario onto the player-1 start afterwards (o is the local origin).
            float3 o = float3.zero;

            // ── 1) Idle ──
            // Strip Target so the targeting/combat systems skip it (same trick
            // ScenarioWaveSpawner uses for passive walkers) — it just idles.
            {
                float3 pos = o + new float3(-18f, 0f, 0f);
                pos = TerrainUtility.SnapToTerrain(pos);
                var idle = UnitFactory.Create(em, "Alanthor_Longbowman", pos, Faction.Blue);
                if (idle != Entity.Null) StripTarget(em, idle);
            }

            // ── 2) Patrol back and forth ──
            // A ScenarioPatrolController walks it between two waypoints via the
            // standard MovementSystem. Target stripped so it never stops to fight.
            {
                Vector3 a = new Vector3(o.x - 8f, 0f, o.z + 12f);
                Vector3 b = new Vector3(o.x - 8f, 0f, o.z - 12f);
                a = TerrainUtility.SnapToTerrain(a);
                b = TerrainUtility.SnapToTerrain(b);

                var patrol = UnitFactory.Create(em, "Alanthor_Longbowman",
                    new float3(a.x, a.y, a.z), Faction.Blue);
                if (patrol != Entity.Null)
                {
                    StripTarget(em, patrol);

                    // The patrol controller only drives units that already have
                    // DesiredDestination — Longbowman.Create doesn't add one.
                    SetDestination(em, patrol, new float3(b.x, b.y, b.z));

                    var go = new GameObject("ShowcasePatrolController");
                    var ctrl = go.AddComponent<ScenarioPatrolController>();
                    ctrl.Units.Add(new ScenarioPatrolController.PatrolUnit
                    {
                        Entity = patrol,
                        Waypoints = new[] { a, b },
                        CurrentWaypoint = 1, // head for b first
                    });
                }
            }

            // ── 3) Two shooters vs an invincible target, different ranges ──
            {
                float3 dummyPos = o + new float3(10f, 0f, 14f);
                dummyPos = TerrainUtility.SnapToTerrain(dummyPos);
                CreateInvincibleDummy(em, dummyPos, Faction.Red);

                // Near ~16 m, far ~34 m. Both inside Longbowman LOS (35) and
                // attack range (12-40), so they auto-acquire and keep firing.
                float3 near = o + new float3(10f, 0f, -2f);
                float3 far  = o + new float3(10f, 0f, -20f);
                near = TerrainUtility.SnapToTerrain(near);
                far = TerrainUtility.SnapToTerrain(far);
                UnitFactory.Create(em, "Alanthor_Longbowman", near, Faction.Blue);
                UnitFactory.Create(em, "Alanthor_Longbowman", far,  Faction.Blue);
            }

            // ── 4) Spawner -> immortal attacking enemy -> death loop ──
            {
                float3 enemyPos = o + new float3(10f, 0f, 48f);
                enemyPos = TerrainUtility.SnapToTerrain(enemyPos);

                // Immortal attacker: a melee unit that one-shots the incoming
                // (passive) Longbowmen so the death clip plays reliably. Huge HP
                // = immortal; HoldPositionTag keeps it planted at the lane end.
                var enemy = UnitFactory.Create(em, "Spearman", enemyPos, Faction.Red);
                if (enemy != Entity.Null)
                {
                    MakeImmortal(em, enemy);
                    if (em.HasComponent<Damage>(enemy))
                        em.SetComponentData(enemy, new Damage { Value = 100_000 });
                    if (em.HasComponent<AttackCooldown>(enemy))
                    {
                        var cd = em.GetComponentData<AttackCooldown>(enemy);
                        cd.Cooldown = 0.6f;
                        em.SetComponentData(enemy, cd);
                    }
                    PlantStationary(em, enemy);
                }

                // Wave spawner: one Longbowman every 5 s on a ring around the
                // enemy; each walks in (combat stripped by the spawner) and dies.
                var go = new GameObject("ShowcaseLongbowmanSpawner");
                var spawner = go.AddComponent<ScenarioWaveSpawner>();
                spawner.Center = new Vector3(enemyPos.x, enemyPos.y, enemyPos.z);
                spawner.SpawnRadius = 20f;
                spawner.InnerTargetRadius = 1.5f;
                spawner.Interval = 5f;
                spawner.UnitId = "Alanthor_Longbowman";
                spawner.SoldierFaction = Faction.Blue;
            }
        }

        /// <summary>
        /// Longbowman line battle: two teams of 30 Longbowmen face off across
        /// the player-1 start. Each team is split into two 3x5 blocks (5 wide,
        /// 3 deep = 15 each). The firing lines are placed ~30 m apart so every
        /// archer sits inside Longbowman LOS/range (12–40 m) and trades volleys
        /// without charging; HoldPositionTag keeps the formation intact.
        /// Blue (south) faces north, Red (north) faces south.
        /// </summary>
        private static void SpawnLongbowmanBattle(EntityManager em)
        {
            // Authored around origin; SpawnScenarioEntities re-centers afterwards.
            float3 o = float3.zero;

            const int Cols = 5;               // each block is 5 wide…
            const int Rows = 3;               // …and 3 deep (5x3 = 15; two blocks = 30/team)
            const float UnitSpacing = 3f;     // gap between archers in a block
            const float BlockGap = 8f;        // gap between a team's two blocks (along X)
            const float TeamSeparation = 30f; // distance between the two firing lines (along Z)

            float blockWidth = (Cols - 1) * UnitSpacing;            // 12 m
            float blockOffsetX = (blockWidth + BlockGap) * 0.5f;    // half the two-block span

            float blueZ = o.z - TeamSeparation * 0.5f;  // south team
            float redZ = o.z + TeamSeparation * 0.5f;   // north team

            // Face the opposing line (model forward is +Z, so Blue = identity,
            // Red = 180°). Both teams therefore aim across the player-1 start.
            quaternion blueFacing = quaternion.LookRotationSafe(new float3(0, 0, 1), math.up());
            quaternion redFacing = quaternion.LookRotationSafe(new float3(0, 0, -1), math.up());

            // Two 3x5 blocks per team, side by side along X, centred on the start.
            SpawnLongbowBlock(em, new float3(o.x - blockOffsetX, 0, blueZ), Cols, Rows, UnitSpacing, Faction.Blue, blueFacing);
            SpawnLongbowBlock(em, new float3(o.x + blockOffsetX, 0, blueZ), Cols, Rows, UnitSpacing, Faction.Blue, blueFacing);
            SpawnLongbowBlock(em, new float3(o.x - blockOffsetX, 0, redZ), Cols, Rows, UnitSpacing, Faction.Red, redFacing);
            SpawnLongbowBlock(em, new float3(o.x + blockOffsetX, 0, redZ), Cols, Rows, UnitSpacing, Faction.Red, redFacing);
        }

        /// <summary>
        /// Spawn one cols×rows block of Longbowmen centred on <paramref name="center"/>,
        /// each facing <paramref name="facing"/> and holding position so the
        /// formation stays put while the two lines trade fire (units auto-acquire
        /// enemies in LOS via TargetingSystem).
        /// </summary>
        private static void SpawnLongbowBlock(EntityManager em, float3 center, int cols, int rows,
            float spacing, Faction faction, quaternion facing)
        {
            float halfW = (cols - 1) * spacing * 0.5f;
            float halfD = (rows - 1) * spacing * 0.5f;

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float3 pos = center + new float3(c * spacing - halfW, 0, r * spacing - halfD);
                    pos = TerrainUtility.SnapToTerrain(pos);

                    var e = UnitFactory.Create(em, "Alanthor_Longbowman", pos, faction);
                    if (e == Entity.Null) continue;

                    if (em.HasComponent<LocalTransform>(e))
                    {
                        var xf = em.GetComponentData<LocalTransform>(e);
                        xf.Rotation = facing;
                        em.SetComponentData(e, xf);
                    }

                    // Hold the line — don't chase out-of-range enemies, but
                    // DO shoot what is in range.
                    PlantStationary(em, e);
                }
            }
        }

        // ═══════════════════════════════════════════════════════════════
        // HELPERS
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Number of individual soldiers a single Alanthor battalion fans out
        /// into. The army scenarios author Alanthor troops one entity per
        /// battalion ("battalion model"); this expands each into a block of
        /// individuals so the scenarios reflect real squad sizes.
        /// </summary>
        private const int AlanthorBattalionSize = 20;

        /// <summary>
        /// True for Alanthor troop units that stand in for a battalion of
        /// soldiers (infantry / archers / cavalry). The Ballista is a single
        /// siege engine, not a battalion, so it is excluded.
        /// </summary>
        private static bool IsAlanthorBattalionUnit(string unitId)
        {
            return unitId == "Alanthor_Longbowman"
                || (unitId.StartsWith("Alanthor_") && unitId != "Alanthor_Catapult");
        }

        /// <summary>
        /// Spawn one army "slot". For an Alanthor battalion unit this fans out
        /// into a packed block of <see cref="AlanthorBattalionSize"/> individual
        /// soldiers centred on the slot (battalion → individuals); every other
        /// unit spawns as a single entity. Routed through by SpawnArmyRow /
        /// SpawnArmyGrid, so every battalion-model army scenario picks it up.
        /// </summary>
        internal static void SpawnBattalion(EntityManager em, string unitId, float3 center, Faction faction)
        {
            if (!IsAlanthorBattalionUnit(unitId))
            {
                float3 single = center;
                single = TerrainUtility.SnapToTerrain(single);
                UnitFactory.Create(em, unitId, single, faction);
                return;
            }

            // 5-wide x 4-deep packed block = 20 soldiers, centred on the slot.
            const int cols = 5;
            const int rows = AlanthorBattalionSize / cols; // 4
            const float spacing = 1.6f;
            float halfW = (cols - 1) * spacing * 0.5f;
            float halfD = (rows - 1) * spacing * 0.5f;

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float3 p = center + new float3(c * spacing - halfW, 0, r * spacing - halfD);
                    p = TerrainUtility.SnapToTerrain(p);
                    UnitFactory.Create(em, unitId, p, faction);
                }
            }
        }

        /// <summary>
        /// Spawn a grid of battalions (cols x rows) centered on the given position.
        /// Uses frontUnitId for the first row and backUnitId for subsequent rows.
        /// </summary>
        private static void SpawnArmyGrid(EntityManager em, string frontUnitId, string backUnitId,
            Faction faction, int cols, int rows, float3 center)
        {
            for (int row = 0; row < rows; row++)
            {
                string unitId = (row == 0) ? frontUnitId : backUnitId;
                for (int col = 0; col < cols; col++)
                {
                    float x = (col - (cols - 1) * 0.5f) * ArmySpacing;
                    float z = (faction == Faction.Blue) ? -row * RowSpacing : row * RowSpacing;
                    float3 pos = center + new float3(x, 0, z);
                    SpawnBattalion(em, unitId, pos, faction);
                }
            }
        }

        /// <summary>
        /// Spawn a single row of units centered on the given position.
        /// </summary>
        private static void SpawnArmyRow(EntityManager em, string unitId, Faction faction,
            int count, float3 center)
        {
            for (int col = 0; col < count; col++)
            {
                float x = (col - (count - 1) * 0.5f) * ArmySpacing;
                float3 pos = center + new float3(x, 0, 0);
                SpawnBattalion(em, unitId, pos, faction);
            }
        }

        /// <summary>
        /// Resolve player 1's designed start position. Scenarios bypass the
        /// normal skirmish spawn path (SpawnDelayHelper → PlayerSpawnSystem),
        /// which is what scans the scene for PlayerStartMarkers, so a scenario
        /// that wants to sit on the player's start has to look the marker up
        /// itself — otherwise it defaults to world origin, which on water-heavy
        /// maps spawns everything underwater. Player 1 is the local player
        /// (Faction.Blue in scenarios). Falls back to the first available
        /// marker, then to origin. The returned position is snapped to terrain
        /// height.
        /// </summary>
        private static float3 GetPlayer1StartPosition()
        {
            // Scenarios don't run the marker scan; do it here so a hand-authored
            // map's PlayerStartMarkers are honoured.
            MapMarkerRegistry.Refresh();
            TheWaningBorder.World.Regions.RegionMap.BuildFromMarkers();

            PlayerStartMarker marker =
                MapMarkerRegistry.FindPlayerMarker(GameSettings.LocalPlayerFaction);
            if (marker == null)
            {
                foreach (var m in MapMarkerRegistry.PlayerStarts)
                {
                    if (m != null) { marker = m; break; }
                }
            }

            float3 pos = float3.zero;
            if (marker != null)
            {
                var w = marker.WorldPosition;
                pos = new float3(w.x, 0f, w.z);
            }
            else
            {
                Debug.LogWarning(
                    "[ScenarioSetup] No PlayerStartMarker found — scenario stays " +
                    "centered on world origin (may be underwater).");
            }

            pos = TerrainUtility.SnapToTerrain(pos);
            return pos;
        }

        /// <summary>
        /// Shift everything the active scenario just spawned by (ox, oz) so the
        /// layout — authored around world origin — sits on the player-1 start.
        /// Covers entity transforms plus the world positions held by pre-set
        /// move/attack/guard commands and the runtime spawner / patrol
        /// MonoBehaviours. Entities are flat (world-space LocalTransform, no
        /// Parent hierarchy — the presentation layer reads LocalTransform as the
        /// world position), so shifting every transform is safe and complete.
        /// Each shifted position is re-grounded to terrain height at its new XZ.
        /// </summary>
        private static void RecenterScenario(EntityManager em, float ox, float oz)
        {
            // 1. Every entity transform.
            {
                var q = QC_LocalTransform.Get(em, QT_LocalTransform);
                using var ents = q.ToEntityArray(Allocator.Temp);
                foreach (var e in ents)
                {
                    var xf = em.GetComponentData<LocalTransform>(e);
                    xf.Position = Reground(xf.Position, ox, oz);
                    em.SetComponentData(e, xf);
                }
            }

            // ... and what a stretch of wall knows about where it runs.
            {
                var q = QC_WallSegments.Get(em, QT_WallSegments);
                using var ents = q.ToEntityArray(Allocator.Temp);
                foreach (var e in ents)
                {
                    var c = em.GetComponentData<WallConnection>(e);
                    c.PosA = Reground(c.PosA, ox, oz);
                    c.PosB = Reground(c.PosB, ox, oz);
                    em.SetComponentData(e, c);
                    var cells = em.GetBuffer<WallInstanceRef>(e);
                    for (int i = 0; i < cells.Length; i++)
                        cells[i] = new WallInstanceRef { Instance = cells[i].Instance, Position = Reground(cells[i].Position, ox, oz) };
                    if (!em.HasBuffer<WallCurvePoint>(e)) continue;
                    var line = em.GetBuffer<WallCurvePoint>(e);
                    for (int i = 0; i < line.Length; i++)
                        line[i] = new WallCurvePoint { Position = Reground(line[i].Position, ox, oz) };
                }
            }

            // 2. Pre-set move / attack / guard targets, so commanded armies head
            //    to the re-centered battle instead of marching back to origin.
            {
                var q = QC_DesiredDestination.Get(em, QT_DesiredDestination);
                using var ents = q.ToEntityArray(Allocator.Temp);
                foreach (var e in ents)
                {
                    var c = em.GetComponentData<DesiredDestination>(e);
                    if (c.Has == 0) continue;
                    c.Position = Reground(c.Position, ox, oz);
                    em.SetComponentData(e, c);
                }
            }
            {
                var q = QC_AttackMoveCommand.Get(em, QT_AttackMoveCommand);
                using var ents = q.ToEntityArray(Allocator.Temp);
                foreach (var e in ents)
                {
                    var c = em.GetComponentData<AttackMoveCommand>(e);
                    c.Destination = Reground(c.Destination, ox, oz);
                    em.SetComponentData(e, c);
                }
            }
            {
                var q = QC_GuardPoint.Get(em, QT_GuardPoint);
                using var ents = q.ToEntityArray(Allocator.Temp);
                foreach (var e in ents)
                {
                    var c = em.GetComponentData<GuardPoint>(e);
                    if (c.Has == 0) continue;
                    c.Position = Reground(c.Position, ox, oz);
                    em.SetComponentData(e, c);
                }
            }

            // 3. Runtime spawners / patrol routes (MonoBehaviours, not entities).
            foreach (var sp in UnityEngine.Object.FindObjectsByType<ScenarioWaveSpawner>(
                         FindObjectsSortMode.None))
            {
                float3 c = Reground(new float3(sp.Center.x, sp.Center.y, sp.Center.z), ox, oz);
                sp.Center = new Vector3(c.x, c.y, c.z);
            }
            foreach (var pc in UnityEngine.Object.FindObjectsByType<ScenarioPatrolController>(
                         FindObjectsSortMode.None))
            {
                foreach (var unit in pc.Units)
                {
                    if (unit.Waypoints == null) continue;
                    for (int i = 0; i < unit.Waypoints.Length; i++)
                    {
                        var wp = unit.Waypoints[i];
                        float3 g = Reground(new float3(wp.x, wp.y, wp.z), ox, oz);
                        unit.Waypoints[i] = new Vector3(g.x, g.y, g.z);
                    }
                }
            }
            foreach (var lbl in UnityEngine.Object.FindObjectsByType<ArrowTrailShowcaseDriver>(
                         FindObjectsSortMode.None))
                lbl.Recenter(ox, oz);

            foreach (var trial in UnityEngine.Object.FindObjectsByType<ShardrootTrialDriver>(
                         FindObjectsSortMode.None))
                trial.Shift(ox, oz);
            foreach (var gallop in UnityEngine.Object.FindObjectsByType<GallopTestDriver>(
                         FindObjectsSortMode.None))
                gallop.Shift(ox, oz);
            foreach (var bound in UnityEngine.Object.FindObjectsByType<BoundTrialDriver>(
                         FindObjectsSortMode.None))
                bound.Shift(ox, oz);
        }

        /// <summary>
        /// Arrow trail range — the four arrow-tip tiers firing side by side.
        ///
        /// Each lane is a Longbowman of its OWN faction shooting an unkillable
        /// dummy, because the trail is a property of the FIRING FACTION's
        /// research (ArrowTrailTiers.Of) and one faction can only be at one
        /// tier. Four lanes, four factions, four techs granted directly into
        /// FactionResearchState.
        ///
        /// The four shooters share a TEAM so they cannot shoot each other —
        /// four mutually hostile factions standing 14 m apart would spend the
        /// scenario killing the exhibit. The dummies are a fifth faction on the
        /// other team, and each shooter's own dummy is comfortably the nearest
        /// hostile thing to it (16 m, against 21 m to its neighbour's, which is
        /// past the Longbowman's 20 m sight).
        ///
        /// Note there is deliberately no fifth "no research" lane: an
        /// un-upgraded arrow leaves NO trail, so the baseline is the absence
        /// rather than a fifth thing to look at.
        /// </summary>
        /// <summary>
        /// Shardroot trial. Authored around origin (RecenterScenario moves it
        /// onto the player-1 start): the artifact at the centre, King Lexor
        /// and two escort battalions a few metres north of it, his Hall and
        /// Temple of Ridan behind them so BOTH store choices of
        /// Curse_And_Shardroot.md 3.1 are one walk away, and a Red army to
        /// the south. ShardrootTrialDriver sends the Red army at the
        /// artifact after a grace period and feeds fresh Red battalions in
        /// behind it, so every phase of the loop -- claim, carry, drop on
        /// death, hero or enshrine, detonation -- can be reached in one sitting.
        /// </summary>
        private static void SpawnShardrootTrial(EntityManager em)
        {
            // Distances sized for ShardrootTrialFieldSize: the Red army
            // starts 150 m from the artifact, well out of sight of it, so the
            // grace period is a real head start and the march is a real
            // march. The king stands close enough to reach the artifact
            // before Red is even visible.
            const float ArtifactToKing = 12f;
            const float KingToHall = 40f;
            const float RedDistance = 150f;

            FactionColors.SetFactionCulture(Faction.Blue, Cultures.Alanthor);
            FactionColors.SetFactionCulture(Faction.Red, Cultures.Alanthor);

            // The artifact: a persistent pickup carrying ShardrootTag, exactly
            // what TryAward drops at a host well. Found = 1 on the state
            // singleton closes the well path (there are no wells here anyway)
            // and marks it "in play" for everything that reads the state.
            // ShardrootSystem would normally create the singleton, but it
            // only updates while a BorderNodeState exists -- make it here.
            float3 artifactPos = new float3(0f, 0f, 0f);
            artifactPos = TerrainUtility.SnapToTerrain(artifactPos);
            var pickup = ShardrootPickup.Create(em, artifactPos, RitualKind.Purification,
                ShardrootState.ShardrootPower);
            em.AddComponent<ShardrootTag>(pickup);
            TheWaningBorder.Border.ShardrootSystem.MakePersistent(em, pickup);
            var stateEntity = em.CreateEntity(typeof(ShardrootState));
            em.SetComponentData(stateEntity, new ShardrootState
            {
                HostNode = Entity.Null, HostChosen = 1, Found = 1, HolderFaction = Faction.Border,
            });

            // King Lexor and his escort, facing the artifact.
            float3 kingPos = new float3(0f, 0f, ArtifactToKing);
            kingPos = TerrainUtility.SnapToTerrain(kingPos);
            UnitFactory.Create(em, "King Lexor", kingPos, Faction.Blue);
            SpawnBattalion(em, "Alanthor_Swordsman", new float3(-ArmySpacing * 0.6f, 0f, ArtifactToKing + 6f), Faction.Blue);
            SpawnBattalion(em, "Alanthor_Longbowman", new float3(ArmySpacing * 0.6f, 0f, ArtifactToKing + 6f), Faction.Blue);

            // The capital, and the Temple the bearer may stow the artifact in.
            float hallZ = ArtifactToKing + KingToHall;
            BuildingFactory.Create(em, "Fortress", new float3(-16f, 0f, hallZ), Faction.Blue);
            BuildingFactory.Create(em, "TempleOfRidan", new float3(16f, 0f, hallZ), Faction.Blue);

            // The Red army: two lines across the field, holding until the
            // driver releases them.
            float3 redCenter = new float3(0f, 0f, -RedDistance);
            SpawnArmyRow(em, "Alanthor_Swordsman", Faction.Red, 3, redCenter);
            SpawnArmyRow(em, "Alanthor_Crossbowman", Faction.Red, 2, redCenter + new float3(0f, 0f, -RowSpacing));

            var driverGo = new GameObject("ShardrootTrialDriver");
            var driver = driverGo.AddComponent<ShardrootTrialDriver>();
            driver.Configure(artifactPos, redCenter);
            _scenarioFocus = artifactPos;
        }

        /// <summary>
        /// Gallop test (docs/Design/Age_1_Alanthor.md § Galloping). Two lanes
        /// side by side, the same in every way but one: Blue's riders have
        /// Full Gallop researched, Green's do not. Each lane is a squad of
        /// Cataphracts and Outriders at its west end and a Red sword block
        /// standing (Defensive) across the middle, so every pass rides through
        /// it. Blue and Green share a team; Red is the other team.
        /// GallopTestDriver orders the passes, re-forms a Red block when one
        /// is worn down, and logs both lanes.
        /// </summary>
        private static void SpawnGallopTest(EntityManager em)
        {
            const float LaneZ = 22f;
            const float SquadX = -GallopTestDriver.LaneHalfLength;

            EconomyBootstrap.EnsureFactionBanks(3);
            foreach (var f in new[] { Faction.Blue, Faction.Green, Faction.Red })
                FactionColors.SetFactionCulture(f, Cultures.Alanthor);
            Alliances.SetTeam(Faction.Blue, 1);
            Alliances.SetTeam(Faction.Green, 1);
            Alliances.SetTeam(Faction.Red, 2);

            var lanes = new[] { (Faction.Blue, LaneZ), (Faction.Green, -LaneZ) };
            foreach (var (rider, z) in lanes)
            {
                GallopTestDriver.SpawnSquad(em, rider, new float3(SquadX, 0f, z));
                GallopTestDriver.SpawnBlock(em, new float3(0f, 0f, z));
            }

            // Blue only: the research IS the difference between the lanes.
            // Granted after the riders exist, so the research event stamps them
            // exactly as a finished research does in a match.
            var research = FactionResearchState.Instance;
            if (research == null)
                Debug.LogError("[GallopTest] no FactionResearchState — Blue will not gallop.");
            research?.CompleteResearch(Faction.Blue, "WarHorn");
            research?.CompleteResearch(Faction.Blue, "FullGallop");

            var driverGo = new GameObject("GallopTestDriver");
            driverGo.AddComponent<GallopTestDriver>().Configure(LaneZ);
            _scenarioFocus = float3.zero;
        }

        private static void SpawnArrowTrails(EntityManager em)
        {
            // Authored around origin; RecenterScenario moves the whole thing
            // onto the player-1 start afterwards.
            // Sized so all four lanes clear the HUD corners at the default
            // camera height — 42 m of lanes ran the outer two under the
            // objectives panel and the minimap. Each shooter's own dummy stays
            // the NEAREST hostile (13 m, against 16.4 m to its neighbour's),
            // which is what keeps the lanes from crossing; the camera has no
            // public zoom, so the layout is what has to give.
            const float LaneGap = 10f;
            const float Shot = 13f;       // the near row: inside attack range (20)
            // Three rows per lane, at 1x / 2x / 3x the shot, so the trails are
            // seen over a long flight too. The far rows' range is lifted to
            // reach — this is a look-at-the-arrows bench, not a balance test.
            float[] rowDistances = { Shot, Shot * 2f, Shot * 3f };

            var lanes = new (Faction Shooter, string Tech, string Title, string Detail, Color Tint)[]
            {
                (Faction.Blue,   "StoneTippedArrows",
                 "Stone-tipped", "white trail, no hit", new Color(0.80f, 0.80f, 0.78f)),
                (Faction.Red,    "IronTippedArrows",
                 "Iron-tipped", "blue trail, no hit", new Color(0.86f, 0.88f, 0.92f)),
                (Faction.Green,  "VeilstoneTippedArrows",
                 "Veilstone-tipped", "dark-magic tip + hit", new Color(0.45f, 0.72f, 1.00f)),
            };

            // Shooters together, dummies opposite. Alliances.AreHostile is the
            // only valid hostility test (docs/Design/Teams.md), and it reads
            // these teams.
            const byte ShooterTeam = 1;
            const byte DummyTeam = 2;
            const Faction DummyFaction = Faction.Purple;
            for (int i = 0; i < lanes.Length; i++) Alliances.SetTeam(lanes[i].Shooter, ShooterTeam);
            Alliances.SetTeam(DummyFaction, DummyTeam);

            var research = FactionResearchState.Instance;
            if (research == null)
                Debug.LogError("[ArrowTrails] no FactionResearchState — every lane will " +
                               "fire an un-upgraded arrow and leave no trail at all.");

            var labelGo = new GameObject("ArrowTrailLabels");
            var labels = labelGo.AddComponent<ArrowTrailShowcaseDriver>();

            float left = -0.5f * LaneGap * (lanes.Length - 1);

            for (int i = 0; i < lanes.Length; i++)
            {
                var lane = lanes[i];
                float x = left + i * LaneGap;

                // The research IS the scenario: without it every lane looks
                // identical, which is the bug this exists to make visible.
                research?.CompleteResearch(lane.Shooter, lane.Tech);

                float3 target = new float3(x, 0f, Shot * 0.5f);
                target = TerrainUtility.SnapToTerrain(target);

                // The target is a UNIT: hit effects play only on units, and
                // need a body to land on (the old building-tagged dummy had
                // neither, so no hit ever showed).
                var dummy = CreateInvincibleUnitDummy(em, target, DummyFaction);

                float3 nearShooter = default;
                for (int r = 0; r < rowDistances.Length; r++)
                {
                    float3 shooter = new float3(x, 0f, target.z - rowDistances[r]);
                    shooter = TerrainUtility.SnapToTerrain(shooter);
                    if (r == 0) nearShooter = shooter;
                    var bow = UnitFactory.Create(em, "Alanthor_Longbowman", shooter, lane.Shooter);
                    if (bow == Entity.Null) continue;

                    // Plant it and hand it its target outright. Left to
                    // acquire on its own a Longbowman walks to its preferred
                    // range first, and four lanes drifting at slightly
                    // different speeds is exactly what makes trails hard to
                    // compare. (An ordered target is chased even on Hold; the
                    // fixed-mount flag keeps the lane shooter planted.)
                    PlantStationary(em, bow);
                    if (em.HasComponent<Target>(bow))
                        em.SetComponentData(bow, new Target { Value = dummy });
                    // Far rows: reach their own lane's target.
                    if (em.HasComponent<ArcherState>(bow))
                    {
                        var a = em.GetComponentData<ArcherState>(bow);
                        a.MaxRange = math.max(a.MaxRange, rowDistances[r] + 5f);
                        em.SetComponentData(bow, a);
                    }
                }

                labels.AddLane(
                    new Vector3(x, nearShooter.y + 3.5f, nearShooter.z - 3f),
                    lane.Title, lane.Detail, lane.Tint);
            }

            Debug.Log("[ArrowTrails] 4 lanes: Stone / Iron / Veilstone / Shard, shooters at " +
                      "1x / 2x / 3x the shot. Hits show on the Veilstone and Shard lanes only — " +
                      "Stone and Iron arrows have no hit effect by design.");
        }

        /// <summary>
        /// The unit sandbox spawns NOTHING. The board is whatever the user
        /// clicks onto the ground, which is the entire point: every other
        /// scenario is a hardcoded layout in this file, so trying a new matchup
        /// meant editing C# and recompiling.
        ///
        /// All this does is aim the camera at player 1's start (flat, usable
        /// ground) and mount SandboxPanel, which owns the palette, the
        /// live SO resync and the result readout.
        /// </summary>
        /// <summary>
        /// A mixed army walked around an octagon by FORMATION move orders — one
        /// order per leg, never re-issued mid-leg.
        ///
        /// 9 Spearmen and 6 Archers, which is the case a homogeneous squad
        /// cannot test: the melee and the bows form SEPARATE BLOCKS with a gap
        /// between them (5 + 4 in front, 3 + 3 behind), so the test now covers
        /// per-type block sizing and the gap surviving eight 45-degree turns —
        /// not just whether nine identical units hold a square.
        ///
        /// The army spawns in the shape the first order will ask for, so leg 1
        /// is the strictest case in the test: a correct formation ordered to
        /// move should need ZERO correction. Anything that twitches on the
        /// first order is a layout or assignment fault, before travel is even
        /// involved.
        /// </summary>
        private static void SpawnFormationOctagon(EntityManager em)
        {
            // Matches FormationMoveCommandHelper so the starting block is
            // exactly the formation the orders will ask for.
            const float Spacing = FormationMoveCommandHelper.Spacing;

            var driverGo = new UnityEngine.GameObject("FormationOctagonDriver");
            var driver = driverGo.AddComponent<FormationOctagonDriver>();
            float3 origin = _scenarioFocus;
            driver.Centre = new UnityEngine.Vector3(origin.x, 0f, origin.z);
            var corner = driver.Corner(0);

            // ── The army, spawned FROM THE FORMATION'S OWN LAYOUT. ──
            //
            // This used to hand-mirror the block stack, the type gap and the
            // centring so the army started in the shape the first order would
            // ask for. That was a second copy of arithmetic that has changed
            // four times, and per-rank spacing would have made it a third.
            // Asking the formation where it wants everyone cannot drift.
            //
            // It matters more than tidiness: a spawn that disagrees with the
            // layout by more than the pose-fit tolerance makes the very first
            // order SNAP instead of continue, and the test then measures the
            // army recovering from a bad spawn rather than holding its shape.
            //
            // No cavalry here — the cataphracts are picked up on the course.
            var census = new int[FormationMoveCommandHelper.RankCount];
            census[FormationMoveCommandHelper.RankHero]    = 1;   // King Lexor
            census[FormationMoveCommandHelper.RankMelee]   = 9;   // 5 + 4
            census[FormationMoveCommandHelper.RankRanged]  = 6;   // 3 + 3
            census[FormationMoveCommandHelper.RankSupport] = 2;   // healers
            census[FormationMoveCommandHelper.RankSiege]   = 2;   // engines, double spacing

            FormationMoveCommandHelper.BuildLayout(census, driver.Shape,
                out var slots, out var groupCounts, out var groupRank);

            // FACE THE FIRST LEG. Laid out axis-aligned, the army stood facing
            // +Z while leg 0 travels corner 0 -> corner 1, which is 45 degrees
            // away — so the rear ranks began nearest the destination and the
            // formation started every run inside-out.
            var next = driver.Corner(1);
            float3 fwd = math.normalizesafe(
                new float3(next.x - corner.x, 0f, next.z - corner.z),
                new float3(0f, 0f, 1f));
            float3 side = math.cross(new float3(0f, 1f, 0f), fwd);

            int slotIdx = 0;
            for (int gi = 0; gi < groupCounts.Count; gi++)
            {
                string id = UnitIdForRank(groupRank[gi]);
                for (int k = 0; k < groupCounts[gi]; k++, slotIdx++)
                {
                    var sl = slots[slotIdx];
                    float3 pos = new float3(corner.x, 0f, corner.z)
                        + side * sl.x + fwd * sl.y;
                    pos = TerrainUtility.SnapToTerrain(pos);

                    if (string.IsNullOrEmpty(id)) continue;
                    var e = UnitFactory.Create(em, id, pos, Faction.Blue);
                    if (e != Entity.Null) driver.Units.Add(e);
                }
            }

            // ── Two idle cataphracts posted at each corner ahead. ──
            //
            // Corner 0 is where the army stands, so it gets none: the first leg
            // marches with infantry alone, and the army picks up a pair at
            // every corner it reaches. Two knights ride in front; from four on,
            // a quarter peels off to cover each flank (see the cavalry split in
            // FormationMoveCommandHelper). Seven pairs around the course, so
            // the army finishes the loop 14 knights heavier than it started.
            for (int i = 1; i < 8; i++)
            {
                var post = driver.Corner(i);
                var toNext = driver.Corner(i + 1) - post;
                float3 lane = math.normalizesafe(
                    new float3(toNext.x, 0f, toNext.z), new float3(0f, 0f, 1f));
                float3 across = math.cross(new float3(0f, 1f, 0f), lane);

                for (int k = 0; k < 2; k++)
                {
                    // Stand them clear of the corner itself, so the army is not
                    // trying to walk through the units it is absorbing.
                    float3 pos = new float3(post.x, 0f, post.z)
                        + across * ((k - 0.5f) * Spacing * 2f)
                        + lane * (Spacing * 2f);
                    pos = TerrainUtility.SnapToTerrain(pos);

                    var e = UnitFactory.Create(em, "Alanthor_Cataphract", pos, Faction.Blue);
                    if (e != Entity.Null) driver.Reinforcements.Add(e);
                }
            }

            TWBLog.Log($"[ScenarioSetup] FormationOctagon: {driver.Units.Count} units " +
                       $"(1 hero, 9 melee 5+4, 6 ranged 3+3, 2 healers, 2 siege), " +
                       $"{driver.Reinforcements.Count} cataphracts posted around the " +
                       $"course, radius {driver.Radius} m. F2 shows the leader + slots.");
        }

        /// <summary>What to spawn for each formation rank in the octagon test.
        /// Cavalry is absent on purpose — it joins from the course.</summary>
        private static string UnitIdForRank(int rank)
        {
            if (rank == FormationMoveCommandHelper.RankHero)    return "KingLexor";
            if (rank == FormationMoveCommandHelper.RankMelee)   return "Spearman";
            if (rank == FormationMoveCommandHelper.RankRanged)  return "Alanthor_Archer";
            if (rank == FormationMoveCommandHelper.RankSupport) return "Litharch";
            if (rank == FormationMoveCommandHelper.RankSiege)   return "Alanthor_Catapult";
            return null;
        }

        private static void SpawnSandbox()
        {
            // No _scenarioFocus here: the shared re-center below already points
            // the camera at the player-1 start, and with an empty board its
            // RecenterScenario pass has nothing to shift.
            var go = new UnityEngine.GameObject("SandboxPanel");
            go.AddComponent<TheWaningBorder.UI.Ingame.SandboxPanel>();
        }

        /// <summary>Offset an XZ position and re-snap its Y to terrain height.</summary>
        private static float3 Reground(float3 p, float ox, float oz)
        {
            p.x += ox;
            p.z += oz;
            return TerrainUtility.SnapToTerrain(p);
        }

        // ── Shared recipes ─────────────────────────────────────────────
        // Each of these was pasted into two to four scenarios (and the
        // scenario drivers) before it had a name.

        /// <summary>Units of <paramref name="faction"/> on the board.</summary>
        internal static int CountUnits(EntityManager em, Faction faction)
        {
            var q = QC_UnitTagFactionTag.Get(em, QT_UnitTagFactionTag);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            int n = 0;
            for (int i = 0; i < facs.Length; i++) if (facs[i].Value == faction) n++;
            return n;
        }

        /// <summary>
        /// Keep the unit where it stands AND shooting whatever comes into
        /// reach: Hold alone is passive (docs/Design/Stances.md §1), the
        /// fixed-mount flag is what fires.
        /// </summary>
        internal static void PlantStationary(EntityManager em, Entity e)
        {
            TransientState.SetFlag<HoldPositionTag>(em, e);
            if (!em.HasComponent<StationaryAutoFire>(e))
                em.AddComponent<StationaryAutoFire>(e);
        }

        /// <summary>A billion HP: cannot die in any practical session. Not
        /// Invulnerable — that skips the hit path, and the hit is often the
        /// point.</summary>
        internal static void MakeImmortal(EntityManager em, Entity e)
        {
            if (em.HasComponent<Health>(e))
                em.SetComponentData(e, new Health { Value = 1_000_000_000, Max = 1_000_000_000 });
        }

        /// <summary>Strip Target so the targeting / combat systems' queries
        /// cannot match the unit: it never seeks or engages, it just walks or
        /// idles.</summary>
        internal static void StripTarget(EntityManager em, Entity e)
        {
            if (em.HasComponent<Target>(e))
                em.RemoveComponent<Target>(e);
        }

        /// <summary>Send a unit somewhere, adding DesiredDestination when its
        /// factory did not pre-allocate one — otherwise it spawns and stands
        /// still.</summary>
        internal static void SetDestination(EntityManager em, Entity e, float3 position)
        {
            var dest = new DesiredDestination { Position = position, Has = 1 };
            if (em.HasComponent<DesiredDestination>(e))
                em.SetComponentData(e, dest);
            else
                em.AddComponentData(e, dest);
        }

        /// <summary>Stamp a capital's culture: the completed-culture read
        /// (CultureConfig.GetCompletedCulture) resolves off the Hall's
        /// FactionProgress.</summary>
        internal static void StampCulture(EntityManager em, Entity hall, byte culture)
        {
            if (em.HasComponent<FactionTag>(hall))
                CultureConfig.RecordCulture(em, em.GetComponentData<FactionTag>(hall).Value, culture);
            if (em.HasComponent<FactionProgress>(hall))
                em.SetComponentData(hall, new FactionProgress { Culture = culture });
            else
                em.AddComponentData(hall, new FactionProgress { Culture = culture });
        }
    }
}
