# The Waning Border 1.2 - Claude Code Instructions

## Project Overview
Unity 6 (6000.0.37f1) RTS game using DOTS/ECS (Entities 1.3.14) with hybrid MonoBehaviour UI.
C# source code lives in `Assets/GameSystems/` organized by domain modules.

## Game-design truth source

**Two sources, split by kind (2026-10-03,
[Unification_Decisions_2026-10-03.md](docs/Design/Unification_Decisions_2026-10-03.md)):**

- **[docs/Design/](docs/Design/Overview.md) is canonical for RULES and
  REASONS** — what exists, what unlocks what, which level gates which tech or
  unit, how a mechanic behaves and why: units and buildings as roles, techs
  as effects, factions, ages, the curse, territory, religion, sects, walls,
  Runai trade lanes, Feraldis raider houses.
- **The SO assets (`Assets/GameData/TechTree/**/*.asset`) are the SINGLE
  source of game DATA** — every cost, HP, damage, armour, range, line of sight,
  speed, train / build / research / upgrade time, population, footprint,
  income rate, interest and multiplier, and every roster (`trains[]`,
  `researchAt`, `minBuildingLevel`, tags). **On a numeric conflict the SO
  wins.** There is no JSON at all (`Resources/TechTree.json` is deleted;
  sects live on `SectDefinition` SOs in `SectDatabase`), and no code-side stat
  table where an SO field exists. A missing SO or catalog entry is a loud
  load-time error, never a silent fallback.
- **Design docs must not restate stat numbers.** Where a doc needs a value it
  points at the SO, or at the calculator `tools/calculator/TechTree.html`,
  which is **generated from the SOs**: `python tools/gen_calculator.py` reads
  `Resources/TechTreeCatalog.asset` + `AbilityCatalog.asset` (Age 0 + Alanthor
  scope) and writes `tools/calculator/techtree.json` and the DEFAULT blocks in
  `TechTree.html` / `.jsx`. The page is read-only and every load starts from
  the SO data — it is a view, never a source, and is never hand edited. The
  old SO generators (`tools/gen_stat_sos.py`, `TechTreeParser`,
  `TechTreeJsonDtos`, `TechTreeSOGenerator`, the "Generate Stat SOs" menu) are
  deleted; `tools/rebuild_catalog.py` and `tools/patch_age0_buildings.py` are
  retired (they point at dead paths). Numbers a doc may keep are rule-level ones (level gates, counts,
  grid cell size, meter definitions) and named config values (they say which
  config asset holds them).

When the **code's behaviour** and a Design **rule** disagree, the rule wins and
the code is aligned through tasks in [.deft/tasks/](.deft/tasks/). When a
number disagrees, the SO wins and the doc is wrong for stating it. Do **not**
introduce new mechanics or design changes without updating the Design folder
first, and do not introduce a balance value anywhere but its SO.

