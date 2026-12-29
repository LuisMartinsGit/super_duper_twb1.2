// GameSettings.cs
// Global game configuration and state
// Place in: Assets/GameSystems/Core/Settings/GameSettings.cs

using System.Collections.Generic;

// ==================== Enums ====================

public enum TutorialMissionId : byte
{
    None,
    Basic,
    Advanced,
}

public enum GameMode
{
    FreeForAll,
    SoloVsBorder,
    Sandbox,
    Scenario,
    PathfindingTest
}

/// <summary>
/// Applies the player's game-speed preference to the running simulation.
///
/// Time.timeScale is the right lever: it scales Unity's delta time, which
/// drives BOTH the MonoBehaviour layer and the ECS SimulationSystemGroup, so
/// movement, attack cooldowns, training, construction and income all slow
/// together. Nothing has to be re-authored and nothing drifts out of
/// proportion with anything else.
///
/// FORCED TO 1.0 IN MULTIPLAYER. Lockstep peers have to step the simulation at
/// the same rate or they diverge immediately, and a per-player speed slider is
/// the fastest possible desync. Single-player and scenarios only.
/// </summary>
public static class GameSpeedControl
{
    /// <summary>Speed actually in force this session.</summary>
    public static float Current { get; private set; } = 1f;

    /// <summary>Push the stored preference into the engine. Safe to call
    /// repeatedly — every place that resets timeScale should call this instead
    /// of assigning 1f, or the preference silently reverts on pause, victory
    /// or a scene load.</summary>
    public static void Apply()
    {
        float s = GameSettings.IsMultiplayer ? 1f : TheWaningBorder.Core.Config.PlayerProfile.GameSpeed;
        Current = s;
        UnityEngine.Time.timeScale = s;
    }
}

public enum ScenarioType
{
    LargeMelee = 0,
    LargeRanged = 1,
    LargeMixed = 2,
    HealerTest = 3,
    FourWayCultures = 4,
    FullArmy = 5,
    WallSiege = 6,
    SectShowcase = 7,
    BuildingShowcase = 8,
    BorderCombatTest = 9,
    PatrolDefense = 10,
    AlanthorVsBorder = 11,

    // 12..18 were the task-112 nav-stack milestone scenarios (Phase1..Phase7
    // Test). The milestones are finished and the scenarios were deleted; the
    // indices stay retired so a future scenario cannot silently inherit a
    // saved lobby value that meant something else.
    // Wall-climb / rampart garrison test: a sealed wall enclosure with
    // climb-hub stairs; units ordered inside must use the stairs + rampart.
    WallClimbTest = 19,

    // Longbowman animation showcase: one idle, one patrolling, two shooting an
    // invincible target from different ranges, and a 5 s spawner feeding an
    // immortal attacking enemy (each spawn walks in and dies). Lets the
    // idle/run/shoot/death clips be reviewed live the way gameplay drives them.
    LongbowmanShowcase = 20,

    // Longbowman line battle: two teams of 30 Longbowmen (each split into two
    // 3x5 blocks) facing off across the player-1 start, trading volleys.
    LongbowmanBattle = 21,

    // Building-damage shader test: a row of Alanthor buildings that lose 5% HP
    // per second, so the progressive soot/cracks/missing-pieces damage shader
    // and the death collapse can be reviewed live.
    BuildingDamageTest = 22,

    // Building-damage showcase: a grid of buildings across all cultures
    // (generic / Runai / Feraldis / Alanthor) that all lose 5% HP per second,
    // exercising the damage shader + collapse across many building meshes.
    BuildingDamageShowcase = 23,

    // Guild defense test: a fully-upgraded Alanthor "Guild" (Gatherer's Hut at
    // L3 with the full Survey + reinforcement research) pre-damaged below full
    // HP, swarmed by a Red group. Exercises the Guild's low-HP Stop cast
    // (Shard Pylons), auto-repair, and the Slow/Stop cast VFX.
    GuildDefenseTest = 24,