| Doc | Scope |
|-----|-------|
| [docs/Design/Unification_Decisions_2026-10-03.md](docs/Design/Unification_Decisions_2026-10-03.md) | **The game-data unification (Age 0 + Alanthor), numbered decisions newest-first** — **2026-12-31: decision 161, one attack of an engine is one shot (three bolts that go through their targets are the Harpoon Rig's alone), and a Sky Barge's bomb is a thrown stone (`CatapultTag`);** **2026-12-30: decision 160, a War Wagon shoots at whatever flies (`TargetingSystem.CanHitFlying`: a ranged unit, or an engine that deals no siege damage, or a ballista); decision 159, a Cannon neither sets up nor aims: loaded, it shoots the moment its target is in the cone before its muzzle (`fireCone` on the SO, `FiringCone`, `RangedCombatSystem.Jobs.cs`), and its reload runs on while it moves or changes target; decision 158, Revive and The Great Rewind bring back whoever fell since the match began: the list `FallenUnit` lies on each side's bank (`Sects/Renewal/Abilities/Revive/Fallen.cs`, written by `DeathSystem`), and `UI/World/FallenMap` shows its owner where they lie; decision 157, buildings that shoot reach what flies, a balloon last (`BuildingCombatSystem`); decision 156, the four Feraldis sect buildings cost what the Alanthor's cost (an id without a row in `BuildingCosts` is free of charge);** **2026-12-30: decision 154, the Runai's new economy: extractors like Alanthor's and one fleet of caravans with a good each, paid by the length of the road (Age_1_Runai.md § 3);** **2026-12-29: decision 150, a Watch Tower (`Lookout`) becomes a Battle Tower by the button of its panel (Alanthor, on its owner's ground: `canUpgradeTo` on the SO, recipe and rules in `Shared/Buildings/BuildingConversion.cs`, `ProductionKind.Conversion`, the same order as a level-up); decision 149, every filled fifth of a Vault bar pays a fifth of its income;** **2026-12-28: decisions 143 and 144, the curse's creatures link up, and a wounded Godsplinter flies into a building once (Curse_And_Shardroot.md § "Links between the curse's creatures", § "The Godsplinter");** **2026-12-27: decision 140, a curse node is the resource node it grew on, taken (Art_Direction.md § 6.12);** **2026-12-26: decision 139, arrows are drawn thicker from afar and cast a thin streak instead of a shadow; decision 138, the Siege Yard's engines are our own magical models and its Trebuchet is a Cannon (the id stays `Alanthor_Trebuchet`, flat fast shot, Counterweight Tuning is shown as Focusing Rings); decision 137, every unit skill has a neon-blue effect of its own, and an Arrow Shower warns for a second (Art_Direction.md § 6.9 to 6.11);** **2026-11-29: decision 127, infantry torches land in full on the Fortress (`meleeShare` on `FortressFallSystem.asset`); decision 126, the Guild keeps only Iron Reinforcements (Veilstone Walls / Shard Pylons deleted); decision 125, a Litharch SERVES one adopted sect for life and gains its ward - Renewal Healing Ward, Antiquity Celestar Lookout, Prosperity Bounty Ward, Fortitude Repair Ward (`Sects/Shared/LitharchWards/`: `LitharchService`, `SectWards`, `SectWardSystem`; lockstep `LitharchServe`; no research: `FieldHospital` retired); decision 124, cleansing and fighting earn religion points (cursed cells cleared by a ward or pulse, `cleanseCellsPerPoint`; kills of hostile units, `ptsEnemyUnit`, below any curse kill: `FactionReligionPointsHelper.NoteCleansed`, `CurseKillReligionSystem.PayForEnemyUnits`); decision 123, each archery unit has two skills of its own (Archer Double Shot + Arrow Shower, Crossbowman Pavise + Charged Shot, Longbowman Deploy Stakes + Choreographed Volleys: `ArcheryRange/Abilities/ArcherySkills/`); Deploy Stakes plants real stakes that hurt by the victim's speed (`StakeTrap`, `StakeTrapSystem`, `StakesVfx`); a gallop lasts seconds, ends after a few tramples, and Spearmen stop it and reflect (`AlanthorGallopSystem`);** **decision 122, a normal unit's automatic skills are buttons on the units' panel (cooldown dial, gold "AUTO" frame, right-click switches automatic use off/on per unit and skill: `UnitSkillSwitches`, lockstep `SetSkillAutoCast`, `Abilities/UnitSkills/`, `ActionsPanelPrefabBinder.Skills.cs`); Volleys, the horns and Ranging Shot cast themselves for players' units (`UnitAutoCastSystem`), one cast puts every unit it reaches on the same cooldown;** **2026-11-26: decision 121, Age 0 units are culture-neutral (ragged) and every one converts in place at age-up to its culture's own unit, own SO, same numbers (`Alanthor_Worker` / `_Scout` / `_Spearman` / `_Litharch`, `CultureGate.LookVariant` / `BaseUnit`, `Work/AgeUpUnitSwap`); the Militia keeps the id `Spearman` in `Age0/Buildings/Barracks/Units/Militia/`; Sentinel, Nobleman and the mobile Ballista deleted;** **2026-11-20: decisions 92-94, every sect feature on (`TempleOffer.asset`, `sectUnitsEnabled`), sect units tougher and dearer in RP (`FactionReligionPoints.asset`), hero levels grant health and damage (`HeroLevelSystem.asset`, `HeroLevelApplied`);** **2026-11-19: decision 86, the Expert unit-rate governor (`unitRateAt10Min` / `unitRateFrom20Min`, `SimpleAISystem.ProductionRate.cs`), wars held until the victim falls, war waves on the capital and religion buildings with engines, later retreats (Game_AI.md § 6ah);** **decision 85, the Vault stores iron or veilstone only (a bar keeps what is first paid in) and pays its own `vaultBarIncomePerMinute` trickle, a share for every filled part since decision 149 (`VaultOfAlmierra_Lvl1..3`, `VaultBarSystem`, `IncomeSource.VaultBar`; the multiplier and `vaultBarResource` are gone);** **decision 84, the AI targets the attacker beating it, game-ending threats, the Shardroot holder, the beaten, then a WEAKER rival (`preyScoreShare` of its known board score) before a STRONGER one (`threatScoreRatio`); Rush / Aggressive raise an Age 0 army and attack earlier; every production line trains; Game_AI.md § 6ag;** **decision 83, a Farm that is not full produces a free Worker into itself every `garrisonWorkerSeconds` (`Farm.asset`, `FarmSystem.GrowFarmhands`) and its builders step inside unless they have something queued (`Farm.StepInBuilders`); decision 82, melee units THROW the torch at a building from `torchReachCells` (`MeleeCombatSystem.asset`, `CombatDamageHelper.ThrowsTorch`) and take no attack slot; decision 81, the AI pass: a unit the money cannot pay for trains its same-line stand-in (`compositionRoles` `fallbackUnitId`, `TryTrainUnitBudgeted`), the Market's floor never stops a sale, no province Fortress step, chokepoint walls never seal their owner in, a smaller home guard.** **2026-11-17: decision 69, ONE Fortress per player, ever; it falls only to siege, damage scaling with the engines brought (`FortressFallSystem.asset`, `Age0/Buildings/Fortress/FortressFall/`), and the Fortress, Temple and landmark (the three keystones, one each, ever) leave `KeystoneRubble`, rebuilt free from a button over it; a player whose three keystones are all down for `fortressRebuildGraceSeconds` (`EliminationSystem.asset`) is eliminated — the old lifeline rules apply only to a faction that never had one; decision 70, dominion needs all Sanctums but one on a map with three or more (`SanctumSystem.DominionNeeds`).** SOs are the single data source, docs stop stating numbers, the calculator is generated from the SOs; the Hall and King's Court deleted (the capital is the Shelter, which becomes the Fortress at age-up), the Smelter / Holy Scholar / Retaliatory Measures / Research_Era2 / Shrine of Ridan cut, starting army 5 Spearmen + 1 Scout + 3 Workers, Mine and Veilstone Mine Age 0 for everyone, tech gates = SO `minBuildingLevel` only, L1 free at age-up, no Temple levels, per-battalion upgrades dropped. Read it before touching Age 0 / Alanthor data |
| [docs/Design/Overview.md](docs/Design/Overview.md) | Cross-faction framing — two-age structure, movement axis, age-up transformations, per-battalion upgrades, religious-unit tier, population model, caravan-death rule, Petriarchy. (Glow economy: **superseded** — see Curse_And_Shardroot.md) |
| [docs/Design/Curse_And_Shardroot.md](docs/Design/Curse_And_Shardroot.md) | **The curse & Shardroot loop** (replaces the old Border design AND the Glow economy): N wells, per-culture verbs (destroy/pacify/purify) with 10-min holds + tempo refresh, **well-domination victory** (all N wells yours at once), veilstone-only-from-curse, the Shardroot power artifact (One-Ring model, three Shardbound Heroes, first verb on the host well claims it) |
| [docs/Design/Territory_Claims.md](docs/Design/Territory_Claims.md) | **2026-11-11 (decision 56): nodes are finite again (reserves doubled, `TerritoryIncomeSystem.asset`), no Trading Outposts, no grace window** — `NodeReserve` drained by the slot, `NodeCollapse` takes the extractor with a spent node, the Gatherer's Hut line stands on as Depleted (`DepletedHutTag`), and since decision 59 (2026-11-15) so does a spent iron Mine (`DepletedMine`, paying `depletedMineShare` of its old rate; low-iron and "N left" notices), `NodeReserveBars` shows what is left; `NodeTradeHeld` / `NodeDepletedGrace` stay deleted (§11.3). **Territory & the curse, fourth model (2026-09-29)** — one ownership meter per territory filled by standing military units (population-weighted); **hostiles sharing it play a tug of war — the stronger side (population, allies summed) pushes the meter by the difference (§2.2, 2026-10-20; it used to freeze)**, decaying 3/s when empty and unbuilt; **2026-11-09: held ground no longer decays when its soldiers leave and cut-off ground no longer wears down — it decays only while the curse holds two or more of its nodes (`curseNodesToDecay`);** buildings HOLD, node buildings and Fortresses LOCK, everything collapses when ownership is lost; build only on owned ground. **No Hall** (the Fortress inherits it and is buildable). The curse claims at double weight while standing, builds destructible nodes on any resource node, cursed ground is a radius around nodes, and it hunts only the Shardroot holder. **No wells, verbs or well victory — elimination only.** **§10 (2026-10-04): NO territory cap — a faction holds what it can defend (the meter); claims open at age-up; only ground bordering Fortress-connected territory may be taken; cut-off ground wears down in ~4 min. §11: territory TYPES (Start / Normal / +iron / +veilstone / Empty / Veilstone rich (cursed) / Iron rich / Sanctum +1 RP/min) generate the nodes — scene node markers are inert.** **§6.9.7 (2026-10-22): the Litharch's aimed Cleanse PLANTS A CLEANSING WARD — a building that stands until destroyed and pulses every 2 s, each pulse clearing and growing its circle (constant m² a pulse, falloff band); curse units and waves go for wards first; `CleanseWard` / `CleanseWardSystem` / `CleanseWardVfx` beside the ability, AI in `SimpleAISystem.Cleanse.cs`. §6.9.8: cursed ground in territory owned by an Alanthor/Feraldis faction fades from its edge (never inside a living node's circle). §6.9.9 (2026-10-22): a finished building on cursed ground DECAYS — HP a second, more damage taken, slower work (`CursedGroundDecaySystem.asset`); wards and Runai Sanctuaries exempt.** **§11.3-11.4 (2026-10-18): nodes hold a FINITE reserve with no lifetime and COLLAPSE with every building working them (extractor, an outcrop's Trading Outposts) when fully extracted — except the Gatherer's Hut line (Guild / Work Camp / Trading Post), which stays standing as Depleted (2026-10-19); each node shows a remaining bar + number. A held Sanctum pays 1 RP/min, -10 % sect power cooldown and a veilsteel trickle, stacking per Sanctum; holding EVERY Sanctum starts a 10-min dominion countdown to victory (§7), cancelled if any is lost.** **§7.4 (2026-10-20): Field Intelligence (Fortress L3, every culture) marks every hostile soldier, building, site and worker in each territory your soldiers stand in, on explored ground — `UI/World/EndgameMarkers.cs`.** Supersedes Regions.md §2-3 and most of Curse_And_Shardroot.md |
| [docs/Design/Veilstone_Economy.md](docs/Design/Veilstone_Economy.md) | **2026-11-16 (decision 68): supply nodes hold half as much (`supplyNodeReserve`), a limited number of Farms (`maxPerFaction`, `Farm.asset`); the AI has no dedicated Sanctum army — a Sanctum is a wave objective and a taken one keeps a garrison (Game_AI.md § 6t).** **2026-11-16 (decision 67): the Market trades supplies and iron FOR VEILSTONE, by the lot, at prices every player shares (a buy raises a price, a sale lowers it, they drift back; lockstep `MarketTrade`, `MarketPrices` entity, all numbers on `Market.asset`; the per-minute rates and surplus mode are gone; AI in `SimpleAISystem.Farms.cs` `TickMarket`).** **2026-11-11 (decision 55): the Trading Outpost, Trade Charters, Trade Ledgers and Merchant Houses are RETIRED (decision 56: nodes are finite again (reserves doubled), no Trading Outposts, no grace window); Alanthor buy iron / veilstone at the MARKET (one per player, player-set rates, fixed supply prices on `Market.asset`; decision 59: a surplus-to-iron mode above a supply reserve, lockstep `SetMarketSurplus`, and a one-column-per-resource panel) and grow supplies at FARMS (max 6, up to 5 Workers each, garrisoned through the wall-garrison machinery) — `Civs/Alanthor/Buildings/{Farm,Market}/`, AI in `SimpleAISystem.Farms.cs`, lockstep `SetMarketRate`. Everything about posts below is history.** **2026-11-09 (decision 42): VEILSTEEL IS GONE — veilstone is the only crystal (every veilsteel price became 2 veilstone); Alanthor keep and build Veilstone Mines; the Trading Outpost is a Fortress L1 research (Trade Charters, L3 until decision 44) that stands beside ANY node and trickles its resource without drawing on it (no trade menu, routes or Buy/Forge/Sell). **2026-11-10 (decision 45): a node with a finished post beside it stops at its last unit (its extractor collapses, the node stays for its posts, `NodeTradeHeld`, `NodeCollapse.HeldReserve`); Stop Extracting is removed (lockstep slot 53 kept as a no-op).** The text after this line is the older model where it disagrees.** Where veilstone and veilsteel came from (2026-10-01) — veilstone outcrops are Inactive / Cursed / Depleted; a held node pays nothing by itself; Feraldis and Runai mine Inactive outcrops (Feraldis fast and finite), **Alanthor never mine veilstone (iron Mines stay; their Age 0 Veilstone Mines become Trading Outposts at age-up) — the Trading Outpost (up to four per outcrop, on its N/E/S/W side slots; each further post on the same outcrop costs more to build and level, per the SO ramp; levels L1-L3; the Age 0 Veilstone Mine becomes the outcrop's first post at age-up — 2026-10-04) buys veilstone with supplies + iron or (toggled) forges veilstone into veilsteel**; veilsteel is made, never mined (no veilsteel nodes; the Alanthor Smelter is removed); **Guild Surveys are the deliberate exception** that lets Alanthor huts produce veilstone / veilsteel; income per source is the SO slot-income ladders (§5); destroying a curse node pacifies its outcrop and pays Feraldis veilsteel; the curse refills depleted outcrops. **§5.2 (2026-10-20): Supply Survey I-III at the hut (Alanthor Guild, Runai Trading Post; not Feraldis) pay a per-hut supply trickle from no node, depleted huts included — the supply floor; node reserves raised.** **Runai never mine veilstone: Sanctuaries make religion points only, veilstone is one of the three goods a caravan can carry (2026-12-30, decision 154)**. Feraldis raiding not yet implemented |
| [docs/Design/Planned_Buildings.md](docs/Design/Planned_Buildings.md) | **Build orders create PLANS (2026-10-01)** — a white owner-only preview, paid, with no BuildingTag/Health (invisible to enemies, no collision role, does nothing) that reserves only its owner's tiles; it becomes the real site when a worker breaks ground, cancelling and refunding any other faction's overlapping plan. The **Delete** button/key cancels plans and sites (full refund), demolishes buildings, kills units |
| [docs/Design/Religion.md](docs/Design/Religion.md) | **Religion points (2026-09-29)** — pts from curse kills (last hit is paid, escalating pts-per-RP), Tithe buys RP, Age 0 Temple for 1 RP (Shrine of Ridan cut, Litharch trains there), chapels 2 / 3 RP, powers and chapel levels bought with RP, sect units are heroes (limit 1, 1 RP). Supersedes Sects.md §3 and Overview's RP rules |
| [docs/Design/Monuments_And_Petriarchy.md](docs/Design/Monuments_And_Petriarchy.md) | **Monuments, ruins and the Petriarchy (2026-11-05)** — one conquerable monument per starting curse territory trickles religion points; exploring its ruins (paid, once per monument) grants one random buff from a pool of six, the single Shardroot lies hidden on the map from the start, one hidden monument reveals it to each player who explores it, and it is public only once picked up (no RP counter any more); the Temple costs no RP; sect units earn RP from damage; the Temple trades RP for resources and sells the Petriarchy's Army of sect units. Code in `TechTree/Monument/`, `Sects/ReligionPurchases.cs`, `Sects/PetriarchyArmy.cs` |
| [docs/Design/UI_Skins.md](docs/Design/UI_Skins.md) | **The interface and its four looks (2026-12-26, full remake)** — Age 0 and one look per culture (`UISkin` assets in `Assets/GameData/UISkins/`, drawn by `tools/ui_skins/`), changed at the age-up by `UISkinDirector`; menus wear Alanthor's. Same places in every look; what lies flat is read, what sits in a sunk tray is pressed; what each button shape means; **no sign of a real faith anywhere**. Panels are built in code from `Kit` (`Presentation/UI/Skin/`) in points of 1920 x 1080 and name a colour of the look (`Ink`), never their own. The dock: stores, who is selected, tray A (skills / building / build menu), tray B (orders, formation, stance / sects' buildings / Vault bars) |
| [docs/Design/Religion_Menu.md](docs/Design/Religion_Menu.md) | **The religion interface, rewritten 2026-12-26: in words** — the menu on the right edge (**R**) says how far the next point is, what every sect brings next and in how many points, and the one thing to do now; it casts nothing and buys only the point (`ReligionPanelBinder.Menu.cs`). The choice of a sect is a window (`.Choice.cs`), one click, free and final. Powers are CAST from the column on the left edge (row per sect = F-key, Shift, Ctrl; flashes twice when ready: `.CastBar.cs`) |
| [docs/Design/Tutorial_Missions.md](docs/Design/Tutorial_Missions.md) | **Tutorial missions (2026-11-07)** — the tutorial is scripted missions on their own small scenes, never a skirmish. Mission 1 Basic (Age 0): one faction + a scripted curse on a two-territory map; Litharch rescues workers, camp, Shelter, settle, muster, survive waves, kill the node. UI hidden and action buttons filtered per stage. Mission 2 Alanthor (§4): a fresh town and a passive Beginner rival held as an ally until the victory options open. The infographic cards and `tools/tutorial_cards/` are retired (2026-12-26): the pause menu's Field Guide is drawn by the game. Code in `GameSystems/Tutorial/` (`TutorialMissionSystem`, `TutorialAdvancedSystem`), scenes under `MapRegistry.TutorialRoot` |
| [docs/Design/Last_Seen_Buildings.md](docs/Design/Last_Seen_Buildings.md) | **Last-seen buildings (2026-11-07)** — other factions' buildings show as last seen: nothing appears, changes or disappears without direct vision, on screen or the minimap; presentation only. Own and allied buildings stay live |
| [docs/Design/Tech_Tree.md](docs/Design/Tech_Tree.md) | At-a-glance Mermaid charts of every building, unit, and tech across Age 0 and the three cultures |
| [docs/Design/Combat_Pacing.md](docs/Design/Combat_Pacing.md) | Match pacing — the five meta beats, the counter RELATIONSHIPS (which tag each unit's `bonusVsTags` targets; the amounts are on the unit SOs), armour ordering, weight tags, the siege-only wall rule |
| [docs/Design/Replays_And_Saves.md](docs/Design/Replays_And_Saves.md) | **Replays and saved games (2026-10-08)** — single-player skirmishes run through **solo lockstep** (the multiplayer driver with no sockets: every order is a command one tick ahead, fixed 30 Hz step); every lockstep match records a replay (`Replays/`, `.twbr`: header + every command + a state hash per second, self-verifying on playback); a saved game is a SNAPSHOT (`Saves/`, `.twbsave` zip: the ECS world via SerializeUtility + statics and every sim system's fields by reflection + the replay so far) and loading restores only the snapshot, never re-simulating; a resumed game's replay embeds that snapshot (`snap` line) so watching it reproduces the load. `GameSettings.UsesLockstep` (not `IsMultiplayer`) decides whether an order must travel as a command; `GameSettings.IsSpectating` (not `IsObserver`) is the presentation's spectator test. Build-bound. Headless `-twbReplay <file>` verifies a replay (exit 0 / 42); **in the open editor, without a build, the Replay Check does (2026-12-28, `Editor/ReplayCheck.cs`): run it after touching combat, navigation, saves or lockstep. Where the first of several wins, or each gets something new made, simulation code walks by network number (`Core/StableOrder.cs`), never by the order things lie in memory: a save changes that order** |
| [docs/Design/Alert_Sounds.md](docs/Design/Alert_Sounds.md) | **Alert sounds (2026-11-07)** — the under-attack horn (posted on hostile weapon hits only, so cursed-ground decay never sounds it) and the Shardroot, monument, countdown and match-end sounds. Presentation only: `SimSignals.Alert` / `UnderAttack`, drained by `SimSignalPump` into `Systems/Audio/AlertSounds`; timings and clips on `AlertSounds.asset`; clips synthesised by `tools/audio/gen_alert_sounds.py` |
| [docs/Design/Music.md](docs/Design/Music.md) | **The match score (2026-12-24)** — four loops at one tempo started on the same sample and never restarted (peace theme, war theme, base ambience, march), only their volumes move: peace/war crossfade on weapon hits given or taken (`SimSignals.Fight`), the ambience while the camera looks at a base (another side's only while seen), the march heard from the leader of an army of formations on screen; stingers on a beat for a battle won / lost (kills against losses, `MatchScore`) and a notable event (territory taken, landmark fallen, age-up). Presentation only: `GameSystems/Audio/MusicManager.cs` (mixer) + `MusicManager.Director.cs`, everything tunable on `MusicManager.asset` |
| [docs/Design/Sound_Effects.md](docs/Design/Sound_Effects.md) | **Sound effects (2026-12-24)** — every sound that is not music or a map alert: flat ones (interface clicks, selection, order confirmations, notices, completions) and ones placed in the world (hits, shots, falling buildings, abilities, building work, hooves, boots, village and wildlife ambience; dropped out of earshot, under fog, or when every voice is busy). A cue = clips + volume + shortest gap, named after its `Sfx` value, all on `GameSounds.asset`. Presentation only: `GameSystems/Audio/GameSounds.cs` (`Play` / `PlayAt`) + `GameSounds.Scene.cs` (drains `SimSignals.Sound`, listens to the scene under the camera), `Presentation/UI/Common/UiClickSounds.cs` |
| [docs/Design/Muster_Rolls_PostGame.md](docs/Design/Muster_Rolls_PostGame.md) | **The post-game Game Review screen (2026-10-08; renamed from Muster Rolls 2026-10-22, code names unchanged; shows the cursed ground over time since 2026-10-22)** — standings, charts and the animated map of the match, opened from the end-of-match panel; recorded in memory for every match and replay on sim time by `MatchRecorder` |
| [docs/Design/Alpha_Build.md](docs/Design/Alpha_Build.md) | **The alpha test build** — which menu entries the shipped player hides (Campaign / Multiplayer / Scenarios / Load Game) and what every match records into its `logs` folder. **§ Where things live (2026-11-06): the install is Program Files\Shardroot Entertainment\The Waning Border, the player's files are %APPDATA%\ShardrootEntertainment\TheWaningBorder (`UserPaths`), the launcher clears old installs of shipped files only (`ShippedFileCleanup`), and a release runs `tools/gen-shipped-index.py` then `tools/Launcher/publish.ps1` before the player build.** **§4 One game (2026-12-28): no editions any more; every build holds all three cultures and all twelve sects, under the bare version number** |
| [docs/Design/Maps/Fiendstone_Pass.md](docs/Design/Maps/Fiendstone_Pass.md) | **Fiendstone Pass (2026-10-16)** — 6P, 1024 m cliff shelves over a river with three fords (**each split between the two banks' low ground, 2026-10-19, so the claim graph crosses the river**); ramps are the chokes (archers above), 14 one-ramp rich pockets, forest as decoration (not territory). The layout is DATA: `tools/maps/fiendstone_pass/layout.py` writes heights + masks + outlines, `MapBuilderFiendstonePass` builds the scene. **The look (2026-12-24): dark green forest with snow on the heights north of the river, dry land under a ruined citadel south of it, a broken gate on every southern ramp; dressed by `TerrainCitadelPass` (never writes the NoWalk layer; run by the builder) from the plan in `tools/maps/fiendstone_pass/citadel`; its ground is a `PaintedGround` (`TWBPaintedGround.hlsl`: sixteen grounds and two masks drawn in place of the terrain layers, usable by any map)** |
| [docs/Design/Maps/Yiel_Lymwerra.md](docs/Design/Maps/Yiel_Lymwerra.md) | **Yiel Lymwérra (2026-10-17)** — 2P, **384 × 192 m (rectangular: `TerrainSpec.SizeZ`)** coast, mirrored west/east: a cliff-ringed bay of WADED shallows (two Empty territories, so the island borders something and can be claimed; **BUILDABLE since 2026-10-19 — waded water builds only inside a shallows territory, `RegionSeedMarker.BuildableShallows` / `RegionMap.BuildableShallows`, checked in `BuildCommandHelper.TerrainPointOk`; a ford in a land territory stays unbuildable**) with the cursed island Yiel in the middle — **the curse always starts there** (`RegionSeedMarker.CurseStaysHere`, skipped by `randomizeCurseTerritories`); beaches reached only through the bay. Layout is DATA: `tools/maps/yiel_lymwerra/layout.py`; `MapBuilderYielLymwerra` over the shared `MapBuilderFromLayout` (Fiendstone Pass uses it too). **The look (2026-12-23): a savannah — cracked earth, tall swaying grass, sandstone, rock outcrops and shrubs where the layout says forest, painted water; dressed by `TerrainSavannahPass` (never writes the NoWalk layer; run by the builder) from the plan in `tools/maps/yiel_lymwerra/savannah`; `TerrainLook` carries the map-wide ground paint and the painted minimap, `TallGrassMask` parts the grass round units, buildings and borders; layers 5-8 draw through `TWBTerrainLitAdd.shader` so overlays reach them** |
| [docs/Design/Maps/Moatwatch.md](docs/Design/Maps/Moatwatch.md) | **Moatwatch (2026-10-18)** — 4P, 512 m, mirrored on both axes: each corner keep (home + two poor garths) behind a deep moat crossed by two waded fords — **no territory of their own (2026-10-19): each ford is split between the Keep and the field across it (`Plan.wade_paint`), so the keep borders the expanse**; one open middle of small territories, rich toward a central rock tor, a raised Sanctum barrow per quadrant. **Drawn with the shared kit `tools/maps/layoutkit.py`** (symmetry fold, heights — mountains stand on the ground beside them at ~1/3 their old height since 2026-10-19, impassable by NoWalk paint not height —, ramps, forest, reachability / adjacency / claim-graph / NODE-ROOM checks, natural + preview PNGs, `--export`); built by `MapBuilderMoatwatch` over `MapBuilderFromLayout` + `LayoutMapStandardSpec`. **The look (2026-12-27): green water-meadows — painted moats with reeds and lilies, willows, ruined watchtowers, a keep's shell on the tor; dressed by `TerrainFenPass` (never writes the NoWalk layer; run by the builder) from the plan in `tools/maps/moatwatch/fen`, made by `tools/maps/painted`** |
| [docs/Design/Maps/Highfold.md](docs/Design/Maps/Highfold.md) | **Highfold (2026-10-18)** — 8P, 768 m, mirrored on both axes: seats 1-4 in corner-massif valleys (home, two high pockets, a ledge, ONE ramp out — safe, poor), seats 5-8 in the open fields round the rich centre (curse, iron, veilstone, Sanctum barrows round a pond); one-ramp edge hollows. Kit-drawn (`tools/maps/highfold/layout.py`). **The look (2026-12-27): autumn highlands — harvest fields and golden copses in the open, crags with larch and fir round the mountain seats, snow on the summits alone; dressed by `TerrainHarvestPass` (never writes the NoWalk layer; run by the builder) from the plan in `tools/maps/highfold/harvest`, made by `tools/maps/painted`** |
| [docs/Design/Maps/Broken_Oath.md](docs/Design/Maps/Broken_Oath.md) | **Broken Oath (2026-10-18)** — 5P **3v2**, 768 × 448 m, mirrored N/S only: the three on open low ground (homes close, one-ramp cliff pockets), the two on the Highmarch plateau (four ramps up an escarpment, a private tarn each, safe but poor); a rich open middle with the Oathstone (raised Sanctum). Node layouts NOT engine-mirrored (single axis). Kit-drawn. **The look (2026-12-25): pine under heavy snow — drifts and dead heath on the moor, crusted snow and frozen tarns on the Highmarch, slate cliffs with cornices; dressed by `TerrainWinterPass` (never writes the NoWalk layer; run by the builder; tools shared in `PaintedMapKit`) from the plan in `tools/maps/broken_oath/winter`** |
| [docs/Design/Maps/Trine_Hollow.md](docs/Design/Maps/Trine_Hollow.md) | **Trine Hollow (2026-10-18)** — 3P, 640 m, **three-fold rotation** (`group_rotation(3)` in the kit): rim homes with two high pockets, a terrace ring cut by spurs, a raised Sanctum saddle on each spur (the back way between neighbours), a rich basin with a cursed central mesa. Node layouts NOT engine-mirrored (rotation). Kit-drawn. **The look (2026-12-28): a crystal wilderness — silver steppe and slate with rose, smoke and milk crystals that never glow and are never purple, cyan or gold; dressed by `TerrainWildsPass` (never writes the NoWalk layer; run by the builder) from the plan in `tools/maps/trine_hollow/crystal`, made by `tools/maps/painted`** |
| [docs/Design/Maps/Compact_Maps.md](docs/Design/Maps/Compact_Maps.md) | **The compact maps (2026-11-14; named and painted 2026-12-28, there is no "v2" map any more)** — five maps, each the CONCEPT of a larger one on HALF its ground, players closer, REDRAWN (not scaled) so every territory holds its nodes + a Farm with its whole field + Houses (the home a full base) — `tools/maps/layoutkit.py`'s building-room probe, passed against six node draws. **Sallowmere** (4P, after Moatwatch: a swamp), **Palecap** (8P, after Highfold: giant matte mushrooms), **Redmarch** (5P, after Broken Oath: a red canyon), **Forgefall** (3P, after Trine Hollow: a volcanic hollow), **Petalford** (6P, after Fiendstone Pass: a valley in blossom). Scenes `<Name>` in `Maps/<Name>/`, built by `Editor/MapBuilderCompact`; old scene names in replays and settings go through `MapRegistry.CurrentName`. Four are dressed by `TerrainWildsPass` (never writes the NoWalk layer; run by the builder), which reads the whole look from `look.json` in the plan (`tools/maps/<map>/<look>`, made and previewed by `tools/maps/painted`). **Forgefall: volcanoes raised in the terrain, lava aqueducts over the Sanctum saddles (units walk under them, `SeeThroughWorks` opens what hides a unit), forge ruins; dressed by `TerrainVolcanoPass` (run by the builder; tools shared in `PaintedMapKit`) from the plan in `tools/maps/forgefall/volcano`; lava glows only on NoWalk ground.** `MirrorPartners` skips node-less territories so a Sanctum may straddle an axis |
| [docs/Design/Lobby_Setup.md](docs/Design/Lobby_Setup.md) | **Lobby colour + start-position picking** — 12-swatch colour picker (taken colours locked out), click-a-row-then-click-the-map start assignment, and the `StartIndex` contract binding `MapInfo.PlayerStarts` to `MapMarkerRegistry` (re-bake required) |
| [docs/Design/Teams.md](docs/Design/Teams.md) | **Teams** — lobby team assignment (or no team), shared line of sight, allies cannot damage each other, allied heals/buffs apply but never stack, last-team-standing victory. `Alliances.AreHostile` is the only valid hostility test |
| [docs/Design/Build_Grid.md](docs/Design/Build_Grid.md) | **The 2 m build grid** — cell size and snap rule, per-building footprints in cells (Hut = 1 cell), one-cell impassable resource/curse/tree nodes, footprint-shaped outlines, wall hubs snap / segments freeform. Supersedes every earlier footprint number |
| [docs/Design/Age_0.md](docs/Design/Age_0.md) | Pre-culture Age 0 — every building / unit / tech / cost |
| [docs/Design/Age_1_Alanthor.md](docs/Design/Age_1_Alanthor.md) | Alanthor (defense focus) Age 1 tree |
| [docs/Design/Age_1_Runai.md](docs/Design/Age_1_Runai.md) | **2026-12-29 (decision 153): the Fortress has a panel of its own (§ 7.1): `Runai_Worker` and `Runai_Scout`, and the techs Scouting Balloons, Sandcutting, Wayfinding and Desert Trials (code and data in `Civs/Runai/Buildings/Fortress/`); a Scout's balloon (§ 6.7, `ScoutBalloon`) is NOT a unit (no `UnitTag`), hangs at `ScoutBalloon.Height` over its place and is shot down by ranged units and by buildings that shoot, which go for it last (decision 157); an armed Worker keeps `WorkerTag` and gains `ArcherTag`.** **2026-12-30 (decision 154), a new economy (§ 3): Trading Posts and Mines pay the bank themselves, as much as Alanthor's Guild and Mine; Sanctuaries make religion points only; ONE fleet of caravans per faction (`RunaiFleetSlot` buffer on its bank, `Economy/RunaiFleet.cs`, `RunaiTradeSystem` + `.asset`) drives between Thessara's Crossing and the posts, each with one good the player chooses (lockstep `CaravanOrder`), paid at both ends by the length of the road, with its cargo on the cart and soldiers of its own (`RunaiEscort`, `TradeDriven`: that system drives them, nobody else may); The Call on a caravan or a hero lends those soldiers to the player for a minute; whoever destroys a caravan gets half its cargo; the AI's part is in `SimpleAISystem.Caravans.cs` (Game_AI.md § 7e). Never count a `RunaiEscort` as an army. Panels: `ActionsPanelPrefabBinder.Caravans.cs`, `UI/Ingame/Dock/CaravanView.cs`. Wagon, cargo, soldiers and Crossing are stand-in art.** **Runai, redesign of 2026-10-13, second pass 2026-10-14** — age up by building **Thessara's Crossing**; caravans travel the **simulation road graph** (`World/Roads/RoadGraphSystem`, Roads.md §0; one graph per match, walked by network number); the Hut is the **Waystation** — a shooting tower (no pop, anywhere, max 20) that speeds caravans; **Sanctuaries** sit atop outcrops, shelter their territory from curse waves, go on cursed outcrops with **Consecrated Ground**, and carry the curse ladder to **peace with the curse**; trainers Route Guard (3 melee) / **Arrowyard** (3 ranged) / Grazing Grounds / Wagonworks with the **flying Sky Barge** (only ranged units and ballistas hit it; `FlyingTag`) and **Scaling Hooks** (infantry climb ramparts; `ScalingHooksSystem`); hero the Wayfinder. Code in `Civs/Runai/` (`RunaiTradeSystem`, `RunaiSanctuarySystem`, `RunaiCombat`); `tools/author_runai.py` seeded the first data and is out of date. Stock and depots, tariffs, Market Rights, the road tax, Outpost / Trade Hub / Bazaar / Foundry / Vault / Pack-and-Move / Catapult / trader-warriors RETIRED |
| [docs/Design/Age_1_Feraldis.md](docs/Design/Age_1_Feraldis.md) | **2026-12-27: the basis is built (top block of the doc wins): population cap as everyone's, a great unit takes population and keeps its place while drawn or dead (`RitualHall.Reserved`), at most 100 Slaves (`slaveCap`), crews of four moved per building or per resource (`Economy/Drove.cs`, `ActionsPanelPrefabBinder.Crews.cs`), Hut / Veilstone Mine / halls level 1-3, a Thrall for each hall that bleeds in full (`ThrallTag`, `FeraldisThralls.cs`), the Forge without Smelt, six Keep techs for every giant.** **2026-12-20: great units and ritual buildings: ~~population stops at 100~~; one ritual building = one great unit, drawn by sacrificing Slaves, its loadout is the building's path, and it dies with the building; Glow income shared per faction; Huts make free Slaves; Blood Pool; Veilstone Mines beside the curse (`Civs/Feraldis/Ritual/`, `Rituals.asset`); runes: three slots (Utility / Attack / Wildcard) on every great unit, six runes each, bought per unit while a Great Forge stands (`Ritual/GreatRunes.cs`, `RuneState`, rune entries in `Bound/BoundBindings.asset`, lockstep `RuneFit` / `RuneCast`, buttons in `ActionsPanelPrefabBinder.Runes.cs`); the Great Forge is back in the build menu; War Totem and the older soldiers retired; the AI does not pick Feraldis.** Older: **Feraldis, full redesign 2026-10-12** — industrial dark-magic Vikings who want the curse gone: Workers become **Slaves** that STAFF extractors (no carrying), **Slave Pens** cap them, the **Great Forge** (4 bays: Soulforge slaves→veilstone, Veilsteel, Arms Export →iron) is the infinite loop, **late-game supplies only from raiding** (25 % raze bounty, pillage, siphon; claims pay no supplies), curse kills pay veilstone, **Blood Altar** sacrifice for RP, totems with lifetime-blood tiers + stored-blood rites (placeable on unowned blood), Berserker-only Berserk / Altered Self-Perception, Ram Rig / Harpoon Rig / Corpse Engine / War Rig, hero **Harkon Fiend** (Raze). Raider Camp / Plunderer / House raiders / Corruptor RETIRED |
| [docs/Design/Feraldis_The_Bound.md](docs/Design/Feraldis_The_Bound.md) | **PROTOTYPE, not canon (2026-12-19): the Bound** — few, huge Feraldis undead that run on Glow, with Arms / Armour / Relic bindings researched once per faction and bought per unit; dry, they drink blood, burn half their own health or stiffen. Playable only in the Bound Trial scenario; orders are not lockstep commands. Age_1_Feraldis.md stays canon |
| [docs/Design/Regions.md](docs/Design/Regions.md) | **Regions** - the map is cut into nearest-seed (Voronoi) regions authored as RegionSeedMarkers. **Age 0 you hold ONLY your start region and can build nowhere else, and it shows no culture aesthetics; age-up is what lets you claim outward** - so title and appearance are separate halves. From Age 1 a region flips to whoever dominates it on the EXISTING influence map (0.6 claim / 0.4 release + 20 s dwell), the curse included. **The build gate now applies to EVERY culture, not just Alanthor** (Gatherer's Hut / Watch Tower exemptions kept, or expansion is impossible). Supersedes two Overview.md statements - see its §4. Every map needs regions or it has no legal build space: `Waning Border > Maps > Seed Regions For Open Scene` |
| [docs/Design/Territory_And_Nature.md](docs/Design/Territory_And_Nature.md) | **Nature regions as the territory readout** - impassable forests that change appearance with the owning influence channel (Wild / Blighted / Cultivated / Stilled / Ashen), the hysteresis + dwell rules that stop them flickering, the fog rule that keeps them from leaking influence, the Feraldis burn-down exception (the only state that changes passability), and the **author-once substitution model** - the map is built in its mint natural state and a TerrainAnalogueSet maps each natural asset to its per-owner analogue (dirt -> tiles / sandstone / ash), transferring splat weight per layer so the authored PATTERN survives; analogues are SHADER OVERLAYS (TWBTerrainOverlays.hlsl + InfluenceMaskTexture's 128² culture mask), NOT terrain layers - adding a culture look costs zero splat layers, and InfluenceTerrainPainter's runtime SetAlphamaps path is superseded. In-world borders stay lines-only per Overview.md |
| [docs/Design/Fire.md](docs/Design/Fire.md) | **Fire** — the four ground states (Fuel/Burning/Ash/Bare), slow orthogonal spread, burn DOT, the blood chain-ignition rule (one blood tile lit = every blood tile lit), ash reverting to its original terrain, and the two effect languages |
| [docs/Design/Score.md](docs/Design/Score.md) | **The Score (2026-10-22)** — one derived number per faction: **the price of what it owns right now** — living units at their price scaled by their LIVE stats over the SO's (research, ranks and hero levels show through the units they improved — `UnitPower.CombatOf`) + standing buildings (and their faction-wide level-ups) + the stockpile; research has no part of its own, every price converted with one resource ladder (supplies 1 / iron 3 / veilstone 5 / veilsteel 10 on `MatchScoreSystem.asset`); a defeated faction scores 0; kills, deaths and K/D are shown but no longer scored. Computed by `MatchScoreSystem`, written to `Metrics_Score.csv` and `Summary.txt`, shown on the stats board and in Muster Rolls. Never read by the simulation |
| [docs/Design/Unit_Power.md](docs/Design/Unit_Power.md) | **The Power number** — one derived statistic per unit (combat output per resource invested, ~100 = par) for comparing and balancing them. Purely computed from stats the unit already has, so it can never disagree with the SO; `UnitPower.cs` is the only implementation |
| [docs/Design/Heroes.md](docs/Design/Heroes.md) | **Heroes (rewritten 2026-11-07)** — normal units but stronger and with levels; beat every non-hero and stand even with each other (Lexor and the Ledger included); only heroes capture the Shardroot and are Ascended while carrying it (`AscendedHero`, in `Border/Ascended/`), explode if killed with it, may drop it safely or stow it in the Temple; levels never reset (same level and XP on return, `FactionHeroRecords`); level 10 is a manual game ender; everything below casts itself within the hero's line of sight (`HeroAutoCastSystem`); level and XP are public on a small hero bar (`GameUI/HeroBar/`). Sect line units are considerably stronger than normal units and cost 1 RP each (Religion.md §4) |
| [docs/Design/Sects.md](docs/Design/Sects.md) | **The 12 sects** — **2026-12-27 (decision 142): the four Feraldis sects, the Burning Hours (§ 6): one building each whose standing effect is the passive (Muster Yard, Ash Pyre, Ruinworks, Chain Altar), research and units built in `Sects/Cultures/Feraldis/` (`FeraldisSects`, `FeraldisSectSystem`, numbers on `FeraldisSects.asset`); the powers in `SectActivePowerSystem.Feraldis.cs` / `SeizureSystem.cs`, burning ground drawn by `FeraldisSectsVfx`; the wards in `FeraldisWards.cs` (whatever repairs a building asks `RepairBarred` first); the heroes Drovemaster, Cinderwife, Wrecker and Penitent in `FeraldisHeroes.cs` / `FeraldisHeroSystem.cs`, their models by `FeraldisHeroKit`;** 3 active powers (levels I-III), 1 passive, 1 unit, 1 research each; the four fixed casting radii; the adoption-timing level rule; **no chapel auras**. Supersedes the sect sections of task-063 and the shipped `SectLeverEffects` numbers. Visualization: [docs/SectReference.html](docs/SectReference.html) |
| [docs/Design/Art_Direction.md](docs/Design/Art_Direction.md) | **The look** — dusk mood, the one-tint lighting recipe (`DayNightCycle` start values), locked palettes, the emissive HDR ladder, **roofs are dark slate and the player colour lives in lantern/window glow + cloth** (supersedes `BuildingFactionColorMarker` rule 1 and the atlas-blue roofs), purple = curse / cyan = veilstone, what every ground decoration MEANS, fog-of-war as navy mist, and the four-pass implementation plan. Shipped 2026-09-18: the grade in `DayNightCycle.asset` (tune it in Play mode, it persists), Hollow Table terrain remap, interim roof darkening, `BuildingLanternLight` on large buildings, and `EmissiveLadder` (the HDR glow table every glowing visual reads) with veilstone cyan / curse purple applied; and (§6.4) the **curse veil** — cursed territories draw no border line, their edge is an aurora arch + wisps built by `CurseBarrierVfx` from `TerritoryBorderCurves.TryGetLoops`; the rest is not implemented. **§13 (2026-10-20): one SO, one FBX, one .blend per building level; the presentation takes building art ONLY from the SOs** (`PresentationSpawnSystem.TryResolveBuildingVisual`, `BuildingPrefabSwapSystem`, no multi-variant prefabs, no procedural buildings or walls); Alanthor art is kitbashed from the House kit by `tools/blender/alanthor/` and bound by `Waning Border > Art > Bind Building Art (SO only)`; wall art is per part per wall level in `WallModuleArt.asset`; the Hut and the Shelter keep their old prefabs |
| [docs/Design/Sky_And_Weather.md](docs/Design/Sky_And_Weather.md) | **Sky, weather and water (2026-12-28, decision 148)** — a day of fifteen minutes, four skies (clear, cloudy, overcast, rain; snow on Broken Oath) by each map's own chances, one wind, mist with a body, and water that is see-through, mirrors, foams and runs along its river. **A look and never a rule: the simulation does not read it**, but everybody and every replay has the same one (match seed + match clock). Code: `World/DayNightCycle`, `World/Weather`, `Rendering/Atmosphere/{GroundMist,AirDrift,WorldEdge}`, shaders in `Assets/Shaders/{Sky,Water}`; all numbers on the asset beside each class. **A new map needs a row on `Weather.asset`, and its `Water Flow.png` (`tools/maps/water_flow.py`) if it has a river** |
| [docs/Design/Alanthor_Building_Authoring.md](docs/Design/Alanthor_Building_Authoring.md) | **Making Alanthor buildings by hand (2026-11-11)** — the unit-scale rules from the approved test Fortress (PT3): compose 1 : 1 on a footprint-sized ground patch (`Footprint` + `FootprintBounds`, fit 1.0), 2.2 m doors, thin edges, roofs half the height in matte verdigris copper tile, player colour on a `*playercolor*` wall band + `Flag_Symbol_Player` cloth (never roofs), front toward +Z, one frame for L1-L3; Blender piece recipes from Synty meshes, FBX export settings and traps, size recipes, the Fortress build order, the acceptance checklist |
| [docs/Design/Stances.md](docs/Design/Stances.md) | **Unit stances** — Aggressive (default for every unit, 2026-09-29) / Defensive / Hold Position; acquire radius per stance (LoS / reach+margin+retaliation / reach only — no 1.5× LoS bonus), chase leash on AUTO-acquired targets only (30 / 8 / none m from the guard point, then walk home), guard point = arrival point, stance survives Stop, everyone defaults Aggressive, G / D / H hotkeys, `SetStance` lockstep command. Tunables in `UnitStanceSystem.asset` |
| [docs/Design/Roads.md](docs/Design/Roads.md) | **The procedural road network** — sites (outcrops, supply spots, curse nodes, buildings), per-territory relative-neighbourhood graphs that merge only where one faction has built on both sides of a border, A*-routed roads, footprint-sized plazas, and the per-pixel look rule (earthen under curse / Age 0 / construction, culture paving on finished Age 1 ground). **Paving is network-only** — supersedes the blanket culture ground of Territory_And_Nature.md §8. Rebuilt on construction events, never per frame; `GameSystems/World/Roads/` + `_TWB_RoadMask`. Shipped 2026-09-18; the Age 0 earthen network is verified on screen, the Age 1 paving path is not yet |

Player-facing UX (controls, hotkeys, AI personalities, multiplayer) lives
in [GAME_MANUAL.md](GAME_MANUAL.md). Code-level runtime reference (what
the code currently does, often pre-design-pass) lives in
[docs/Technical_Reference.md](docs/Technical_Reference.md).

## Architecture

### ECS (Data-Oriented)
- **The TechTree is inverted: age/civ FIRST, then Buildings, then the building's
  own Research and Units.** Restructured 2026-08-27. The top level is:

  ```
  TechTree/
    Age0/Buildings/<Building>/{Research,Units,Abilities}/   Fortress (the capital),
    Age0/Units/                                             Barracks, Hut, GatherersHut,
                                                            Mine, VeilstoneMine, Palisade,
                                                            Wall, TempleOfRidan,
                                                            VaultOfAlmierra, FiendstoneKeep
    Civs/<Culture>/Buildings/<Building>/{Research,Units,Abilities}/
    Civs/<Culture>/Units/<Unit>/{Abilities}/   units no building trains
    Sects/<Sect>/{Abilities,Units,Buildings}/      unchanged — see the sect branch
    Border/{LargeNode,SmallNode,Units}/            the curse; no age, no civ
    ResourceNodes/<Node>/
    Shared/{Buildings,Abilities}/                  all-building / all-ability code
  ```

  **A unit folder lives under the building that trains it**, read from that
  building's `trains[]` — never hand-placed. Where a unit has two trainers the
  first wins (`Feraldis_Berserker` is under WarHall, not Longhouse). Units no
  building trains sit in `Civs/<Culture>/Units/`.
- **Age0/ holds only what exists in Age 0** (2026-10-02). A post-age-up tech,
  level or piece of a cultured building files under that culture, even when
  the entity it acts on is an Age 0 one: the Alanthor-gated Barracks techs
  are in `Civs/Alanthor/Buildings/Garrison/Research/` (still `researchAt:
  Barracks` — the Garrison IS the Barracks).
- **Building LEVELS are assets** (2026-10-02): one `BuildingLevelDefSO` per
  level, in the culture's folder under the cultured name
  (`Civs/Alanthor/Buildings/House/House_Lvl1..3.asset` for the `Hut`), listed
  in `TechTreeCatalog.buildingLevels`. They carry the level's name, upgrade
  cost/time, stat multipliers, population, authored attack and model;
  `BuildingUpgradeConfig` reads them first and keeps its code tables only for
  cultures not yet migrated (Runai, Feraldis). The HUD shows
  `<name> - Lvl N`. docs/Design/Age_1_Alanthor.md § Building levels.
  **A level is FACTION-WIDE per building type, every culture** (2026-10-19,
  docs/Design/Overview.md § Building levels): finishing a level-up on one
  Barracks levels every Barracks the faction owns, new ones are finished at
  that level, and only one level-up of a type may be queued or running per
  faction. The level lives in `FactionBuildingLevels`
  (`Shared/Buildings/`, a `FactionBuildingLevel` buffer on the faction bank
  keyed by `UpgradeBuildingCommandHelper.ResolveBuildingId`; no row = L1
  after age-up); read it there, not off one building, when pricing or
  deciding a level. The AI decides a level once per type
  (`AIBuildingUpgradeSystem.PickHost` / `ValueGate`).
- **The capital is `Age0/Buildings/Fortress/`** (2026-10-03). The Hall is
  deleted: every faction starts with the **Shelter** (the `Fortress` SO's
  Age 0 display name), which becomes the **Fortress** automatically at
  age-up. There is no King's Court and no Town Hall; the capital's levels are
  `Civs/Alanthor/Buildings/Fortress/Fortress_Lvl1..3`. The Worker, Scout,
  Ledger and King Lexor all train there (its `trains[]`), and its techs
  (`researchAt: Fortress`) are in `Fortress/Research/` (Age 0) and
  `Civs/Alanthor/Buildings/Fortress/Research/` (Alanthor). `HallTag` survives
  as an internal component name only — do not read it as a building.
- **The Mine and Veilstone Mine are Age 0 buildings** (`Age0/Buildings/Mine/`,
  `Age0/Buildings/VeilstoneMine/`), for every culture. The Gatherer's Hut has
  no Age 0 research: the Alanthor Guild line is in
  `Civs/Alanthor/Buildings/Guild/Research/` and the Feraldis raiding line in
  `Civs/Feraldis/Buildings/RaiderCamp/Research/` (both still
  `researchAt: GatherersHut`, culture-gated). The **Archery Range is an
  Alanthor Age 1 building** (`Civs/Alanthor/Buildings/ArcheryRange/`).
  The Alanthor **Smelter is removed** (`SmelterTag` stays only for the Runai
  Foundry), and the Holy Scholar is cut.
- **The Shrine of Ridan is gone** (2026-10-02; cut by Religion.md). Its
  Litharch trains at the Temple (`Age0/Buildings/TempleOfRidan/Units/Litharch/`),
  its heal aura is `TempleHealSystem`, and its materials (used by the Temple
  prefab) live in `TempleOfRidan/Materials/`.
- **A cultured building is the SAME entity renamed, so its folder is the
  CULTURED name.** Alanthor units trained at the Age 0 `Barracks` live under
  `Civs/Alanthor/Buildings/Garrison/Units/`, because for an Alanthor player
  that building *is* the Garrison. (The Archery Range is no longer an example:
  it is an Age 1 Alanthor building, `Civs/Alanthor/Buildings/ArcheryRange/`,
  with no cultured rename.) This is why an Age 0 building's
  `trains[]` legitimately lists `Alanthor_*` and `Feraldis_*` ids — the roster is
  culture-gated by id prefix at runtime, per
  [Age_1_Feraldis.md](docs/Design/Age_1_Feraldis.md) ("the Age 0 Barracks entity,
  renamed at age-up… the roster lives in the Barracks def's trains list").
  Do **not** "fix" that by splitting the building into per-culture ids.
- **Per-entity code is co-located with its data** in the entity's folder above:
  the factory, the entity's components file, any single-entity systems and
  visuals, next to its SO/prefab. Kept in the runtime assembly via
  `Assets/GameData/TechTree/TheWaningBorder.Runtime.asmref`.
- **Set-level code sits one level above**: culture-wide code at `Civs/<Culture>/`
  (e.g. `AlanthorCombatPassives.cs` + its system), building-wide code at
  `Civs/<Culture>/Buildings/` (e.g. `AlanthorBuildingComponents.cs`), all-building
  / all-unit code at `Shared/Buildings/` and `Age0/Units/`.
- **A component file lives with the system it was split out of.** Several
  `*Components.cs` files were lifted out of their systems "so the simulation's
  vocabulary lives in one place" and then filed under `GameSystems/Components/<Culture>/`,
  a completely different tree from the system that owned them. Alanthor's three were
  reunited 2026-08-27 (`AlanthorCombatPassives`, `LayeredMoveComponents`,
  `WallGarrisonComponents`). **Feraldis (8 files), Runai, Border and Age 0 still have
  the split** under `GameSystems/Components/{Buildings,Units}/` — same treatment applies
  when those cultures get their pass. Only genuinely cross-domain components stay in
  `GameSystems/Components/` root.
- **The wall set is one folder, and it is an AGE 0 folder**:
  `Age0/Buildings/Wall/` holds the wall itself (SO, FBX, prefab, factory,
  tiers, curve mesh, systems), its two conversion-only forms in `Gate/` and
  `Tower/`, and the lifts up to the wall-walk (`WallLiftSystem`). They are one BFME2-style
  hub-and-segment system — the gate and the wall tower are conversion-only
  from a wall instance and cannot be placed directly — so they are filed as a
  set, not as sibling buildings.
  **It moved out of `Civs/Alanthor/Buildings/Walls/` on 2026-09-21**: the
  wall's first level is a timber palisade every culture builds from Age 0
  (docs/Design/Age_0.md § Wooden Wall), so it is no longer Alanthor content.
  What is still Alanthor's is the LEVEL — stone at age-up, raised further by
  research at the Wall Hub — not the building. The id stays `Alanthor_Wall`
  and the factory class stays `AlanthorWall`: renaming either ripples through
  the recipe table, the name resolver and the AI, and `Wall` as a type name
  would shadow far too much.
  **2026-10-02: the palisade is its own building, `Palisade`** (its hub SO in
  `Age0/Buildings/Palisade/`), running on the SAME hub/segment/cell machinery —
  every palisade piece carries `PalisadeTag`, and `AlanthorWall.IsPalisade` is
  the one test. `Alanthor_Wall` is now the Alanthor-only Stone Wall. The two
  never join (snap, auto-segment, branch) — every hub/cell finder takes the
  kind. docs/Design/Age_1_Alanthor.md § The stone wall.
  **2026-10-02, the Stone Wall's CONTENT moved to `Civs/Alanthor/Buildings/StoneWall/`**
  (`WallHub.asset`, `WallSegment.asset`, `WallTower.asset`, the models
  and the `Battlements` / `ShieldedRamparts` research), because Age0/ holds
  only what exists in Age 0. The shared hub/segment CODE, the Gate (a
  palisade takes gates too), the timber art and `WallModuleArt` stay in
  `Age0/Buildings/Wall/` — one machine, two kinds of content.
  **The stone wall's levels are level SOs** (2026-10-03):
  `Civs/Alanthor/Buildings/StoneWall/Lvl1..3/Wall_Lvl1..3`, carrying the level
  name, the wall HP multiplier the code used to hard-code and every piece's prefab.
  **Each level is a bigger wall (2026-12-26)**: its sizes are `WallShape.cs`, which
  the art, the blocked ground, the pick boxes, reach, the wall-walk, engines and
  muzzles all read; never write one of them down a second time. **Only level 3 has a
  wall-walk**, planned as an overpass deck (`GameSystems/Navigation/Walls/`: `WallWalks`,
  `WallWalkSystem`; `NavDeckNodes`): ask `WallWalks.TryGetHeight`, order men up with
  `MoveCommandHelper.Execute(…, onWalk: true)`; `NavLayerIndex.LayerRampart` says that a
  unit stands up there. The cannon emplacement keeps the ids `Alanthor_TrebuchetEmplacement`
  and `Alanthor_EmplacedTrebuchet`.
  `Civs/Alanthor/Buildings/Tower/` is NOT part of the set: the watch tower is
  a stand-alone building from the Age 0 hut conversion.
- **`Assets/Scripts/` is gone (2026-11-26).** All of it moved into
  `Assets/GameSystems/<Domain>/` — `Core/` (with `Core/Match/`, the old
  `Systems/Core`), `Combat/`, `Navigation/` (with `Movement/` and its
  `Components/`), `Border/` (the veil field), `Economy/`, `World/` (with
  `Territory/`, `FogOfWar/`, `Reveal/`), `Influence/`, `Multiplayer/`,
  `Data/`, `Entities/`, `Work/`, `Training/`, `Research/`, `Production/`,
  `Audio/`, `Components/` (the cross-domain ECS components, global
  namespace) and `Editor/` — and the Runtime asmdef sits at the
  `GameSystems/` root. **The `TheWaningBorder.Systems.*` namespaces are gone
  with it**: `Systems.Combat` is `TheWaningBorder.Combat`, `Systems.Sect` is
  `TheWaningBorder.Sects`, `Systems.Visibility` is `TheWaningBorder.World.FogOfWar`,
  and so on — a namespace is `TheWaningBorder.<Domain>[.<Sub>]` after its
  folder under `GameSystems/` (deeper organisational subfolders such as
  `Navigation/Flow/` share their domain's namespace). New namespaces shadow
  Unity names exactly as `TheWaningBorder.World` does: inside our code write
  `UnityEngine.Terrain`, `UnityEngine.UI.Navigation`. Compile without Unity
  with `python tools/compile_check.py` (file lists rebuilt from the asmdef
  layout, so it works mid-move).
- **Shared factories are DISPATCH ONLY**: `UnitFactory.cs` in `Entities/Units/` and `BuildingFactory.cs` in `Entities/Buildings/` hold the id→recipe table and the cross-entity queries; the per-entity creation code lives in that entity's GameData folder as its own static class (`Fortress.Create`, `Barracks.Create`, …, both an `EntityManager` and an `EntityCommandBuffer` overload). Adding a building = write its class in its folder, add one row to the recipe table.
- **An ability lives with whatever OWNS it**, in an `Abilities/<Ability>/`
  folder one level down — never in a shared ability pool. There is no
  `Age0/Abilities/` or `Civs/<Culture>/Abilities/` any more (flattened
  2026-08-27):
  - the **unit that casts it** — `Age0/Buildings/Fortress/Units/Scout/Abilities/{ScoutSight,UseCelestar}/`,
    `Civs/Alanthor/Units/KingLexor/Abilities/{KingsCall,LiquidCourage,VeilshiftWithdrawal,LifeCling}/`
    (an aftermath ability files under the caster of the ability that chains
    into it), `Civs/Alanthor/Units/Ledger/Abilities/{AutomateFacility,UnderAutomation}/`
  - the **building whose research grants it**, when the grant spans a whole
    roster rather than one unit — `Civs/Alanthor/Buildings/RoyalStable/Abilities/{WarHorn,FullGallop}/`,
    granted to every cavalry unit by the Royal Stable techs of the same name
  - the **sect that sells it**, which outranks both of the above —
    `Sects/Renewal/Abilities/HealingWard/`. The Litharch casts it, but
    it is the Sect of Renewal's `[RESEARCH]`, so it files under the sect and not
    under the Age 0 unit. **The building an ability conjures files with the
    ability**, not under `Buildings/`: the Healing Ward's four
    `HealingWard*.cs` live in that same folder, because it exists only as the
    ability's payload and is not the sect's `[BUILDING]` slot (that is the
    Mending Hall).

  Each folder carries one `AbilityDefSO` plus its icon/VFX-prefab slots (the
  `AbilityCatalog` code seed is the runtime fallback). Sect data — god powers
  included — lives on `SectDefinition` SOs (`SectDatabase`); there is no JSON
  anywhere (2026-10-03). The generic ability **engine** is no
  longer under `Scripts/` at all: see the next bullet.
- **`TechTree/` holds only what the player directly interacts with** — buildings,
  units, research and abilities. It is a CONTENT branch, not a code branch.
  Game systems that merely happen to act on that content live elsewhere; the
  Presentation pipeline used to sit at the TechTree top layer and was moved out
  on 2026-08-27 for exactly this reason. Do not add a system folder back under
  `TechTree/`.
- **AI is `Assets/GameSystems/AI/`, one folder per class** (2026-09-03).
  `Scripts/AI/` (state and policy) and `Scripts/Systems/AI/` (the ECS systems)
  were two halves of one domain; they are now 20 sibling folders, each holding
  `<Class>.cs` (plus its partials), `<Class>Config.cs` and `<Class>.asset` —
  the same shape `GameSystems/Presentation/Input/` uses. Namespace stays
  `TheWaningBorder.AI` and the tree compiles into Runtime through the
  `GameSystems/` asmref, so the move changed no assembly and no namespace.

  **138 tuning constants moved from code into those 13 assets** — think
  intervals, army sizes, resource reserves, radii, scoring weights. What did
  NOT move is the carve-out CLAUDE.md already had: array dimensions and loop
  resolution (`AIBudget.Categories/Resources`, `ThreatMaps.MaxFactions` and its
  fixed-point `DecayNum/Den`, `AIWallPlanner.Bearings`/`ShelterRunSamples`/
  `MaxCorridors`, `SimpleAISystem.BuildAngleSamples`) size data structures
  rather than tune behaviour, and stay `const`.

  **`AICommon/` is the AI's shared toolbox** (2026-09-03) — what SimpleAISystem
  shares with the endgame systems, one level above `AIEndgameCommon` (which is
  only what the two ENDGAME systems share). It holds the worker dispatch and
  idle-worker test, `IsUnitQueued`, `ToCost`, and `AIQueryCache` for the
  generic and runtime-typed query shapes. Every one of those was a copy-paste
  pair that had drifted; the worst had the endgame calling a worker "idle"
  while it carried an in-flight `BuildCommand`, so it re-dispatched workers
  SimpleAISystem had just sent somewhere else, in the same frame.

  **No AI code calls `EntityManager.CreateEntityQuery`.** All 104 call sites
  were per-tick, and each one permanently registers a query with the world —
  the leak `Core/CachedEntityQuery.cs` exists to prevent. They hold static
  `CachedEntityQuery` fields now (`QC_*` / `QT_*` per shape), with
  `AIQueryCache` covering the generic helpers (one query per constructed `T`)
  and the extractor's runtime-typed node query. Do not reintroduce a bare
  `CreateEntityQuery` in this tree.

  **The difficulty ladder is four assets**, not a switch (2026-09-03):
  `AISimpleDifficulty/Profiles/{Easy,Normal,Hard,Expert}.asset`, each an
  `AIDifficultyProfileSO`. They are deliberately NOT `IComponentConfig` — that
  contract is one asset per type and a designer wants one per TIER — so the
  single config `AISimpleDifficulty.asset` holds the four references and is
  what the catalog loads. `AISimpleDifficulty.GetProfile` is the only thing
  that converts the asset into the runtime struct.

  Three shapes a `const` supported that an asset field cannot, and how each is
  handled — do not "simplify" these back:
  - a **public const other classes read** becomes a `public static X => Cfg.x;`
    shim on the same class, so call sites are unchanged (8 of them).
  - a **const derived from another** (`WallMaxGapSpan = HubSpacing * 2f + 8f`)
    becomes a static property, since its input is now a runtime value.
  - a **default parameter value** must be a compile-time constant, so
    `AIEngagement.Assess(..., float radius = DefaultAssessRadius)` takes
    `float.NaN` as its literal default and resolves it in the body.

- **Nothing calls `EntityManager.CreateEntityQuery` on a repeating path.**
  `CreateEntityQuery` permanently registers a query with the world and matching
  one walks every archetype, so a call in `Update`, in an order helper, or in a
  per-unit loop bloats the registry until every later query AND every structural
  change crawls — the documented "skirmish starts smooth, sinks to 15 FPS"
  curve. 205 such call sites were migrated on 2026-09-03; the remaining 46 are
  either one-time setup (`OnCreate`/`Awake`) or genuinely disposed.

  The pattern is a `static readonly ComponentType[] QT_<shape>` beside a
  `static CachedEntityQuery QC_<shape>`, read as `QC_x.Get(em, QT_x)`. Two
  variants exist for what a plain static cannot hold: a **generic** helper
  needs one query per constructed `T`, so the cache is a nested
  `static class Foo<T>` (statics in a generic class are per-type —
  `AIQueryCache`, `CommandRouter.TaggedFaction<T>`, `BuildingFactory.FactionBuildings<T>`);
  a **runtime-typed** query is keyed (`AIQueryCache.NodeAt`).

  **Never `Dispose()` a cached query.** It is shared, so disposing kills it for
  every later caller — an `ObjectDisposedException` out of
  `ToComponentDataArray`. Sites that legitimately disposed their own
  freshly-created query were left alone rather than converted.

  An `EntityQueryDesc` with `All` + `None` is the same query as the array form
  with `ComponentType.Exclude<>()`, which is why those converted too.

- **`Assets/GameSystems/` is where a game system lives** — code that acts on
  TechTree content without being content itself. Two of them today:
  `Presentation/` and `Abilities/`.
- **The ability engine is a game system**: `Assets/GameSystems/Abilities/`
  holds the whole generic engine — `AbilityRuntimeComponents`,
  `AbilityEffectExecutor`, `AbilityDamageHooks`, `AbilityAssignment`,
  `AbilityQuery`, the two ECS systems (`AbilityAuraSystem`,
  `AbilityLifecycleSystem`) and the spell-VFX authoring layer in `Vfx/`
  (namespace `TheWaningBorder.Abilities.Vfx`). Moved out of
  `Scripts/{Abilities,Systems/Abilities}/` on 2026-08-27. The whole folder is
  one namespace, `TheWaningBorder.Abilities` — the two systems used to declare
  `TheWaningBorder.Systems.Abilities`, which matched no folder once
  `Scripts/Systems/Abilities/` was gone. **`AlanthorCombatPassiveSystem.cs` at
  `Civs/Alanthor/` still declares that dead namespace** and is the last file
  that does; it is the namespace-lies trap, not a surviving folder.
  **The ability DATA MODEL went the other way**, to
  `GameData/TechTree/Shared/Abilities/` — `AbilityCard.cs` (the card shape +
  `AbilityEffectKind`) and `AbilityCatalog.cs` (the card library and its code
  seed), next to the `AbilityDefSO` / `AbilityCatalogSO` already there. The
  split is the same one the whole tree uses: what an ability *is* is content,
  what *runs* it is a system. Adding an ability that reuses existing effect
  kinds touches only the GameData side.
- **The UI is its own assembly inside `GameSystems/`** (2026-08-28): UI and
  Input are `Assets/GameSystems/Presentation/`. The rest of `GameSystems/` is
  **not** "simulation only" — `Audio/MusicManager` and the
  `Navigation/Debug/` overlays are player-facing MonoBehaviours in Runtime on
  purpose. The line that moved was the UI, not everything the player perceives.
- **Rendering is a game system**: `Assets/GameSystems/Rendering/{Spawn,Buildings,Units,Border,Vfx,Procedural}/`
  holds the shared visual pipeline (PresentationSpawnSystem core,
  EntityViewManager, all-building/all-unit visual systems), in namespace
  `TheWaningBorder.Rendering`, compiled into Runtime by the asmdef at the
  `GameSystems/` root.
- **UI + Input are `Assets/GameSystems/Presentation/`**, the
  `TheWaningBorder.Presentation` assembly, namespaces `TheWaningBorder.UI.*` /
  `TheWaningBorder.Input`. Its own `.asmdef` sits at that folder and **overrides
  the parent `GameSystems/` Runtime asmdef** — that nesting is what keeps UI+Input a
  SEPARATE assembly rather than being swallowed into Runtime, which is the only
  thing stopping simulation code from referencing the UI again.

  **The two "Presentation" things are now one.** Until 2026-08-28 the ECS visual
  pipeline sat in `GameSystems/Presentation/` under namespace
  `TheWaningBorder.Presentation`, while an ASSEMBLY of that same name lived at
  `Assets/GameSystems/Presentation/` holding UI+Input — a name meaning two
  unrelated things. The ECS half was renamed folder AND namespace to
  `Rendering` (76 files) and UI+Input took the freed name. Do not reintroduce a
  `TheWaningBorder.Presentation` namespace.

  Note the namespace still does not match the folder for the **34 entity-visual
  files** that declare `TheWaningBorder.Rendering` from inside their entity's
  own `GameData/TechTree/` folder. That is the co-location rule winning over
  folder/namespace symmetry on purpose, not drift.
  Entity-specific visuals still live in that entity's TechTree folder — including
  the `PresentationSpawnSystem.<Entity>.cs` partials (Vault of Almierra,
  Alanthor Wall, Border LargeNode, and the ResourceNodes — the Smelter's went
  with the Smelter). They
  MUST stay in the runtime assembly: a partial class cannot span assemblies.
- **Shared art the presentation code paints with** lives at
  `Assets/GameData/Art/{Atlases,Placeholders}/` — the building texture atlases
  (referenced by FBX importer material remaps, not by prefabs) and the six
  `PLACEHOLDER_*.mat` materials used by the procedural placeholder visuals. Art
  belongs under `GameData/`, never under `Assets/GameSystems/` or `Assets/GameSystems/`.
- **Resource nodes follow the same convention**: `Assets/GameData/TechTree/ResourceNodes/{VeilstoneOutcropping,VeilsteelDeposit,IronDeposit}/` carry each node's factory, bootstrap, map marker and visual code (the veilstone gem-cluster prefab cache lives in VeilstoneOutcropping and is shared by the well and veilsteel visuals). The branch is named `ResourceNodes`, **not** `Resources`, on purpose: a folder called `Resources` anywhere in `Assets/` is a Unity magic folder, so every asset under it would be force-included in builds and `Resources.Load`-able. Do not rename it back.
- **The nodes' look is one painted set on every map (2026-12-25, Art_Direction.md §6.7)**: supplies, iron and veilstone in four versions for each of four lands (`NodeLand`), with the map's weather on them. `ResourceNodes/ResourceNodeVisual.asset` says which map wears what: **a new map gets a row there** if a clear forest does not suit it. `ResourceNodeVisual.cs` is the view, `ResourceNodeArt.cs` the land, weather and materials at a place; the visual code in the node folders only runs when a land's set is missing (and for the curse's well, which shares the gem clusters). New art goes in through `Waning Border > Art > Resource Nodes: Import Art And Build Sets`.
- **The Fortress and the Age 0 buildings are painted (2026-12-25, Art_Direction.md §6.8)**: Fortress (ruin, Shelter, three levels a culture), House, Barracks, Watch Tower, Temple of Ridan, Vault of Almiérra, palisade. **The look is approved: do not retune it.** **Their flags hang plain, in the player's colour, without a civilisation's sign (2026-12-26): keep the flags, never bring the four signs back.** Alanthor's stone wall, its towers, gates and emplacements at three levels and the two engines on them, follows it (`walls/`; an engine's view is `PaintedEngine`, not `PaintedBuilding`), and so does the stand-alone Battle Tower, made of the wall's parts (`walls/al_tower.py`): **all three of its levels are equally tall, a level only makes it more ornate**. Alanthor's Garrison, Archery Range, Royal Stable and Siege Yard, levels 1 to 3, follow it (made by `tools/blender/painted_buildings/production/`; approved 2026-12-26, not retuned either), and so do the House (`homes.py`), the Temple of Ridan and the Vault (`temple_and_vault.py`; **the Vault wears its Alanthor level 1 look in Age 0 already**, as the monument that ages a side up: the people's `vault` is shown nowhere), and the Guild, Mine, Farm and Market (`economy/`; Guild and Mine are built round their node and have to fit every version of it at every turn). **No Alanthor building has palisade parts or unfinished timber.** The four sects' buildings (Stonehold, Reliquary, Mending Hall, Treasury) and the Litharchs' five wards are crystal sculptures in their sect's colour (`sects/`; 2026-12-26): **no animals or figures, Renewal is green, a ward fills exactly its cell**; a ward's pulse (sculpture, wave, small crystals, sound) is `Sects/Shared/LitharchWards/WardPulseVfx.cs` + `.asset`, told by `SimSignals.Ward`, **and a common pulse stays calm**. Their prefabs are `<name>_Painted.prefab` next to the ones of before, with a `PaintedBuilding` on the root; `GameSystems/Rendering/PaintedBuildings/` shows them whole, breaking, going up and in ruins (presentation only), `Assets/Shaders/PaintedBuildings/` lays the paint on. They wear the land of `ResourceNodeVisual.asset`, so **a new map's row there dresses nodes and buildings alike**. New art goes in through `Waning Border > Art > Painted Buildings`; the models come from `tools/blender/painted_buildings/`; an id that begins with `age`, `al`, `fe`, `ru` or `site` is taken for a Fortress on the old stones (`PaintedBuildingModel.OnRuin`). How each one falls and goes up lies in `Resources/PaintedBuildings/`.
- **Arrows, the Siege Yard's engines and the unit skills' effects are ours (2026-12-26, Art_Direction.md §6.9-6.11).** **Neon blue means a unit's skill; a normal attack has no light and no trail.** A shape of light is never an object: add it to `SkillLight` in the frame it is to be seen and `UnitSkillVfx` draws them all instanced. A projectile says which skill shot it (`SkillShot`), and `ProjectileVisualSystem.Arrows.cs` gives it its trail and light. An engine of the yard moves and glows by `AetherEngine` (each number on `AetherEngine.asset`), never by `CatapultVisual`, which is the other cultures'. Models: `tools/blender/{siege_engines,unit_skills}/`, put into the game by `Waning Border > Art > Units > Author Alanthor Siege Engines` / `Author Skill Effects And Arrows`. **Light in a shader has to cover as well as add, or it cannot be seen on snow, and whatever a falloff is computed from must be `saturate`d: MSAA reads it outside thin triangles.**
- **A curse node is the resource node it grew on, taken (2026-12-27, Art_Direction.md §6.12). The look is approved: do not retune it.** Its view (`Border/SmallNode/CursedNodeVisual.cs` + `.asset`) finds that node's `ResourceNodeVisual`, stands in its place, hides it while it is shown itself and gives it back when it breaks; presentation only. The two entities stand a cell apart, so whatever is drawn at a curse node asks the view where it is seen (`CursedNodeVisual.TryGet`: `HeartAt`, `TipAt`, `BarAt`, `FootAt`), not the entity. New art goes in through `Waning Border > Art > Cursed Nodes: Import Art And Build Sets`, from `tools/blender/curse/nodes.py`; **a new land or version of a resource node needs its taken one**.
- **The curse's creatures are crystal, after the developer's own concept sheet (2026-12-27, Art_Direction.md §6.13). The look is approved: do not retune it, and never make animals or people of them.** Each is one mesh and one `CurseCreatureView`, without bones or Animator (`Border/Units/CreatureLook/`, numbers on `CurseCreatures.asset`; the motions are tables a shader reads); presentation only, by the simulation's clocks. Whatever hangs over one asks how high it is (`CurseCreatureView.TryTop`). The rules of their links (`CrystallingLinkSystem`, `VeilstingerLinkSystem`, `ProjectileSystem.Chain.cs`) and of the Godsplinter's one flight (`GodsplinterCombatSystem`) are in Curse_And_Shardroot.md, the numbers on `BorderSettings.asset`; **whoever changes those measures again what links are worth** (`crystallingLinkWorth`, `veilstingerLinkWorth`: waves and the AI go by them; `duel` of the Curse Look Probe). **Veilstinger and Godsplinter have no `AttackCooldown` on purpose**: with one, the melee system fights with them too. New art goes in through `Waning Border > Art > Curse Creatures: Import Art`, from `tools/blender/curse/` (CREATURES.md).
- **The riders of the Royal Stable, the Alanthor's Litharch and both Workers are ours (2026-12-29, Art_Direction.md §6.14).** Riders and Litharch are the developer's own models. The Workers are one man in two dresses, tattered with unkempt hair in Age 0, a tailored waistcoat and a cap for the Alanthor; **never give him a cowl, a beard or a pickaxe back, and keep his clothes in the player's colour**. He is sculpted by `tools/blender/worker/` on MakeHuman's base human (CC0) **with the Spearman's build** (developer: "make it match the spearman"; a Worker of true proportions looked thin and small-headed among the soldiers), two meshes under a `LODGroup` (the Ledger's triangle counts) and normal maps: **change `pose.py` (his build), `man.py` and `paint.py` there, hold him against the Spearman (`measure_both.py`, `beside.py`), and never model his face freehand** (that was rejected as cartoonish). A rider and his horse are ONE skeleton with one Animator (`MountedRider` is King Lexor's alone). `RiderAndWorkerAuthor.cs` (`Waning Border > Art > Units > Author Riders, Litharch and Workers`) writes their materials, controllers and prefabs from what `tools/blender/riders_and_workers/` (riders, Litharch) and `tools/blender/worker/` (Workers) make: change them there, not in the prefab. `WorkerRagged.controller` is the Age 0 Worker's; `Worker.controller` still drives the Slave and the Tinker. **The Runai's Worker is the same man in the clothes of the desert, and his sling and the scouting balloon are ours too (§6.15): `tools/blender/runai_units/`, then `Author Runai Worker` / `Author Scouting Balloon`.** A shooter whose prefab carries a `UnitShotClip` looses at the second it says, which has to be the picture its movement was made with.
- **Every entity stat comes from the SO. Factories hold no numbers.** A factory
  reads `TechCatalog.Unit(id)` / `TechCatalog.Building(id)` — never-null
  accessors — and assigns straight from the def:

  ```csharp
  var def = TechCatalog.Unit("Spearman");
  float hp = def.hp;
  float radius = def.radius;
  ```

  **Do not reintroduce a `private const float DefaultHP = 800f` ladder, and do
  not write `if (def.hp > 0) hp = def.hp;`.** That guard is a magic number in
  disguise: it makes the SO authoritative only when it happens to be filled in,
  and a C# constant authoritative — silently — whenever it is not. 74 factories
  carried that pattern until 2026-08-27; 50 stat fields were living in code
  where no designer could find them, and the Caravan's SO had drifted a full
  rebalance behind the constants that actually shipped.
  A missing or zero stat is a DATA bug, caught loudly at load by the stat audit
  in `TechCatalog.ValidateCrossReferences()`, not a runtime branch in 74 files.
  `UnitDef` gained `radius` / `aimTime` / `healRange`; `BuildingDef` gained
  `buildTime` / `populationProvided` / `suppliesPerTick` / `suppliesInterval` /
  `maxIron` / `maxVeilstone` / `segmentHp` / `segmentLineOfSight`, so there is a
  home for every number a factory used to hold.
  Genuinely engine-side constants still belong in code — projectile aim
  handling, steering, lockstep timing, AI patrol caps. The test is whether a
  designer would ever want to tune it per entity.
- **Inspector chrome comes from an SO too. No `[Header]` / `[Tooltip]` in
  source.** A field's section label and hover text are DATA, filed in an
  `InspectorMetadataSO` at `Assets/GameData/InspectorMetadata/` (three assets,
  split by area — Scripts / GameSystems / GameData), keyed by `Type.FullName`
  plus field name. 467 attributes across 68 files were migrated out on
  2026-09-01; the same reasoning as the stat rule above applies — documentation
  a designer reads does not belong interleaved with the code, and being
  editor-only these strings no longer ship in the player build at all.

  The drawing side is `Assets/GameSystems/Editor/Inspector/`, in
  `TheWaningBorder.Editor`: `MetadataInspector` registers as a catch-all
  `[CustomEditor]` for MonoBehaviour and ScriptableObject and injects the
  chrome. **The breadth is safe and deliberate** — a type with no authored
  entry falls through to `DrawDefaultInspector()`, which is exactly what Unity
  would have drawn, so vendor and package components are untouched, and
  anything with its own `[CustomEditor]` is more derived and still wins.

  Adding chrome for a new field = add a row to the SO. Nothing in the source.
  Two cases need more:
  - a nested `[Serializable]` type reached as a **list/array element** needs a
    `NestedMetadataDrawer` subclass (`NestedMetadataDrawers.cs`), because
    hand-drawing the list to reach its elements would cost the reorderable
    list UI. Four exist today.
  - a nested type held as a **single field** needs nothing — `MetadataInspector`
    recurses into it.

  `PlasterChannelDrawer` sits in its own `TWB.PlasterScenario.Editor` assembly
  rather than beside the other three, because its type pulls in
  Adobe.Substance and `TheWaningBorder.Editor` carries the release pipeline —
  if that assembly stops compiling, builds stop.

  **The one thing this loses:** an attribute moved with its field on a rename;
  an SO row does not, and nothing fails to compile when it is orphaned. Run
  `Waning Border > Inspector > Validate Metadata` after renaming a serialized
  field — it reports every entry that no longer matches code.
- **A component's VALUES come from an SO named after it, sitting beside it.**
  The chrome rule above was the first half; this is the rest. A configurable
  component carries no field initialisers at all — `public float panSpeed = 1f;`
  is the same magic number the factories were purged of, just wearing a
  MonoBehaviour. The numbers live in `<Component>.asset` in the SAME FOLDER as
  `<Component>.cs`, read through a `<Component>Config : ScriptableObject,
  IComponentConfig`.

  `CameraController` is the worked example (2026-09-01): 19 tunables moved to
  `Assets/GameSystems/Presentation/Input/CameraController.asset`, and the class
  reads them through `Cfg.<name>`, resolved once via
  `ComponentConfig.Require<CameraControllerConfig>()`.

  **`Require` has no fallback on purpose.** A missing config is a DATA bug,
  logged loudly, exactly as a missing stat is — never a silent code-side default.

  Loading mirrors `TechCatalog`: the config assets have to live beside their
  code, where `Resources.Load` cannot reach, so
  `Resources/ComponentConfigCatalog.asset` references them all and is the only
  thing in the magic folder. Rebuild it with
  `Waning Border > Component Config > Rebuild Catalog`, which also ENFORCES the
  naming — it reports any config whose asset is misnamed or not beside its class.

  **Three things are not config and must not move to the asset:**
  - a scene/runtime object reference the component adopts or creates
    (`CameraController.mainCamera`)
  - state computed at runtime (`worldMin`/`worldMax` come from the active
    Terrain in `Start`; they were public with placeholder defaults, and are now
    private)
  - **per-instance authored data.** The nine `MapMarker` subclasses
    (`PlayerStartMarker.faction`, `RegionSeedMarker.displayName`,
    `NatureRegionMarker.radius`, the five node markers) differ per object in the
    scene — that IS the data, and one shared asset per class cannot express it.
    The rule applies to components with ONE global instance, not to authored
    scene objects.
- **Technologies are SOs, filed under the building that researches them**: one
  `TechDefSO` per tech at `Age0/Buildings/<Building>/Research/<Tech>.asset` or `Civs/<Culture>/Buildings/<Building>/Research/<Tech>.asset` (a sect building's is at `Sects/<Sect>/Buildings/<Building>/Research/`)
  (e.g. `Civs/Alanthor/Buildings/ArcheryRange/Research/Fletching.asset`), carrying its costs,
  prerequisites, culture gate, level gate and both effect models. `TechTreeCatalog.asset` holds the
  references so they load without a magic `Resources/` folder. **There is no JSON at all**
  (2026-10-03): `Resources/TechTree.json` is deleted, for units, buildings and techs alike,
  and a missing SO or catalog entry is a loud load-time error.
  **`TechDefSO.minBuildingLevel` is the ONLY level gate on a tech** (decision 21) — no
  faction-age gate, no code table.
  **`TechDefSO.researchAt` is the single source of truth for the research host.**
  `TechCatalog.RebuildResearchLists()` derives every `BuildingDef.research[]` from it at
  load. Do not hand-author a building's research array -- set `researchAt` on the tech and
  move its asset into that building's `Research/` folder. The two used to be authored
  separately (the player grid read the building list, the AI read `researchAt`), and they
  disagreed; deriving one from the other is what keeps them honest.

- **A sect owns everything that is its own**: `Assets/GameData/TechTree/Sects/<Sect>/` holds that
  sect's `Abilities/` (mechanic systems + its components), `Units/<Unit>/` and
  `Buildings/<Building>/` — and the building keeps its `Research/` folder, so the sect's
  research rides along inside it:

  ```
  Sects/Antiquity/Abilities/SectAntiquityMechanics.cs
  Sects/Antiquity/Units/Lorekeeper/
  Sects/Antiquity/Buildings/Reliquary/Research/RoyalIndex.asset
  ```

  Sect-to-unit mapping is `SectConfig.UnitIdFor` — the file tree follows it, never the
  reverse. Three things sit outside the twelve sect folders on purpose:
  `Sects/Shared/` (`SectBuilding`, `SectUnitSpine`; the chapels were removed 2026-11-18,
  decision 80),
  `Sects/Cultures/{Alanthor,Feraldis}/` (culture-wide sect code, including the Feraldis
  blood-pool layer — sects group four per culture, so a culture folder in the roster reads
  like a 13th sect), and `Sects/*.cs` (`SectConfig`, `SectAdoption`, `SectQuery`,
  `SectLeverEffects`, `SectInfo`, `SectDefinition`, … — set-level, one level above).
  `Sects/Retired/` parks units of sects that no longer exist but are still registered in
  `UnitFactory`. Nothing sect-related remains in `Scripts/`.
- **The curse's code is all under `Buildings/Border/`**: set-level components/settings/construction/death-drop at the root, well code in `LargeNode/` (factory, bootstrap, marker, node-state, verb/victory/income systems, extinction), pocket code in `SmallNode/` (factory, bootstrap, marker, pocket system). The map-wide veil *field* simulation stays in `GameSystems/Border/` — it is a grid, not a structure. **Cursed ground (`CurseGround/`) is kept in irregular triangles, not in the build grid's squares (2026-12-26, `CurseLattice.cs`)**: ask `CurseGroundSystem.IsCursed(x, z)`; there is no cell (x, y) any more.
- All player commands route through `Core/Commands/CommandRouter.cs`

### Managed (MonoBehaviour)
- **UI is four folders, one meaning each** (2026-08-28; `Menus/` left on
  2026-09-03). `GameUI/`, `HUD/` and
  `Panels/` were consolidated: they were not three views of one thing, they were
  three different things with names that hid it — `Panels/` held almost no
  panels (6 of 7 files were the 2,700-line `EntityExtractors` view-model layer)
  while the real panels sat in `GameUI/Panels/`, and `HUD/` mixed world-space
  overlays with screen widgets.

  | Folder | Namespace | Holds |
  |--------|-----------|-------|
  | `UI/Skin/` | `TheWaningBorder.UI.Skin` | the looks and what panels are made of: `UISkin(s)`, `UISkinDirector`, `Kit` (windows, trays, cells, buttons, fields, lists) and the pieces that change over by themselves (docs/Design/UI_Skins.md) |
  | `UI/Ingame/` | `TheWaningBorder.UI.Ingame` | the in-match screen interface — GameUIManager/Catalog, `Dock/` (the bottom panel: stores, selection card, portraits), tooltip, cursor hint, tutorial, `FieldGuide/` (the rules in short pages, opened from the pause menu; words in `FieldGuidePages.cs`, what the game can tell itself is read from it), clock, stats board, floating health bars & damage numbers, and `Panels/` |
  | `UI/World/` | `TheWaningBorder.UI.World` | things drawn ON the world — build footprint & grid, ground targeting, movement lines, rally points, unit indicators, placement overlay |
  | `UI/Data/` | `TheWaningBorder.UI.Data` | entity → view-model. `EntityExtractors.*` and `BuildingActionLayouts`. No rendering |
  | `UI/Common/` | `TheWaningBorder.UI.Common` | helpers, the scale of the HUD (`HudCanvas`), the colours of world overlays, and `SimSignalPump` (the sim→UI bridge, which is not a widget). The IMGUI theme `Styles.cs` is gone (2026-12-26) |

  **No panel has a prefab any more (2026-12-26): every one builds itself from
  `Kit`.** `GameUIManager` puts the components on named objects (the tutorial
  finds and hides them by those names). What is left of the old Synty panels —
  the prefabs under `Scenes/Menus/GameUI/`, the `GameUI.unity` staging scene and
  `tools/sync_gameui_prefabs.py` — is unused and may be deleted.

  **The code of a panel that once had a prefab still lives where the prefab was**
  (2026-09-01), `Assets/GameData/Scenes/Menus/GameUI/<Feature>/`, and that tree carries a
  `TheWaningBorder.Presentation.asmref` so the binders compile into the UI
  assembly. Without that asmref they would land in Assembly-CSharp, which
  nothing references — `GameUIManager` could not see them.
  There: `Minimap/`, `Religion/`, `ActionsPanel/` (the dock's two trays), `HeroBar/`,
  `Notifications/`, `PlanningMode/`, `SelectionBox/`, `SelectionHeader/`
  (BuildingUpgradeAction). `UnitStats` / `UnitRoster` became `UI/Ingame/Dock/`.
  They keep namespace `TheWaningBorder.UI.Ingame` — co-location wins over
  folder/namespace symmetry here, exactly as it does for the 34 entity-visual
  files that declare `TheWaningBorder.Rendering` from inside `GameData/TechTree`.
  **`UI/Menus/` finished that journey and is gone** (2026-09-03). Every
  front-end screen has an authored scene, so all 19 files graduated to
  `Assets/GameData/Scenes/Menus/<Screen>/` beside the `.unity` that hosts
  them — the same one-folder-per-thing shape the TechTree uses for units and
  buildings:

  ```
  Scenes/Menus/
    MainMenu/       MainMenu.unity + MainMenuScreen, SavedGamesScreen,
                    PlayerNamePrompt, ShipGateMenuTrim, TutorialMenuItem
    SkirmishMenu/   SkirmishMenu.unity + SkirmishPanel
    MultiplayerMenu/MultiplayerMenu.unity + MultiplayerPanel
    SettingsMenu/ TutorialsMenu/ ScenariosMenu/   the same
    Shared/         MenuStage (title, ground, back, go: every screen stands on
                    it), LoadingScreen, BriefingList, and Lobby/ — what BOTH
                    lobby screens use (LobbyMapPane, LobbyRoster,
                    LobbyOptions, ColorPickerPopup, MapPreviewWidget)
    GameUI/         in-match panels, see above
  ```

  **A menu scene holds a camera, an EventSystem and ONE object with the screen's
  script; the script draws the rest** (2026-12-26). Nothing is authored in the
  scene any more. The entries of the main menu keep their old object names
  (`Menu_Item_Skirmish` …): the headless menu test presses them by name.
  Namespace stays `TheWaningBorder.UI.Menus`, per the co-location rule above.

  **The screen folder is `Ingame/`, NOT `Screen/`.** `TheWaningBorder.UI.Screen`
  was tried and reverted: it shadows `UnityEngine.Screen`, so `Screen.width` /
  `Screen.SetResolution` stop resolving anywhere the namespace is in scope. Do
  not reintroduce it.
- Input handling in `Input/RTSInputManager.cs` and `Input/SelectionSystem.cs`
- Camera in `Input/CameraController.cs`

### Assemblies
| Assembly | Root | Contains |
|----------|------|----------|
| `TheWaningBorder.Runtime` | `Assets/GameSystems/` (its asmdef) + `GameData/TechTree/` via asmref | the simulation, rendering, abilities and all content. **References nothing of ours.** |
| `TheWaningBorder.Presentation` | `Assets/GameSystems/Presentation/` (+ `GameData/Scenes/Menus/` via asmref) | `UI/` and `Input/`, mutually dependent so one assembly. Its asmdef overrides the Runtime asmdef above it. → Runtime |
| `TheWaningBorder.Bootstrap` | `Assets/GameData/Bootstrap/` | wiring; the only layer allowed to know about everything. **Moved out of `Assets/Scripts/Bootstrap/` on 2026-10-30**, one folder per concern (`Match/`, `Economy/`, `AI/`, `Headless/`, `Launcher/`, `Scenarios/`). → Runtime, Presentation |
| `TheWaningBorder.Editor` | `Assets/GameSystems/Editor/` | editor tooling: build pipeline, map builders and bakers, art authoring. → Runtime |

**The dependency arrows only point one way, and the compiler now enforces it.**
Simulation code cannot reference the UI: it posts to `Core/SimSignals` (notices,
minimap pings, match end) and `UI/Common/SimSignalPump` drains that each frame.
Screen facts the sim genuinely needs — is the loading overlay up, is a building
being placed, what is selected — are PUBLISHED down into `Core/PresentationState`
by their owner, never read up out of the UI.

Two traps this split exposed, worth knowing before adding code:
- `internal` is per-ASSEMBLY. `AgeUpSystem`'s transform helpers were internal and
  became invisible to `StartAgePromoter` the moment Bootstrap moved out.
- A namespace can lie about which assembly a type is in. `VictoryConditionSystem`
  sat in `GameSystems/Core/Match` (Runtime) declaring `namespace TheWaningBorder.UI.HUD`,
  so a content file needed `using TheWaningBorder.UI.HUD` to reach a Runtime type.
  Keep the namespace matching the folder.

`TheWaningBorder.Editor` is `includePlatforms: ["Editor"]`, so editor code can
no longer reach a player build and **needs no `#if UNITY_EDITOR` guard**. That
guard used to be the only thing keeping `UnityEditor` out of the shipped
assembly, because the `Editor/` folder convention does NOT apply inside an
asmdef — it still doesn't, anywhere else in the tree, so a new editor-only file
placed outside `Assets/GameSystems/Editor/` still needs the guard.

**The release pipeline lives in this assembly**: `tools/release.ps1` drives
`-executeMethod TheWaningBorder.EditorTools.PlayerBuild.Build`, which calls
`MapSceneSync.ScenesForPlayerBuild` for the ship gate. If it fails to compile,
builds stop.

### Namespaces
- `TheWaningBorder.AI` - AI brain, managers, behaviors
- `TheWaningBorder.Economy` - FactionResources, FactionEconomy, SuppliesIncome
- Global namespace - ECS components (CoreComponents, UnitComponents, etc.)

## Naming Conventions
- ECS marker components: `XxxTag` (e.g., `HallTag`, `WorkerTag`)
- ECS stateful components: `XxxState` (e.g., `MiningState`)
- Commands: `XxxCommand` (ECS component) + `XxxCommandHelper` (static helper)
- Building tags: `HallTag`, `BarracksTag`, `GathererHutTag`, `HutTag`
- Factions: enum `Faction` (Blue=0 .. White=7)
- Cultures: `Cultures.None / Runai / Alanthor / Feraldis`

## Key Design Decisions (Do Not Change)

> **Nobody gathers (2026-10-03).** [docs/Design/Regions.md](docs/Design/Regions.md)
> §4 removed worker gathering, and the code followed: there is no Miner and no
> Builder — ONE economy unit, the **Worker, which only builds** (and repairs).
> Income is territory: each held slot pays a trickle, and an extractor on it
> (Gatherer's Hut, Mine, Veilstone Mine, Alanthor Trading Outpost) pays its
> SO's slot-income ladder; the capital pays its own SO income
> ([Veilstone_Economy.md §5](docs/Design/Veilstone_Economy.md)).

- **Input reads intent; it does not issue orders** (2026-09-01).
  `RTSInputManager` was 1,285 lines of which ~600 were not input at all — what
  a click MEANS for the selection (attack / heal / build / repair / purify /
  corrupt / convert / patrol / formation / waypoints), plus which units are
  capable of what and who owns them. That is simulation knowledge, it routes
  through `CommandRouter`, and it now lives with it:
  `GameSystems/Core/Commands/Issuing/SelectionOrders.cs` in **Runtime**.
  The input layer decides THAT an order was given and what it was aimed at,
  then hands the target over. Runtime never learns about `SelectionSystem` —
  the selection arrives as a delegate the input layer supplies.
  `RTSInputManager` is 738 lines and reads no gameplay rules.
- **The camera is `Presentation/CameraRig/`, namespace `TheWaningBorder.CameraRig`.**
  Not `Camera`: `TheWaningBorder.Camera` shadows `UnityEngine.Camera` wherever
  it is in scope — the same trap as the reverted `TheWaningBorder.UI.Screen`.
  `GameCamera` was folded into `CameraController` once it was only forwarding
  (four of its nine members had no callers at all); the static API is a
  `#region Static API` at the top of the class.
- **Screen facts are read from `PresentationState`, never up out of a panel.**
  This is written down twice already and was still being violated:
  `CameraController`, `RTSInputManager` and `SelectionSystem` each read
  `WorkerCommandPanel.IsPlacingBuilding` directly, while
  `PresentationState.PlacingBuilding` — written faithfully by that same panel —
  had zero readers. All three now read the published fact. `RTSInput.cs` held a
  third copy of the same flag and is deleted: 8 of its 11 members had no callers.
- **No scene ships a camera. The camera rig creates its own** (2026-09-01).
  `CameraController.InitializeCameraRig` has ONE path: it always makes the
  camera and its AudioListener. It used to adopt `Camera.main` when the scene
  had one, which was the path 35 of the 38 boot-path scenes actually took —
  every scenario plus Veilmarch and Sundered Reach all carried a stock
  `File > New Scene` camera. Those 35 have been stripped; a surviving
  `Camera.main` is now a logged error and is destroyed, because adopting it
  silently gives two rendering cameras and Unity's "2 audio listeners" warning.
  Menu scenes keep their cameras — they never call `GameCamera.Ensure()`, whose
  only caller is `GameBootstrap`.
- Player color does NOT change on culture selection
- Income is credited straight to the faction bank by the territory / extractor
  tick — there are NO carrying workers, NO gathering and NO dropoff buildings
- Workers only build and repair; local player workers need an explicit order,
  AI workers find sites on their own
- Workers auto-chain to nearby unfinished structures within LOS
- Shift+click stays in building placement mode for repeated placement

## Development Workflow

### Branch Strategy
- `main` - stable, reviewed code only
- `develop` - integration branch for features
- `feature/<name>` - new features (branch from develop)
- `fix/<name>` - bug fixes (branch from develop)
- `refactor/<name>` - code restructuring (branch from develop)

### Commit Message Format
```
<type>(<scope>): <short description>

<optional body>
```
Types: `feat`, `fix`, `refactor`, `docs`, `test`, `chore`
Scopes: `ai`, `combat`, `economy`, `ui`, `input`, `movement`, `building`, `mining`, `multiplayer`, `world`, `core`

### Before Committing
1. Ensure no compile errors (check for missing references, namespace issues)
2. Verify ECS component changes don't break SystemBase queries
3. Check that new components are registered in appropriate bootstrap files
4. Test that UI panels still render correctly after changes

## File Map (Key Files)
| Domain | Key Files |
|--------|-----------|
| Commands | `Core/Commands/CommandRouter.cs` |
| Economy | `Economy/FactionEconomy.cs`, `Economy/FactionResources.cs` |
| Income | `Systems/World/TerritoryIncomeSystem.cs` (slots, extractors, capital) |
| Construction | `Systems/Work/BuildingConstructionSystem.cs` |
| Combat | `Systems/Combat/TargetingSystem.cs`, `Systems/Combat/MeleeCombatSystem.cs` |
| AI | `GameSystems/AI/AIBrain/AIBrain.cs`, `GameSystems/AI/SimpleAISystem/` |
| Input | `Input/RTSInputManager.cs`, `Input/SelectionSystem.cs` |
| UI | `UI/Data/EntityExtractors.cs`, `UI/Ingame/Panels/BuildCommandPannel.cs` |
| Training | `Systems/Training/TrainingSystem.cs` |
| Factions | `Core/Settings/FactionColors.cs`, `Core/Settings/CultureConfig.cs` |

## What NOT to Modify
- Do not rename `BuildCommandPannel.cs` (known misspelling, kept for reference stability). It moved to `UI/Ingame/Panels/` on 2026-08-28 — the FILE NAME is what must not change, not its folder
- Do not change the global namespace of ECS components without updating all systems
- Do not modify `CommandRouter.cs` routing logic without reviewing all command types
- Do not add Unity packages without consulting the developer

## Agent Pipeline

This project uses a 4-agent development pipeline. Agent definitions are in `.github/agents/`.

### Quick Reference
| Command | What it does |
|---------|-------------|
| "process task: \<description\>" | Runs the full pipeline (intake → spec → code → review) |
| "create issue for: \<description\>" | Task Intake agent only |
| "write spec for issue #N" | Spec Writer agent only |
| "implement issue #N" | Coder agent only |
| "review PR #N" | Reviewer agent only |

### Pipeline: process task
1. **Task Intake** (`.github/agents/task-intake.md`) - Creates a labeled GitHub issue
2. **Spec Writer** (`.github/agents/spec-writer.md`) - Posts implementation spec as issue comment
3. **Coder** (`.github/agents/coder.md`) - Branches, implements, commits, creates PR
4. **Reviewer** (`.github/agents/reviewer.md`) - Reviews PR, approves or requests fixes
5. Coder ↔ Reviewer cycle (max 3 rounds) until approved

### Setup
The pipeline requires a GitHub PAT in `.env`:
```
GH_TOKEN=ghp_your_token_here
```

### GitHub API Pattern
Since `gh` CLI is not installed, use `curl` for all GitHub operations:
```bash
# Read token
GH_TOKEN=$(grep GH_TOKEN .env | cut -d= -f2)

# API calls
curl -s -H "Authorization: token $GH_TOKEN" \
  "https://api.github.com/repos/LuisMartinsGit/super_duper_twb1.2/..."
```

### Pipeline Checkpoints
The pipeline pauses for user confirmation after:
- Issue creation
- Spec posting
- PR creation
- Review completion