    // Spell VFX showcase: a flat, textureless plane on which every authored
    // spell (12 sect god powers + Guild Slow/Stop + hero abilities) is laid out
    // in a labelled grid and repeat-cast, so the effect + ground-circle VFX and
    // their colours can be reviewed live. Driven by the Spell prefabs under
    // Resources/Spells.
    SpellShowcase = 25,

    // Hut evolution showcase: one Gatherer's Hut self-constructs with NO
    // workers over 5 s (numbered Lv0 rise), then every 3 s plays the upgrade
    // transition to the next Alanthor level: Lv1 -> Lv2 -> Lv3. Reviews the
    // multi-variant prefab pipeline (BuildingVariantVisual) end to end.
    HutEvolution = 26,

    // Unit sandbox: an empty flat scenario with no starting units, no AI and
    // no victory check. SandboxPanel drives it -- pick a unit, click the
    // ground to place it, and edit its UnitDefSO in the Inspector while the
    // game runs. Placement is recorded so "Respawn all" can rebuild the whole
    // board from the current SOs (the only way to pick up per-unit state that
    // a live resync cannot reach -- attack range, aim time, projectile).
    Sandbox = 27,

    // Formation octagon: nine Spearmen in a 3x3 walked around an eight-corner
    // loop by real FORMATION move orders, one per leg. Each leg turns the
    // squad 45 degrees, which is what makes it a formation test rather than a
    // movement test -- every formation bug found so far was direction
    // dependent and invisible in a straight line. Watch with F2.
    FormationOctagon = 28,

    // Arrow trail range: four Longbowmen, each belonging to a faction that has
    // researched a DIFFERENT arrow-tip tech, shooting four unkillable targets
    // down four parallel lanes. The four trails run side by side so the ladder
    // (faint grey -> grey -> blue emissive -> golden emissive) can be compared
    // in one screenshot. See docs/Design/Combat_Pacing.md, "Arrow tips are
    // visible in flight".
    ArrowTrails = 29,

    // Shardroot trial: King Lexor (Blue) with a small escort, his Hall and
    // Temple of Ridan behind him, and the SHARDROOT lying on the ground in
    // front, dropped and unclaimed. A Red army waits across the field and
    // marches on the artifact after a grace period, with fresh Red waves
    // behind it. Exercises the whole artifact loop of
    // docs/Design/Curse_And_Shardroot.md 3.1 -- attunement pickup, the
    // minimap beacon, carrier death and re-drop, the Hall choice (Shardbound
    // Hero) versus the Temple choice (enshrine), and the detonation.
    ShardrootTrial = 30,
    // Wall drawing test: an Alanthor Age 1 Hall with three workers on open
    // flat ground and a full bank, so the drawn-wall tool (press, drag,
    // curvature limit, backtrack, release) can be exercised without a match
    // around it. docs/Design/Age_1_Alanthor.md § Drawing walls.
    WallDrawing = 31,

    // Garrison / Archery Range ladder (2026-11-01): one Alanthor faction's
    // Barracks (the Garrison) at L1 | L2 | L3 over its Archery Range at
    // L1 | L2 | L3, same 8 x 8 m footprint, under the green build grid --
    // the two ladders' scale and facing compared cell for cell.
    GarrisonRangeLadder = 32,

    // Gallop test (2026-11-07): two lanes, each a cavalry squad riding back
    // and forth through a Red sword block. Blue has researched Full Gallop and
    // gallops; Green has not and is the control. GallopTestDriver orders the
    // passes and logs both lanes. docs/Design/Age_1_Alanthor.md § Galloping.
    GallopTest = 33,

    // The Bound Trial (2026-12-19): three Barrow Reavers, a Great Forge, blood
    // on the ground and Red waves. docs/Design/Feraldis_The_Bound.md.
    BoundTrial = 34,

    // Great Unit Stand (2026-12-20): twelve Feraldis great units, each bonded
    // to its own ritual building at the top rank of a path, and 100 Thralls,
    // against a full-population Alanthor army that marches on them. Both
    // sides hold every research and building level of their culture.
    // docs/Design/Age_1_Feraldis.md, amendment 2026-12-20.
    GreatUnitStand = 35,
}

/// <summary>
/// task-112 M7 -- determinism replay mode controlling
/// <c>DeterminismReplaySystem</c>. <c>Off</c> = no recording, no
/// comparison. <c>Record</c> = append every sim tick's unit positions
/// to the replay log. <c>Replay</c> = compare each tick's positions
/// against the previously recorded snapshot; assert byte-identical OR
/// log the first divergence and stop the sim (editor only).
/// </summary>
public enum NavReplayMode : byte
{
    Off = 0,
    Record = 1,
    Replay = 2,
}

/// <summary>
/// task-112 M7 (S11) -- debug visualization toggle. Selects which nav
/// data layer <c>NavDebugDrawSystem</c> renders in the Editor scene
/// view. Editor-only; the system is <c>#if UNITY_EDITOR</c>-guarded so
/// the toggle is also a no-op in player builds.
/// </summary>
public enum NavDebugVisualization : byte
{
    None = 0,
    CostField = 1,
    PortalGraph = 2,
    FlowVectors = 3,
    AbstractAStarPath = 4,
    All = 5,
}

public enum SpawnLayout
{
    Circle,          // Evenly spaced around a ring
    TwoSides,        // Players split across two sides
    TwoEachSide8,     // 2 players per side (up to 8 total)
}

public enum TwoSidesPreset
{
    LeftRight,   // LR
    UpDown,      // UD
    LeftUp,      // LU (adjacent)
    LeftDown,    // LD
    RightUp,     // RU
    RightDown    // RD
}

public enum NetworkRole
{
    None,       // Single-player mode
    Server,     // Hosting multiplayer game
    Client      // Joined multiplayer game
}

/// <summary>
/// Skirmish lobby starting-age option. Pre-promotes every faction to the
/// chosen age before play begins. All variants past Age0 force the
/// Alanthor culture so the player has a clean demo loadout. See
/// <see cref="GameSettings.StartAge"/> and <c>StartAgePromoter</c>.
/// </summary>
/// <summary>
/// Lobby starting-resources level, index-parallel with
/// LobbyOptions.ResourceNames. The amounts per level (supplies, iron,
/// veilstone, religion points) are EconomyBootstrap.asset.
/// </summary>
public enum StartingResourcesLevel : byte
{
    Low = 0,
    Normal = 1,
    High = 2,
    Max = 3,
}

/// <summary>
/// Lobby start-age selector. The value is the starting capital level (capped
/// at the building ladder's top, L3), and the era runs one ahead of it:
///   Age0 → no promotion   Age1 → Era 2   Age2 → Era 3   Age3 → Era 4
///   Age4 → Era 5 (the Fortress stays at L3).
/// </summary>
public enum SkirmishStartAge : byte
{
    Age0 = 0,
    Age1 = 1,
    Age2 = 2,
    Age3 = 3,
    Age4 = 4,
}

// ==================== Game Settings ====================

/// <summary>
/// Static configuration for game sessions.
/// Set before starting a match from lobby/menu systems.
/// </summary>
public static class GameSettings
{
    // ==================== Player Settings ====================

    /// <summary>Total number of players (human + AI) in the match.</summary>
    public static int TotalPlayers = 2;

    /// <summary>Current game mode.</summary>
    public static GameMode Mode = GameMode.FreeForAll;

    /// <summary>Active scenario (only used when Mode == Scenario).</summary>
    public static ScenarioType ActiveScenario = ScenarioType.LargeMelee;

    /// <summary>Whether the local player is observing (no units, no commands, full visibility).</summary>
    public static bool IsObserver = false;

    /// <summary>
    /// Observer perspective: the faction whose HUD and fog the observer is
    /// currently viewing. Written every frame by SelectionSystem from the
    /// selected asset's owner; null = nothing selected = see everything.
    /// Meaningless outside observer mode — read ViewFaction instead.
    /// </summary>
    public static Faction? ObserverViewFaction = null;

    /// <summary>
    /// The faction whose perspective the local VIEW renders (fog overlay,
    /// entity culling, minimap, resource bar). Normal play: always the
    /// local player. Observer: the selected asset's owner, or null for
    /// full reveal.
    /// </summary>
    public static Faction? ViewFaction => IsSpectating ? ObserverViewFaction : LocalPlayerFaction;

    /// <summary>ViewFaction with the local player as fallback, for readers
    /// that need a concrete faction.</summary>
    public static Faction ViewFactionOrLocal => ViewFaction ?? LocalPlayerFaction;

    /// <summary>
    /// Tutorial run: an ordinary match on the shipped map with the coach
    /// overlay (TutorialDirector) walking the player through Age 0.
    ///
    /// Every other launch path clears this — it is static state that would
    /// otherwise survive "quit to menu, start a skirmish" and leave the coach
    /// running over a normal game.
    /// </summary>
    public static bool TutorialActive = false;

    /// <summary>Which scripted tutorial mission this match is
    /// (docs/Design/Tutorial_Missions.md). Read through
    /// <see cref="TutorialMissionActive"/>: every launch path that clears
    /// TutorialActive thereby clears the mission too.</summary>
    public static TutorialMissionId TutorialMission = TutorialMissionId.None;

    /// <summary>True in any scripted mission: the curse does only what the mission
    /// tells it.</summary>
    public static bool TutorialMissionActive => TutorialActive && TutorialMission != TutorialMissionId.None;

    /// <summary>The Basic mission: one faction, no normal spawns, no AI, no
    /// elimination, no religion.</summary>
    public static bool TutorialBasicActive => TutorialActive && TutorialMission == TutorialMissionId.Basic;

    /// <summary>The Alanthor mission: the normal bases and a real rival AI, with the
    /// real victory check from its last stage.</summary>
    public static bool TutorialAdvancedActive => TutorialActive && TutorialMission == TutorialMissionId.Advanced;

    /// <summary>Test harness: AI factions (bit = Faction) that build and defend but never
    /// attack, a stand-in for a new player (-twbFactionPassive).</summary>
    public static uint PassiveAIMask = 0u;

    /// <summary>Builds and defends but never attacks: the test harness's stand-in, or a
    /// lobby slot set to Beginner (Game_AI.md § 2). The slot lives through a replay's header.</summary>
    public static bool IsPassiveAI(Faction faction)
    {
        if ((PassiveAIMask >> (int)faction & 1u) != 0u) return true;
        var slots = TheWaningBorder.Core.Config.LobbyConfig.Slots;
        int i = (int)faction;
        return slots != null && i >= 0 && i < slots.Length && slots[i] != null
               && slots[i].Type == TheWaningBorder.Core.Config.SlotType.AI
               && slots[i].AIDifficulty == TheWaningBorder.Core.Config.LobbyAIDifficulty.Beginner;
    }

    /// <summary>Test harness only (-twbNoCurse): the match raises no curse node,
    /// the control arm for measuring what the curse does to a match.</summary>
    public static bool NoCurseForTest;

    /// <summary>
    /// Convenience: true when current mode is Sandbox.
    ///
    /// The unit sandbox runs through the SCENARIO path (it needs a scene, a
    /// menu entry, terrain and camera focus, all of which Scenario already
    /// wires) but wants the three things GameMode.Sandbox already switches
    /// off: AI opponents (GameBootstrap.InitializeAI), the victory check
    /// (VictoryConditionSystem) and the 2-player lobby minimum. Folding the
    /// scenario into this one property turns all three off at once instead of
    /// adding a ScenarioType test at each site.
    /// </summary>
    public static bool IsSandbox =>
        Mode == GameMode.Sandbox ||
        (Mode == GameMode.Scenario && ActiveScenario == ScenarioType.Sandbox);

    // ==================== Spawn Settings ====================

    /// <summary>Minimum distance from map edge for spawns.</summary>
    public static int SpawnEdgeBufferMin = 30;

    /// <summary>Maximum distance from map edge for spawns.</summary>
    public static int SpawnEdgeBufferMax = 60;

    /// <summary>Minimum separation between player spawns.</summary>
    public static int SpawnMinSeparation = 100;

    /// <summary>Layout pattern for player spawns.</summary>
    public static SpawnLayout SpawnLayout = SpawnLayout.Circle;

    /// <summary>Preset for TwoSides spawn layout.</summary>
    public static TwoSidesPreset TwoSides = TwoSidesPreset.LeftRight;

    /// <summary>Seed for reproducible spawn randomness.</summary>
    public static int SpawnSeed = 1234567;

    // ==================== Economy Settings ====================

    /// <summary>
    /// The lobby's starting-resources level (2026-10-16: was a NORMAL / MAX
    /// bool). The bank and religion points each level starts with are data,
    /// on EconomyBootstrap.asset (GameData/Bootstrap/Economy/).
    /// </summary>
    public static StartingResourcesLevel StartingResources = StartingResourcesLevel.Normal;

    /// <summary>The old bool, kept for the scenario, tutorial, headless and
    /// probe call sites: true is MAX, false is NORMAL.</summary>
    public static bool MaxStartingResources
    {
        get => StartingResources == StartingResourcesLevel.Max;
        set => StartingResources = value ? StartingResourcesLevel.Max : StartingResourcesLevel.Normal;
    }

    /// <summary>
    /// Skirmish start-age dropdown. Lets the lobby pre-promote every faction
    /// to a chosen age before play starts, so the player can demo mid-game
    /// strategy without grinding through the early build order each time.
    ///
    ///   Age0  — current default: bare Shelter + workers, no age-up applied.
    ///   Age1  — Alanthor L1: Fortress L1, Temple of Ridan, the culture's
    ///           landmark placed nearby. +200 supplies +50 iron pre-stocked.
    ///   Age2  — Alanthor L2: Fortress L2, Temple, the landmark.
    ///           +500 supplies +150 iron +50 veilstone.
    ///   Age3  — L3: Fortress L3, Temple, the landmark.
    ///           +1000 supplies +300 iron +160 veilstone.
    ///   Age4  — Era 5 (the Fortress stays at L3, the ladder's top), with
    ///           a larger stock for late-game tests.
    ///
    /// All slots (human + AI) get the same age — clean demo setup. The AI's
    /// SimpleAISystem build-order step pointer is advanced past the end so
    /// every AI starts in the post-build maintenance loop immediately.
    /// </summary>
    public static SkirmishStartAge StartAge = SkirmishStartAge.Age0;

    /// <summary>
    /// Culture every faction is promoted into when <see cref="StartAge"/> is
    /// above Age0. Defaults to Alanthor, which is what the start-age feature
    /// hardcoded before this was configurable — so existing presets behave
    /// exactly as they did.
    ///
    /// Cultures.None is treated as Alanthor by the promoter: a promoted
    /// faction must have SOME culture, or it sits at a raised era with none of
    /// the buildings or units that era implies.
    /// </summary>
    public static byte StartCulture = Cultures.Alanthor;

    /// <summary>
    /// START WITH CULTURE (lobby, 2026-10-14): when true, StartAgePromoter
    /// promotes each faction into <see cref="FactionStartCulture"/>[faction]
    /// instead of <see cref="StartCulture"/>, and leaves a faction whose entry
    /// is Cultures.None (OPEN) in Age 0.
    /// </summary>
    public static bool PerFactionStartCulture;
    public static byte[] FactionStartCulture = new byte[8];

    /// <summary>Does this faction start the match already promoted?</summary>
    public static bool StartsPromoted(Faction f)
    {
        if (StartAge == SkirmishStartAge.Age0) return false;
        if (!PerFactionStartCulture) return true;
        int i = (int)f;
        return i >= 0 && i < FactionStartCulture.Length && FactionStartCulture[i] != Cultures.None;
    }

    // ==================== HUD ====================
    // The CEF-backed web HUD (HudWebController + HudBridge + UseWebHud flag)
    // was REMOVED entirely 2026-07-16 (user request). The UI Toolkit stack
    // (GameplayUIController + regions + modals) is the in-game HUD.

    // ==================== Selection Settings ====================

    /// <summary>
    /// What a mixed drag-rectangle keeps.
    ///
    /// Replaces the old SmartMilitaryDrag bool, which could only express
    /// "military wins" or "keep everything" — there was no way to ask for the
    /// workers, which is the other half of the same problem. Holding Ctrl or
    /// Alt still overrides whatever is set here and takes the lot.
    /// </summary>
    public static DragSelectionPriority DragPriority = DragSelectionPriority.Military;

    /// <summary>Whose floating health bars are drawn without being asked for.
    /// Hovering still shows one in every mode except None, and a SELECTED unit
    /// always shows one.</summary>
    public static HealthBarMode HealthBars = HealthBarMode.Smart;

    // ==================== Visual Settings ====================

    /// <summary>The player's Ink Outlines choice (Settings > Visuals). Null
    /// until they make one, and then PencilOutline.asset's own switch decides.</summary>
    public static bool? InkOutlines = null;

    /// <summary>The player's Mist and Weather Effects choices (Settings >
    /// Visuals). Null until they make one, and then GroundMist.asset's and
    /// AirDrift.asset's own switches decide. Only what is seen: neither is
    /// ever read by the simulation.</summary>
    public static bool? Mist = null;
    public static bool? WeatherEffects = null;

    /// <summary>In-match HUD size multiplier (Settings > Gameplay > HUD
    /// Scale). Pushed from PlayerProfile at boot; read by HudCanvas when a
    /// HUD canvas is built.</summary>
    public static float HudScale = 1.1f;

    // ==================== Map Settings ====================

    /// <summary>
    /// Scene name of the map to load when the lobby starts a match. Must
    /// match an entry in <see cref="TheWaningBorder.Core.Maps.MapRegistry"/>
    /// AND be present in File → Build Settings → Scenes in Build. Defaults to
    /// the registry's default (only) hand-authored map.
    /// </summary>
    /// <remarks>
    /// LAZY ON PURPOSE (2026-09-08). This was a static field initializer
    /// reading MapRegistry.Default, which calls
    /// SceneManager.sceneCountInBuildSettings — a Unity API that THROWS when
    /// the static constructor happens to be triggered from inside a
    /// MonoBehaviour constructor or field initializer during scene
    /// deserialization. Because .NET caches a failed type initializer for the
    /// life of the domain, that single throw killed GameSettings outright and
    /// took every reader of it down with it.
    ///
    /// Resolving on first GET moves the call to whoever actually asks for a
    /// map name, which is always ordinary game code on the main thread. Any
    /// assignment before the first read wins outright and the registry is
    /// never consulted at all.
    /// </remarks>
    public static string SelectedMapScene
    {
        get
        {
            if (string.IsNullOrEmpty(_selectedMapScene))
                _selectedMapScene = TheWaningBorder.Core.Maps.MapRegistry.Default.SceneName;
            return _selectedMapScene;
        }
        set => _selectedMapScene = value;
    }

    private static string _selectedMapScene;

    /// <summary>Half the map size (total map = 2 * MapHalfSize).</summary>
    public static int MapHalfSize = 125;

    /// <summary>
    /// Whether fog of war is enabled. ON by default (directive 2026-07-05) —
    /// the skirmish/multiplayer lobbies expose a toggle initialised from
    /// this; test scenarios and the pathfinding test explicitly turn it off.
    /// NOTE: the AI's entire intel layer (IntelSystem sightings, target
    /// scoring, FindClosestEnemyOf) keys its honesty off the
    /// FogOfWarManager — with fog disabled the manager doesn't exist and
    /// the AI legitimately sees everything, same as the human does.
    /// </summary>
    public static bool FogOfWarEnabled = true;

    /// <summary>Whether the The Border faction spawns on this map.</summary>
    public static bool BorderEnabled = true;

    /// <summary>
    /// Flat test map for AI/pathfinding work: skips noise heightmap, terrain
    /// trees, ObstacleBootstrap (forests + rocks), and BorderNodeBootstrap.
    /// Result: flat ground at <c>spawnTargetHeight</c>, only Halls and iron
    /// deposits, water plane hidden below the terrain. Toggle off when you
    /// want production-style maps with hills and forests back.
    /// </summary>
    // Default OFF — production maps need hills, forests, iron-deposit slope
    // checks, and the rest of the world-clutter pipeline. Toggle on only
    // when isolating AI / pathfinding tests from terrain noise.
    public static bool FlatTestMap = false;

    // ==================== Pathfinding Settings ====================

    /// <summary>Cell size for the passability grid (world units per cell). 1 = 1m resolution.</summary>
    public static float PathfindingCellSize = 1f;

    // Flow-field / A* toggles removed in PR3 — navmesh is the only path
    // source. PassabilityGrid stays for non-pathing queries (territorial
    // enclosures, spawn placement, building placement validation).

    // ==================== Navigation Stack (task-112 M7) ====================

    /// <summary>
    /// task-112 M7 -- replay mode for <c>DeterminismReplaySystem</c>.
    /// Defaults to <see cref="NavReplayMode.Off"/>; the Phase7Test
    /// scenario flips it to <see cref="NavReplayMode.Record"/> /
    /// <see cref="NavReplayMode.Replay"/> as appropriate.
    /// </summary>
    public static NavReplayMode NavReplayMode = NavReplayMode.Off;

    /// <summary>
    /// task-112 M7 -- debug visualization mode for
    /// <c>NavDebugDrawSystem</c>. Editor-only; ignored in player builds.
    /// </summary>
    // Temporarily set to CostField so the tester can see which cells the
    // CostFieldStampSystem is actually marking impassable. Flip back to
    // .None once buildings/obstacles are verified to stamp correctly.
    public static NavDebugVisualization NavDebugVisualization = NavDebugVisualization.CostField;

    // ==================== Multiplayer Settings ====================

    /// <summary>Whether the current game is a multiplayer session.</summary>
    public static bool IsMultiplayer = false;

    /// <summary>
    /// TRUE deterministic lockstep: the ECS SimulationSystemGroup is driven at a
    /// FIXED timestep, exactly once per lockstep tick, instead of free-running on
    /// the render frame rate.
    ///
    /// This is not a tuning option — it is the difference between two players
    /// sharing a match and two players running separate games that happen to
    /// share a lobby. With it off, only COMMANDS are synchronised; every outcome
    /// (combat resolution, mining, construction, training) advances on each
    /// peer's own frame clock and the worlds fork within a minute or two.
    ///
    /// Default ON. It is only consulted in multiplayer — single-player keeps its
    /// per-frame simulation either way — and every multiplayer entry point sets
    /// it explicitly so a stale value from a previous session can never decide
    /// it. docs/Multiplayer_LAN_Readiness.md
    /// </summary>
    public static bool DeterministicLockstep = true;

    /// <summary>
    /// True when THIS peer should run AI brains.
    ///
    /// In multiplayer the AI is simulated on the HOST ONLY and its orders reach
    /// everyone else through the lockstep command stream. A client that also ran
    /// its own brains would apply every AI decision twice — once from its local
    /// brain (CommandSource.AI does not queue on a client, so it executes
    /// directly) and once from the host's replicated command — while the two
    /// brains' RNG streams forked on the first differing call.
    ///
    /// Every AI system's OnUpdate must open with this test.
    /// docs/Multiplayer_LAN_Readiness.md
    /// </summary>
    public static bool ShouldRunAIBrains() => !WatchingReplay && (!IsMultiplayer || IsHost());

    // ==================== Lockstep / Replay Settings ====================

    /// <summary>
    /// True when this match's simulation runs through the lockstep command
    /// stream: every multiplayer match, and every single-player skirmish
    /// since solo lockstep (2026-10-08, docs/Design/Replays_And_Saves.md).
    /// Set by the bootstrap when the lockstep driver is installed and cleared
    /// at teardown.
    ///
    /// This is the test for "must this order travel as a command?" — the
    /// question many sites used to ask as <c>IsMultiplayer</c>, back when
    /// only multiplayer had a command stream. Ask IsMultiplayer only for
    /// genuinely network things (sockets, lobby, peer names).
    /// </summary>
    public static bool UsesLockstep => IsMultiplayer || SoloLockstepActive;

    /// <summary>Single-player match driven by the lockstep manager with no
    /// sockets. Written by LockstepBootstrap.InitializeSoloNow / teardown.</summary>
    public static bool SoloLockstepActive = false;

    /// <summary>
    /// The simulation is being fed from a replay file rather than from the
    /// players: watching a replay, or fast-forwarding a loaded save to its
    /// marker tick. Local orders are refused and AI brains do not think —
    /// every decision they made is already in the recorded stream.
    /// </summary>
    public static bool WatchingReplay = false;

    /// <summary>
    /// The local VIEW is a spectator's: no command panels, full reveal or the
    /// selected faction's eyes. Presentation reads this; the simulation reads
    /// <see cref="IsObserver"/>, which is a match setting that changes who
    /// spawns and who the AI plays — a replay must keep the recorded value of
    /// that one, and only borrows the observer's VIEW.
    /// </summary>
    public static bool IsSpectating => IsObserver || WatchingReplay;

    /// <summary>
    /// Replays and loaded saves only: the recorded answer to "which factions
    /// were human", as a bit mask over Faction ordinals; -1 = not replaying
    /// (use the live rule below). A multiplayer match replayed offline has
    /// IsMultiplayer false, so without this the live rule would call every
    /// remote human an AI and the steering/stance code that asks would take a
    /// different path from the one recorded.
    /// </summary>
    public static int ReplayHumanMask = -1;

    /// <summary>The network role of this instance (None for single-player).</summary>
    public static NetworkRole NetworkRole = NetworkRole.None;

    /// <summary>Faction controlled by the local player.</summary>
    public static Faction LocalPlayerFaction = Faction.Blue;

    /// <summary>
    /// Mapping of factions to player client IDs in multiplayer.
    /// Key: Faction, Value: NetworkManager client ID (ulong).
    /// Factions not in this dictionary are AI-controlled.
    /// </summary>
    public static Dictionary<Faction, ulong> FactionToPlayerMapping = new Dictionary<Faction, ulong>();

    // ==================== Methods ====================

    /// <summary>
    /// Reset all settings to single-player defaults.
    /// </summary>
    public static void ResetToSinglePlayer()
    {
        IsMultiplayer = false;
        NetworkRole = NetworkRole.None;
        LocalPlayerFaction = Faction.Blue;
        FactionToPlayerMapping.Clear();
        IsObserver = false;
        ObserverViewFaction = null;
        Mode = GameMode.FreeForAll;
    }

    /// <summary>
    /// Check if a faction is controlled by a human player (vs AI).
    /// In single-player, only Blue is human-controlled.
    /// In multiplayer, checks the FactionToPlayerMapping.
    /// </summary>
    public static bool IsFactionHumanControlled(Faction faction)
    {
        if (ReplayHumanMask >= 0)
            return (ReplayHumanMask & (1 << (int)faction)) != 0;

        // Observer mode: no faction is human-controlled — AI plays all sides
        if (IsObserver) return false;

        if (!IsMultiplayer)
        {
            return faction == Faction.Blue; // Single-player: only Blue is human
        }
        return FactionToPlayerMapping.ContainsKey(faction);
    }

    /// <summary>
    /// Check if a faction is controlled by the local player.
    /// In single-player, only Blue is locally controlled.
    /// In multiplayer, compares against LocalPlayerFaction.
    /// </summary>
    public static bool IsFactionLocallyControlled(Faction faction)
    {
        if (!IsMultiplayer)
        {
            return faction == Faction.Blue;
        }
        return faction == LocalPlayerFaction;
    }

    /// <summary>
    /// Get the local player's faction.
    /// </summary>
    public static Faction GetLocalFaction()
    {
        return LocalPlayerFaction;
    }

    /// <summary>
    /// Check if this instance is the host/server.
    /// </summary>
    public static bool IsHost()
    {
        return NetworkRole == NetworkRole.Server;
    }

    /// <summary>
    /// Check if this instance is a client (not host).
    /// </summary>
    public static bool IsClient()
    {
        return NetworkRole == NetworkRole.Client;
    }
    
}