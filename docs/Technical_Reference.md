# The Waning Border - Technical Reference

> ⚠ **This document describes what the code currently does.** It is a
> **runtime / code reference** — useful for tracing how a feature is wired
> today. For **game-design intent**, the canonical truth source is
> **[docs/Design/](Design/Overview.md)**. The Design folder supersedes anything
> in this document when they disagree (for example: the Vault interest
> rate, the religious-unit training level, the per-battalion upgrade
> model, the Glow economy, Runai's building roster, and the
> "transform-don't-replace" Gatherer's-Hut rules are all set by Design/,
> not by this file). Several numbers and behaviors here predate the
> 2026-05-19 design pass and are awaiting code alignment via
> [.deft/tasks/task-age0-techtree-alignment-065/](../.deft/tasks/task-age0-techtree-alignment-065/task.md).

> **Game data lives in the SO assets, not here (2026-10-03).** Every unit,
> building, level and tech stat is authored in
> `Assets/GameData/TechTree/**/*.asset` and loaded through `TechTreeCatalog`
> (`Assets/Resources/TechTreeCatalog.asset`, read by `TechCatalog`). There is
> no JSON fallback any more: `Resources/TechTree.json` was deleted on
> 2026-10-03. The browsable calculator `tools/calculator/TechTree.html` is
> generated from the SOs by `tools/gen_calculator.py`. This reference does
> not restate stat numbers (costs, HP, damage, ranges, times, population,
> footprints, income) for Age 0 and Alanthor content - **the SO wins**. The
> numbers that remain below are engine-side constants (lockstep timing,
> steering, query and camera details) or older Runai / Feraldis / curse
> tables that have not had their pass yet.

> Unity 6 (6000.0.37f1) | DOTS/ECS (Entities 1.3.14) | C# | Hybrid MonoBehaviour UI

---

## Table of Contents

1. [Architecture Overview](#1-architecture-overview)
2. [Resources & Economy](#2-resources--economy)
3. [Factions & Cultures](#3-factions--cultures)
4. [Units](#4-units)
5. [Buildings](#5-buildings)
6. [Combat Systems](#6-combat-systems)
7. [Movement & Pathfinding](#7-movement--pathfinding)
8. [AI Systems](#8-ai-systems)
9. [The Border Faction](#9-veilstone-border-faction)
10. [Visibility & Fog of War](#10-visibility--fog-of-war)
11. [Training & Population](#11-training--population)
12. [Construction](#12-construction)
13. [Religion & Sects](#13-religion--sects)
14. [Era Progression](#14-era-progression)
15. [Input & Commands](#15-input--commands)
16. [Multiplayer & Lockstep](#16-multiplayer--lockstep)
17. [UI Systems](#17-ui-systems)
18. [Presentation & Visuals](#18-presentation--visuals)
19. [Tech Tree Diagrams](#19-tech-tree-diagrams)
20. [Healing System](#20-healing-system)
21. [Spell & Ability System](#21-spell--ability-system)
22. [Pillage Economy](#22-pillage-economy)
23. [Research System](#23-research-system)
24. [Building Repair System](#24-building-repair-system)
25. [Command Queue & Patrol](#25-command-queue--patrol)
26. [Self-Destruct System](#26-self-destruct-system)
27. [Temple & Chapels](#27-temple--chapels)
28. [Population Sync](#28-population-sync)
29. [Victory Conditions](#29-victory-conditions)
30. [Influence & Territory Painting](#30-influence--territory-painting)
31. [AI Behaviors](#31-ai-behaviors)
32. [Terrain Generation](#32-terrain-generation)
33. [Game Bootstrap](#33-game-bootstrap)
34. [Building Footprints](#34-building-footprints)
35. [Rally Point System](#35-rally-point-system)
36. [Complete Sect System (4 Pillars x 12 Sects)](#36-complete-sect-system-4-pillars-x-12-sects)
37. [Unit Sandbox (balance-testing tool)](#37-unit-sandbox-balance-testing-tool)

---

## 1. Architecture Overview

### ECS Layer (Data-Oriented)
- **Components**: Global namespace in `Core/Components/` (CoreComponents, UnitComponents, BuildingComponents, ResourceComponents, CrystalComponents, FlowFieldComponents)
- **Systems**: `Systems/` organized by domain (Movement, Combat, Work, Training, Visibility, Presentation, Economy)
- **Entity Factories**: `Entities/Units/` and `Entities/Buildings/` create configured entities via ECB

### Managed Layer (MonoBehaviour)
- **UI**: IMGUI panels in `UI/Panels/` and `UI/HUD/`
- **Input**: `Input/RTSInputManager.cs`, `Input/SelectionSystem.cs`, `Input/CameraController.cs`
- **Presentation**: `Presentation/PresentationSpawnSystem.cs`, procedural generators
- **Managers**: FogOfWarManager, FlowFieldManager, EntityViewManager

### Command Flow
```
Player Input / AI Decision
        |
        v
  CommandRouter.cs  (single entry point)
        |
        +-- Singleplayer --> Execute immediately
        |
        +-- Multiplayer  --> LockstepManager queue
                                |
                                v
                          Deterministic tick execution
```

### System Execution Order
```
Input Systems
    -> CommandRouter
        -> Movement Systems (MovementSystem, FlowFieldManager, UnitSeparationSystem)
            -> TargetingSystem
                -> Combat Systems (Melee, Ranged, Building, Projectile)
                    -> DeathSystem
                        -> Economy Systems (Mining, Gathering, Income)
                            -> Training / Research Systems
                                -> Building Construction
```

### Key Files
| Domain | Files |
|--------|-------|
| Commands | `Core/Commands/CommandRouter.cs`, `Core/Commands/CommandTypes/*.cs` |
| Economy | `Economy/FactionEconomy.cs`, `Economy/FactionResources.cs`, `Economy/ResourceTickSystem.cs` |
| Mining | `Systems/Work/MiningSystem.cs`, `Systems/Work/VeilstoneMiningSystem.cs` |
| Construction | `Systems/Work/BuildingConstructionSystem.cs` |
| Combat | `Systems/Combat/TargetingSystem.cs`, `MeleeCombatSystem.cs`, `RangedCombatSystem.cs` |
| AI | `AI/Core/AIBrain.cs`, `AI/Managers/AIEconomyManager.cs`, `AI/Managers/AIBuildingManager.cs` |
| Movement | `Systems/Movement/MovementSystem.cs`, `FlowFieldManager.cs`, `FlowFieldGenerator.cs` |
| Pathfinding | `Systems/Movement/AStarPathfinder.cs`, `PassabilityGrid.cs` |
| Input | `Input/RTSInputManager.cs`, `Input/SelectionSystem.cs`, `Input/CameraController.cs` |
| UI | `UI/Panels/EntityInfoPanel.cs`, `UI/Panels/EntityActionPanel.cs`, `UI/Panels/BuildCommandPannel.cs` |
| Training | `Systems/Training/TrainingSystem.cs` |
| Veilstone | `Systems/Border/CrystalSpreadSystem.cs`, `BorderAISystem.cs` |
| Multiplayer | `Multiplayer/LockstepManager.cs`, `LockstepTypes.cs`, `LockstepBootstrap.cs` |
| Tech Tree | `Data/TechTree/TechCatalog.cs`, `Data/TechTree/TechTreeCatalog.cs`, `Resources/TechTreeCatalog.asset` (references every SO under `GameData/TechTree/`) |

---

## 2. Resources & Economy

### Resource Types

| Resource | Weight | Cap | Primary Sources |
|----------|--------|-----|-----------------|
| **Supplies** | 1x | 100,000 | Capital (Shelter / Fortress, its own SO income), Gatherer's Hut (slot-income ladder on its SO), trade caravans, wall compartments (Alanthor) |
| **Iron** | 2x | 100,000 | Iron deposits (mined by workers), passive building income |
| **Veilstone** | 3x | 100,000 | Creature cadavers (mined) |
| **Veilsteel** | 5x | 100,000 | Alanthor Trading Outpost in forge mode (see docs/Design/Veilstone_Economy.md) |
| **Glow** | 4x | 100,000 | Ley Line Nexus, special buildings |

### Iron Mining

| Parameter | Value |
|-----------|-------|
| Iron per deposit | 500 |
| Deposits per map | 12-20 |
| Gather interval | 2.0s per unit |
| Iron per gather | 1 (credited straight to the faction bank) |
| Gather range | 5.0 units |
| Auto-find radius | 10 units |

**Worker State Machine**: Idle -> MovingToDeposit -> Gathering -> (loop)

Mined resources are credited directly to the faction bank on each gather tick — workers never carry resources and there are no dropoff buildings. Workers auto-find new deposits near the depleted node. Player workers require explicit GatherCommand; AI workers auto-find.

### Veilstone Mining (Cadavers)

| Parameter | Value |
|-----------|-------|
| Veilstone per cadaver | 300 (default) |
| Gather interval | 1.5s per unit (credited straight to the faction bank) |
| Cadaver radius | 0.8 units |

Cadavers spawn when The Border creatures die. **Cadavers are destroyed when depleted** (unlike iron deposits).

### Veilsteel Production

The Alanthor Smelter (`Alanthor_Smelter`, the Forge) and the Crucible are
deleted, along with the worker ForgeSupplyOrder/ForgeStorage flow that fed
them. `SmelterTag` survives only on the Runai Veilsteel Foundry. Veilsteel is made
only by the Alanthor Trading Outpost in forge mode; see
[Veilstone_Economy.md](Design/Veilstone_Economy.md).

### Passive Income Buildings

| Building | Income | Interval |
|----------|--------|----------|
| Capital (Shelter / Fortress) | Supplies | Its own SO income (Fortress level SOs from age-up) |
| Gatherer's Hut, Mine, Veilstone Mine | Supplies / iron / veilstone | Slot-income ladder: `slotIncomePerMinute` on the building SO, overridable per level by `BuildingLevelDefSO.slotIncomePerMinute` (decision 34 moved the old code ladders here) |
| Custom buildings | IronIncome, CrystalIncome, VeilsteelIncome, GlowIncome | Per-minute -> ticks per-second |

Alanthor Guild Surveys are the deliberate exception that lets Alanthor huts
produce veilstone / veilsteel (research in
`Civs/Alanthor/Buildings/Guild/Research/`).

### Vault Banking (Vault of Almierra / Runai Vault)

- Interest rate: `interestPerMinute` on the Vault SO, replaced by the SO's `coffersRate` / `merchantChartersRate` / `sovereignBondsRate` once that banking grade is researched (highest wins), then scaled by each level SO's `interestMultiplier` (applies from L1 and grows with level)
- A lock timer follows each deposit/withdraw
- Simple, capped interest (decision 41, 2026-10-05): `StoredAmount += min(Principal, interestPrincipalCap) * rate * dt / 60`. `VaultStorage.Principal` is the stored amount as of the last deposit (`CommandRouter.VaultTransferDirect` re-bases it on deposit, zeroes it on withdraw); interest is never added to it, so nothing compounds, and stored amount above the SO's `interestPrincipalCap` earns nothing

### Trade Economy (Runai, 2026-12-30)

Rules: [Age_1_Runai.md § 3](Design/Age_1_Runai.md). Code: `Assets/GameData/TechTree/Civs/Runai/Economy/`,
numbers on `RunaiTradeSystem.asset` and the caravan's and its soldiers' SOs.

- **State.** `RunaiFleetSlot`, a buffer on the faction's bank entity: one element a caravan (the
  wagon, the post it drives to, whether the player named it, its cargo from the next loading on,
  the seconds until a lost one is replaced). `RunaiCaravan` on the wagon is the trip under way,
  `RunaiEscort` on a soldier names its slot.
- **`RunaiFleet`** (static): size and speed by research, `Road` / `Pay` / `PerMinute`, the choice of
  a road (`AutoPost`) and of a cargo (`AutoGood`), the player's orders (`IsValid` / `Execute`) and
  what the panels show (`TryDescribe`, `TryDescribeRoad`, `ExpectedPerMinute`).
- **`RunaiTradeSystem`**: the slots, the drive along `RoadGraphSystem`'s paths, loading and pay
  (`.Caravans.cs`), the soldiers and The Call (`.Escorts.cs`). Whatever has `TradeDriven` is moved
  and given its targets by this system alone; the targeting system leaves it be.
- **Orders** (lockstep `CaravanOrder`, `CommandRouter.IssueCaravanOrder`): cargo, post, own road, one
  more / one fewer on a cargo.
- **`CaravanLootSystem`**, before `DeathSystem`: an enemy player who destroyed a caravan is paid
  `lootShare` of its load, in the good it carried.

### Wall Compartment Income (Alanthor)

- Enclosed wall areas generate Supplies proportional to area
- Income pauses if any wall segment in the compartment falls

---

## 3. Factions & Cultures

### Faction Slots (8)

| Slot | Name | Color RGB | Role |
|------|------|-----------|------|
| 0 | Blue | (0.20, 0.55, 1.00) | Player |
| 1 | Red | (1.00, 0.20, 0.25) | Player |
| 2 | Green | (0.20, 0.90, 0.35) | Player |
| 3 | Yellow | (1.00, 0.85, 0.20) | Player |
| 4 | Purple | (0.80, 0.40, 1.00) | Player |
| 5 | Orange | (1.00, 0.55, 0.15) | Player |
| 6 | Teal | (0.20, 1.00, 0.95) | Player |
| 7 | White | (1.00, 1.00, 1.00) | The Border AI (always) |

Additional lobby colors: Pink, Brown, Black, Maroon (12-color pool total).

### Cultures (chosen at Era 2)

**Age-up**: by building the culture landmark. There is no "Advance to Era II" (`Research_Era2`) research any more. At age-up the starting Shelter automatically becomes the **Fortress** (same entity renamed, id `Fortress`, levels L1-L3) for every culture.

#### Runai - "The Veil Scholars"
- **Philosophy**: Preserve the Border, learn from it, pacify it
- **Playstyle**: Trade / Guerrilla / Tech
- **Aesthetic**: Arabic-influenced tents, sandstone, cyan-blue magic
- **Economy**: Trade routes between outposts; caravans auto-generate Supplies; distance bonus
- **Unique mechanic**: Mobile HQ (Thessara's Bazaar) with pack/unpack, 2 training queues
- **Colors**: Cyan (0.25, 0.75, 0.80) / Sandstone (0.76, 0.65, 0.45)

#### Alanthor - "The Iron Covenant"
- **Philosophy**: Exploit the Border for profit
- **Playstyle**: Economy / Defense
- **Aesthetic**: Medieval European stone, thick walls, forges
- **Economy**: Walled compartments generate income by enclosed area; income pauses if walls fall
- **Unique mechanic**: Wall hub/segment system
- **Colors**: Sage Green (0.55, 0.65, 0.50) / Warm Grey (0.45, 0.45, 0.42)

#### Feraldis - "The Ashborn"
- **Philosophy**: Destroy the Border through blood and fire
- **Playstyle**: Aggression / Magic Denial
- **Aesthetic**: Celtic/Viking, dark wood, totems, blood-red war paint
- **Economy**: Gatherer Huts persist into Era 2 (unique); Pillage mechanic (+15 Supplies + 1 Iron per non-military kill)
- **Unique mechanic**: Fiendstone Keep (2000 HP, +25% training speed aura, ranged attack); Longhouse batch training (5 or 10 units, -5% cost, -10% time)
- **Colors**: Crimson Red (0.70, 0.18, 0.15) / Dark Grey (0.28, 0.26, 0.24)

---

## 4. Units

### Unit Classification

| Class ID | Name | Examples |
|----------|------|----------|
| 0 | Melee | Swordsman, Spearman, Sentinel, Berserker |
| 1 | Ranged | Archer, Crossbowman, Skirmisher |
| 2 | Siege | Catapult, Ballista, Siege Ram |
| 3 | Support | Litharch |
| 4 | Magic | Golem Autark, Archivist Adept, Glassmark Arcanist |
| 5 | Economy | Worker, Caravan |
| 6 | Worker | Resource gatherers |
| 7 | Scout | Fast reconnaissance |

### Age 0 Units (Universal)

Stats are on each unit's SO (and in `tools/calculator/TechTree.html`); this
table only says where the unit lives and what is special about it in code.

| Unit (id) | Trained at | SO | Notes |
|-----------|------------|----|-------|
| Worker | Shelter / Fortress | `Age0/Buildings/Fortress/Units/Worker/` | Builds |
| Scout | Shelter / Fortress | `Age0/Buildings/Fortress/Units/Scout/` | Starts unarmed; Armed Scouts sets its damage for existing and newly trained Scouts |
| Militia (`Spearman`) | Barracks | `Age0/Buildings/Barracks/Units/Militia/` | The Age 0 line infantry. Age 0 is melee-only: there is no Age 0 Archer or Swordsman |
| Litharch | Temple of Ridan | `Age0/Buildings/TempleOfRidan/Units/Litharch/` | Healer (the Shrine of Ridan is gone) |

**Starting army** (`PlayerSpawnSystem`): 3 Workers, 5 Spearmen and 1 Scout
beside the capital, plus one finished House (`Hut`).

### Runai Culture Units

| Unit | HP | Speed | Damage | Range | LoS | Cost | Pop | Cooldown | Armor | Special |
|------|----|-------|--------|-------|-----|------|-----|----------|-------|---------|
| Spearman | 130 | 5.6 | 12 | 1.0 | 10 | 110S+30I+25C | 1 | 1.0s | Infantry Heavy | +50% vs Cavalry, Melee Def +2, Ranged Def +1 |
| Skirmisher | 95 | 6.0 | 15 | 5-11 | 15 | 95S+50I+25C | 1 | 1.3s | Ranged | Hit-and-run, Ranged Def +1 |
| Raider | 120 | 7.2 | 10 | 3-14 | 15 | 220S+100I+50C | 1 | 1.4s | Cavalry | Mounted archer, fires while moving |
| Catapult | 160 | 3.0 | 24 | 10-18 | 22 | (Siege Workshop) | 2 | 4.5s | Structure | AOE splash (radius 3.0), Siege Def +2 |
| Sand Ballista | 200 | 3.4 | 36 | 8-20 | 22 | 260S+120I+80C | 2 | 3.5s | Structure | Long-range siege, Siege Def +2 |

### Alanthor Culture Units

Stats are on the SOs under `Civs/Alanthor/`; the building level gate is the
unit SO's `minBuildingLevel`.

| Unit (id) | Trained at | Level gate | Weight tag |
|-----------|------------|------------|------------|
| Swordsman (`Alanthor_Swordsman`) | Garrison (the Barracks renamed) | L1 | Heavy |
| Spearman (`Alanthor_Spearman`) | Garrison | none | Light |
| Archer (`Alanthor_Archer`) | Archery Range | none | Light |
| Crossbowman (`Alanthor_Crossbowman`) | Archery Range | L2 | Light |
| Longbowman (`Alanthor_Longbowman`) | Archery Range | L3 | Light |
| Outrider (`Alanthor_Outrider`) | Royal Stable | L1 | Light |
| Cataphract (`Alanthor_Cataphract`) | Royal Stable | L3 | Heavy |
| Battering Ram (`Alanthor_BatteringRam`) | Siege Yard | L1 | Heavy |
| Catapult (`Alanthor_Catapult`) | Siege Yard | L2 | Heavy |
| Cannon (id `Alanthor_Trebuchet`) | Siege Yard | L3 | Heavy |
| Emplaced Ballista / Cannon (id `Alanthor_EmplacedTrebuchet`) | Emplacements on a stone wall (L2+ / L3) | - | Heavy |
| Ledger, King Lexor | Fortress | L2 / L3 | Light / Heavy |

Siege projectiles (Ballista / Catapult) still render at 2.5x arrow scale.

### Feraldis Culture Units

| Unit | HP | Speed | Damage | Range | LoS | Cost | Pop | Cooldown | Armor | Special |
|------|----|-------|--------|-------|-----|------|-----|----------|-------|---------|
| Berserker | 80 | 5.8 | 14 | 1.0 | 10 | 110S+20I+20C | 1 | 1.0s | Infantry Light | Cannot be healed (UnhealableTag), Melee +2 |
| Hunter | 90 | 5.7 | 16 | 0-8 | 12 | 90S+10I+20C | 1 | 1.2s | Infantry Light | MinRange=0 (never retreats) |
| Warboar Rider | 200 | 5.8 | 20 | 1.0 | 10 | 210S+80I+40C | 1 | 1.0s | Cavalry | Melee +1 |
| Siege Ram | 300 | 3.0 | 34 | 1.0 | 10 | 280S+140I+70C | 2 | 3.0s | Infantry Heavy | Melee +4, Ranged +2, Siege +6 |

### The Border Units (no population cost)

Crystalling, Veilstinger and Godsplinter: the numbers are on their SOs (`Border/Units/*/`), what they do is under "The curse's three creatures" below.

### Sect Units (12 total, one per sect, trained individually — never as battalions)

| Sect | Unit | HP | Speed | Dmg | Range | Cooldown | Armor | Key Trait |
|------|------|----|-------|-----|-------|----------|-------|-----------|
| Renewal | ScarGuard | 170 | 3.2 | 16 | Melee | 1.2s | Infantry Heavy | RapidMend self-heal ability |
| Antiquity | Golem Autark | 320 | 2.0 | 22 | 0-10 | 2.0s | Infantry Heavy | Magic damage, highest HP sect unit |
| Living Stone | StoneWarden | 200 | 2.8 | 10 | Melee | 1.4s | Infantry Heavy | HP tank (Melee +3, Ranged +2, Siege +1) |
| Veiled Memory | Archivist Adept | 110 | 3.5 | 14 | 0-14 | 1.6s | Ranged | Dispel ability, Magic +2 |
| Still Flame | FlameWarden | 150 | 3.8 | 15 | Melee | 1.1s | Infantry Heavy | Sanction (root 2s) |
| Quiet Vault | VaultKeeper | 140 | 3.5 | 12 | Melee | 1.3s | Infantry Heavy | Safeguard (damage reduction aura) |
| Mirror Rite | Glassmark Arcanist | 100 | 3.5 | 18 | 0-15 | 1.5s | Ranged | Highest magic damage, Magic +1 |
| Shard Judgment | Judicator | 160 | 3.4 | 16 | Melee | 1.2s | Infantry Heavy | Condemn mark. Melee +2, Ranged +1 |
| Ember Ash | Ashblade | 155 | 5.0 | 14 | Melee | 1.0s | Infantry Light | Very fast raider |
| Hollow Brand | Brandbreaker | 150 | 4.0 | 12 (Siege) | Melee | 1.5s | Infantry Heavy | Anti-structure (SiegeTag) |
| Flamewrought Chains | Chaincaster | 105 | 3.5 | 10 | 0-14 | 1.8s | Ranged | ChainBind (short root), Magic +1 |
| Unmaker's Grasp | Nullblade | 150 | 4.2 | 14 | Melee | 1.1s | Infantry Light | Anti-Veilstone (+6 vs magic), Magic +1 |

### Special Units

| Unit | HP | Speed | Damage | Pop | Behavior |
|------|----|-------|--------|-----|----------|
| Caravan and its soldiers | on their SOs | | | 0 | Driven by `RunaiTradeSystem` (Trade Economy, above); half the cargo to an enemy who destroys it |

---

## 5. Buildings

### Age 0 Buildings (Universal)

Every number (HP, cost, population, LoS, build time, footprint, income) is on
the building SO in `Assets/GameData/TechTree/Age0/Buildings/<Building>/`.

| Building (id) | Trains | Researches | Notes |
|---------------|--------|------------|-------|
| Shelter (Age 0) / Fortress (from age-up) (`Fortress`) | Worker, Scout; Alanthor also Ledger, King Lexor | Stone Tools, Armed Scouts; Alanthor also Iron / Veilstone / Veilsteel Tools, Mason Guild, Scouting Celestarii | The capital. Starting; buildable; locks its territory. Same entity renamed at age-up for every culture. Alanthor levels are `Civs/Alanthor/Buildings/Fortress/Fortress_Lvl1..3`. There is no Hall, King's Court or Town Hall; `HallTag` survives internally as the capital marker |
| House (`Hut`) | - | - | Housing. Opening cap = capital population + one House |
| Gatherer's Hut (`GatherersHut`) | - | none in Age 0 | Slot-income ladder on its SO. Alanthor's becomes the Guild (research in `Civs/Alanthor/Buildings/Guild/Research/`, still `researchAt: GatherersHut`); Feraldis raiding research is in `Civs/Feraldis/Buildings/RaiderCamp/Research/` |
| Barracks (`Barracks`) | Spearman (culture rosters by id prefix) | Conscription, Stone Weapons | Single training queue. Alanthor's is the Garrison (techs in `Civs/Alanthor/Buildings/Garrison/Research/`) |
| Mine / Veilstone Mine (`Mine`, `VeilstoneMine`) | - | Deep Shafts, Rich Seams (Mine) | Age 0 for every culture (`Age0/Buildings/Mine/`, `Age0/Buildings/VeilstoneMine/`). Alanthor Veilstone Mines become Trading Outposts at age-up |
| Palisade (`Palisade`, `PalisadeSegment`) | - | - | Timber wall on the shared hub/segment machinery (`PalisadeTag`); never joins a stone wall |

### Religious Buildings (Age 0, choose one)

| Building | Notes |
|----------|-------|
| Temple of Ridan | Costs Religion Points (see the SO / Religion.md). One per faction, no levels. Trains the Litharch and hosts the heal aura (`TempleHealSystem`). The Shrine of Ridan is deleted |
| Vault of Almierra | Banking: simple interest on the deposited principal up to the SO's `interestPrincipalCap`, at `interestPerMinute` (or the researched banking grade's SO rate), scaled per level. Deposit/withdraw with a lock timer |
| Fiendstone Keep | Training speed aura, ranged attack, Berserker conversion (values on the SO; Feraldis pass pending) |

### Runai Culture Buildings

| Building | HP | Cost | LoS | Trains | Special |
|----------|----|------|-----|--------|---------|
| Thessara's Bazaar | 2700 | 600S+200I+100C | 26 | Spearman, Skirmisher, Raider | Mobile HQ (pack/unpack). 2 training queues. +40 pop |
| Runai Vault | 1100 | 1500S+250I+200C | 20 | - | Banking (3% interest/min) with tariff synergy |
| Veilsteel Foundry | 1500 | 450S+120I+100C | 20 | - | Veilsteel crafting (20% loss factor) |
| Siege Workshop | 1100 | 320S+140I+60C | 20 | Sand Ballista | Siege unit training |

### Alanthor Culture Buildings

Numbers are on the SOs under `Civs/Alanthor/Buildings/`. Building levels are
`BuildingLevelDefSO` assets (`<Building>_Lvl1..3`) in the same folders; every
culture L1 is free at age-up.

| Building (id) | Trains | Notes |
|---------------|--------|-------|
| Fortress (`Fortress`) | Worker, Scout, Ledger, King Lexor | Levels `Fortress/Fortress_Lvl1..3`; research in `Fortress/Research/` |
| Garrison (the `Barracks` renamed) | Swordsman, Nobleman, Sentinel | Levels `Garrison/Garrison_Lvl1..3` |
| Archery Range (`ArcheryRange`) | Archer, Crossbowman, Longbowman | Levels `ArcheryRange/ArcheryRange_Lvl1..3` |
| Royal Stable (`Alanthor_RoyalStable`) | Outrider, Cataphract | |
| Siege Yard (`Alanthor_SiegeYard`) | Battering Ram, Catapult, Cannon | |
| Guild (the `GatherersHut` renamed) | - | Surveys / walls research in `Guild/Research/` |
| Trading Outpost (`Alanthor_TradingOutpost`) | - | Levels L1-L3 (`TradingOutpost_Lvl1..3`). Snaps to one of the four side slots (N/E/S/W) of a veilstone outcrop, up to four per outcrop, each further post there costing more (`outcropRampMultipliers`); buys veilstone or forges veilsteel. Trade cycle on `TradingOutpostSystem.asset`, scaled per post by its level's `tradeRateMultiplier` |
| Stone Wall (`Alanthor_Wall`, `Alanthor_WallSegment`) | - | Hub/segment wall; levels are `StoneWall/Lvl1..3/Wall_Lvl1..3`, sizes `WallShape.cs`; research Battlements, Shielded Ramparts; level 3 has a wall-walk |
| Ballista / Cannon Emplacement (id `Alanthor_TrebuchetEmplacement`) | Emplaced Ballista / Cannon | Converted from a stone wall section of L2+ / L3 (`minWallLevel` on the SO), without a worker |
| Watch Tower (`Alanthor_Tower`) | - | Garrison slots and arrow fire (values on the SO) |

The King's Court entity, the Smelter (`Alanthor_Smelter`) and the Crucible are
deleted. Mine and Veilstone Mine are Age 0 buildings for every culture.

### Feraldis Culture Buildings

| Building | HP | Cost | LoS | Trains | Special |
|----------|----|------|-----|--------|---------|
| Hunting Lodge | 1000 | 160S+20I | 18 | - | Upgraded Gatherer Hut (bonus near wildlife) |
| Logging Station | 1000 | 160S+20I | 18 | - | Upgraded Gatherer Hut (bonus near trees) |
| Fiend Foundry | 1300 | 200S+80I+30C | 18 | - | Veilsteel forging and weapons |
| Totem Tower | 900 | 120S+60I | 26 | - | 4 garrison slots. +25% attack on bloody ground |
| Longhouse | 1400 | 260S+100I | 20 | Berserker, Warboar Rider | Batch training (5/10 units, -5% cost, -10% time). +10 pop |
| Siege Yard | 1200 | 260S+120I+40C | 20 | Siege Ram | Siege training |

### The Border Buildings

| Building | HP | Radius | Defense (M/R/S/Mag) | Special |
|----------|----|---------|--------------------|---------|
| Veilstone Main Node | 5000 | 1.5 | +15/+15/+10/+10 | Central hive. Spreads border ground. Self-defense turret (30 dmg, range 20, 3 targets) |
| Veilstone Resource Node | 1500 | 1.0 | - | Spreads border ground. Generates veilstone income |
| Veilstone Enforcement Node | 1200 | 0.8 | - | Buff aura (12u): +3 Def, +2 Att, +15% Speed to veilstone entities |
| Veilstone Suppression Node | 1200 | 0.8 | - | Debuff aura (12u): -2 Def, -2 Att, -20% Speed to enemies |
| Veilstone Restoration Node | 1200 | 0.8 | - | Heal aura (12u): 5 HP/s to veilstone entities |
| Veilstone Turret Node | 1500 | 1.0 | - | Ranged turret: 25 magic dmg, range 18, 3 max targets, 2.0s cd |

---

## 6. Combat Systems

### Damage Types & Armor Types

**Damage Types**: Melee (0), Ranged (1), Siege (2), Magic (3), True (4)

**Armor Types**: Infantry Light (0), Infantry Heavy (1), Ranged (2), Cavalry (3), Structure (4), Structure_Human (5)

### Damage Modifier Matrix

|  | Infantry Light | Infantry Heavy | Ranged | Cavalry | Structure | Structure Human |
|--|---------------|---------------|--------|---------|-----------|----------------|
| **Melee** | 1.0 | 1.0 | 1.1 | 0.9 | 0.2 | 0.2 |
| **Ranged** | 1.1 | 0.9 | 1.0 | 0.8 | 0.15 | 0.15 |
| **Siege** | 0.6 | 0.8 | 0.8 | 0.7 | 3.0 | 2.4 |
| **Magic** | 1.1 | 0.9 | 1.1 | 1.0 | 0.5 | 0.45 |
| **True** | 1.0 | 1.0 | 1.0 | 1.0 | 1.0 | 1.0 |

### Defense Formula

```
effective_damage = base_damage * modifier[dmgType][armorType] * (1 - defense / (defense + 100))
```

Defense uses diminishing returns. The relevant defense stat is matched by damage type (e.g., Melee defense vs Melee damage).

### Height Advantage

| Parameter | Value |
|-----------|-------|
| HeightDamageScale | 0.04 (4% per unit of height) |
| MaxHeightBonus | +0.20 (+20% cap) |
| MaxHeightPenalty | -0.20 (-20% cap) |

### Veilstone Buff/Debuff Modifiers

Applied by Veilstone Enforcement and Suppression Nodes:
```
crystalMod = (1 + attacker_buff.AttBonus) * (1 + target_debuff.AttPenalty)
finalDamage = max(1, baseDamage * armorMod * defenseMod * heightMod * crystalMod)
```

### Melee Combat System

| Parameter | Value |
|-----------|-------|
| MeleeRange | 1.5 (+ target radius for buildings) |
| Default cooldown | 1.5s |

Flow: Validate target -> Check range -> In range: stop, apply damage on cooldown. Out of range: chase via DesiredDestination. Battalion members keep their target when out of range (BattalionSyncSystem repositions them via encirclement).

### Ranged Combat System (Archers)

| Parameter | Value |
|-----------|-------|
| Default MinRange | 10 |
| Default MaxRange | 25 |
| ArrowSpeed | 30 |
| AimDuration | Dynamic (longer at range) |

**States**: Too close (< MinRange) -> retreat. Optimal (MinRange-MaxRange) -> aim and fire. Too far (> MaxRange) -> chase. Battalion members do NOT retreat independently.

### Projectile System

**Arrows**: Quadratic Bezier curve, FlightDuration 0.8s, arc proportional to distance (`DefaultArcFraction`; `HighArcProjectile` overrides it per shot), HitRadius 0.8. Guaranteed hit if target alive. Siege projectiles (Ballista/Catapult) render at 2.5x scale for visual distinction.

**Lasers**: Straight line at constant velocity. Terrain collision check. Used by Veilstone buildings.

**AOE**: Splash damage within radius at impact point (Catapults, Godsplinters).

**The curse's darts** (`VeilstingerShot`, 2026-12-27): ordinary projectiles with a flat path. A dart can carry its own tag bonus (`ShotBonus`, read by `TagBonus.OfShot`) and can leap on from whom it hits (`ChainShot`, `ProjectileSystem.Chain.cs`).

### Building Combat System

| Parameter | Value |
|-----------|-------|
| ArrowSpeed | 25 |
| LaserSpeed | 55 |
| SpawnYOffset | Radius + 0.5 (taller buildings shoot higher) |

Buildings auto-target nearest enemies within range. Sorts by distance, fires at up to MaxTargets. Veilstone buildings fire lasers (Magic damage); others fire arrows (Ranged damage).

### Targeting System

| Parameter | Value |
|-----------|-------|
| MaxGuardDistance | 20 |
| GuardReturnThreshold | 2 |
| BattalionDefaultLeash | 25 |
| DefaultMeleeRange | 1.5 |

1. Creates GuardPoint (current position) and AttackCooldown (1.5s)
2. Processes user AttackCommands -> sets Target
3. Auto-acquire: idle units scan LoS for nearest enemy
4. Return to Guard: no enemies in LoS -> walk back to GuardPoint
5. Cleanup: removes stale AttackCommand components

### Death System

1. Tick death animations (DeathAnimationState.Timer)
2. Collect dead entities (Health <= 0, no BattalionLeader, no death animation)
3. Remove from battalions (dead members removed from leader's buffer)
4. Squadron cleanup (if battalion empty, kill leader)
5. Cleanup references (remove Target/AttackCommand from entities targeting the dead)
6. Destroy entities via ECB

---

## 7. Movement & Pathfinding

### Movement System

| Parameter | Value |
|-----------|-------|
| StopDistance | 0.5 |
| DefaultMoveSpeed | 3.5 |
| TurnSpeed | 8 rad/s (~460 deg/s) |
| MaxWalkableSlope | 0.55 |
| SlopeCheckStep | 1.5 |

**Pipeline**:
1. Command conversion: MoveCommand/AttackMoveCommand -> DesiredDestination + UserMoveOrder
2. Pathfinding: Flow Field (default) or A* (fallback)
3. Movement: step = min(speed * dt, distance). Passability + slope checks.
4. Stuck detection (3-tier): 1-5 frames retry, 6-30 frames perpendicular, 30+ cancel.
5. Terrain height snapping (cached per cell). Smooth rotation via slerp.

### Flow Field System

| Parameter | Value |
|-----------|-------|
| MaxCacheSize | 8 concurrent flow fields |
| MaxFieldsPerFrame | 2 (async throttle) |
| MaxSnapSearchCells | 25 |
| Direction lerp rate | 12.0 rad/s |

**Architecture**: LRU cache keyed by snapped destination cell. Async BFS generation on worker thread. NativeArray pooling for zero-allocation steady state. Grid version tracking detects passability changes.

**FlowFieldGenerator**: BFS from destination cell. Cost grid (1=passable, 255=blocked). Per-cell float2 direction. 8-directional with diagonal corner-cutting rules.

**FlowFieldLookup**: Burst-compatible. Flat NativeArray indexed by `slot_i * total_cells`. NativeHashMap for O(1) destination->slot lookup.

### A* Pathfinding (Fallback)

| Parameter | Value |
|-----------|-------|
| CardinalCost | 10 |
| DiagonalCost | 14 |
| MaxSnapSearch | 25 (spiral to passable) |

Per-unit waypoint following from AStarPathStore. Path simplification removes collinear intermediate points. Corner-cutting prevention on diagonals.

### Passability Grid

- Cell-based occupancy from terrain + buildings + obstacles
- PassabilityBuildingSync updates on placement/destruction
- Grid-aligned rectangular buildings with decal indicators

### Unit Separation System

| Parameter | Value |
|-----------|-------|
| PushForce | 8 |
| MinSeparation | 0.1 |
| UpdateInterval | 0.1s (10/sec) |
| CellSize | 3 (spatial hash) |

Spatial hashing via NativeParallelMultiHashMap. Reduces neighbor scan from O(n^2) to O(neighbors). Reduces push force for moving units to avoid jitter.

### Battalion System

**BattalionLeader**: Columns, Rows (formation grid), Spacing, LeashDistance.

**Sticky slot assignment**: Members keep Column/Row between frames. Reassign only on rotation > 30 deg, NeedsReassignment flag, or initial setup. Greedy nearest-slot matching.

**BattalionSyncSystem**: Computes slot world positions from leader pos + rotation. Handles obstacle avoidance (blocked members path toward leader). **Melee Encirclement**: When a melee battalion's leader has a living target within 8 units, members switch from grid formation to a ring around the target at melee range (1.5 + target radius + 0.3 buffer), allowing all members to engage simultaneously.

**BattalionLeashSystem**: Teleports members exceeding LeashDistance to slot.

---

## 8. AI Systems

### AI Brain

```
AIBrain {
    Faction Owner;
    byte IsActive;
    AIPersonality: Balanced | Aggressive | Defensive | Economic | Rush | TechBoom | Turtle;
    AIDifficulty: Easy | Normal | Hard | Expert;
}
```

The personality is a row of numbers on `Assets/Resources/AISettings.asset`
(`AISettingsSO.PersonalityBlock`: plan affinities, military floor, attack
threshold, risk, raiding, hut and production targets, age-up push, basics
appetite, tower / wall scales) -- see docs/Design/Game_AI.md § 3. The
difficulty is one of the four `AIDifficultyProfileSO` assets.

### AI Managers

| Manager | Responsibilities |
|---------|-----------------|
| **AIEconomyManager** | Tracks gatherer huts, workers, resource levels. Builds huts, assigns workers, manages economy |
| **AIBuildingManager** | Places buildings based on needs. Prioritizes the capital (Shelter / Fortress), Barracks, defenses. Respects passability |
| **AIMilitaryManager** | Spawns units by economic capacity. Organizes attack waves |
| **AITacticalManager** | Identifies threats. Plans attack routes. Attack vs defend decisions |
| **AIMissionManager** | High-level mission control. Multi-unit coordination |

### Shared Knowledge

```
AISharedKnowledge {
    EnemyLastKnownPosition, EnemyLastSeenTime, EnemyEstimatedStrength,
    KnownEnemyBases, OwnMilitaryStrength, OwnEconomicStrength,
    EnemyBasesSpotted, EnemyArmiesSpotted
}
```

### AI Tuning (Configurable Constants)

Extracted to `AITuning` class for per-difficulty adjustment. Controls build priorities, economy thresholds, aggression timing, and vault interaction logic.

---

## 9. The Border Faction

### Spread System

| Parameter | Value |
|-----------|-------|
| MainNodeTickInterval | Configurable (CrystalConstants) |
| Level 1 spread rate | 3.0 units/tick |
| Level 2 spread rate | 2.0 units/tick |
| Level 3 spread rate | 1.0 units/tick |
| BaseRingStep | 2 units |
| TileSpacing | 3.5 units arc distance |
| TileRadius | 2 units per tile |
| MaxTilesPerNode | 200 |

Ring expansion model: border ground spreads in expanding rings from main node. Level calculated from CurrentRingRadius (1: 0-5, 2: 5-10, 3: 10+).

### Border Ground Damage

| Parameter | Value |
|-----------|-------|
| DamageTickInterval | 1 second |
| BaseDPS | 2 per second |
| Effect radius | 2 units per tile |

Veilstone-tagged entities are immune. Damage = max(1, DPS * interval).

### Veilstone Income

| Parameter | Value |
|-----------|-------|
| TickInterval | 1 second |
| IncomePerAreaUnit | 0.03 veilstone |
| TileRadius | 2 (area = pi * 4) |

`income = ceil(tileCount * pi * 4 * 0.03)` credited to Faction.White.

### Veilstone AI

| Parameter | Value |
|-----------|-------|
| DecisionInterval | 5 seconds |
| MaxCurseNodes | 16 |
| BaseExpansionInterval | 30s |
| ExpansionSlowdownRate | 20 |
| MaxExpansionInterval | 300s (5 min) |

**Behaviors**: Node building (sub-nodes in border areas), unit spawning (from veilstone bank), harassment (attack waves at player bases), expansion (new main nodes).

### Sub-Node Types

| Type | Role |
|------|------|
| Resource | Veilstone generation |
| Turret | Ranged defense |
| Restoration | Heal veilstone entities (5 HP/s) |
| Enforcement | Buff aura (+3 Def, +2 Att, +15% Speed) |
| Suppression | Debuff aura (-2 Def, -2 Att, -20% Speed) |

---

## 10. Visibility & Fog of War

### States

| State | Visual | Information |
|-------|--------|-------------|
| Hidden | Dark fog | Never seen, no information |
| Revealed | Light fog | Previously seen, building ghosts visible |
| Visible | Clear | Currently in LoS, real-time |

### Implementation

- FogOfWarManager (MonoBehaviour singleton)
- Per-frame: clear visibility -> stamp circles for all units with LineOfSight -> mark revealed permanently -> generate texture
- Static queries: `IsVisibleToFaction()`, `IsRevealedToFaction()`
- Veilstone entities excluded from revealing fog

---

## 11. Training & Population

### Training System

1. UI adds TrainQueueItem to building's buffer
2. System starts first queued unit if Busy = 0
3. Timer: Remaining -= dt each frame
4. Complete: check population capacity, spawn unit via ECB, reset
5. Cost paid at queue time (not spawn time)
6. MAX_TRAIN_QUEUE: 5

**Battalion spawning**: Melee and Ranged class units spawn as battalions (15 members = 5x3 grid). **Sect units are special** — they always train as single units regardless of class (identified by `Sect_` prefix).

**Feraldis culture bonus**: When the training faction has Feraldis culture, training time and cost are multiplied by 1.75x, but **2 units/battalions spawn at once** (net ~14% efficiency bonus). Sect units are excluded from the 2x spawn. The multiplier applies to standard training buildings (Barracks, Fortress, etc.), not to the Feraldis Longhouse which has its own batch system.

### Population

- PopulationHelper.GetUnitPopulationCost(unitId)
- Battalions: cost * 15 (5 columns * 3 rows)
- Feraldis 2x spawn: pop requirement doubled (2 battalions = cost * 15 * 2)
- Spawn blocked if insufficient capacity (waits for pop to free)
- Buildings provide pop via `PopulationProvider`, read from the SO's `populationProvided` (and the level SOs' `populationProvided`) for the capital, House and Alanthor buildings; the older Runai / Feraldis figures (Longhouse +10, Bazaar +40) are as last documented

### Batch Training (Feraldis Longhouse)

| Parameter | Value |
|-----------|-------|
| BatchSize | 5 units |
| TimeMultiplier | 0.9x (10% faster) |
| CostDiscount | 5% |

All units spawn simultaneously when timer expires. Pop check: total_pop_cost * batch_size. Separate from the Feraldis 2x training bonus (which applies to standard buildings).

---

## 12. Construction

### Building Construction System

| Parameter | Value |
|-----------|-------|
| BuildRange | 4 units |
| BuildRatePerWorker | 1 progress/second |

Multiple workers can work simultaneously. On completion: remove UnderConstruction tag, set Health to max, apply DeferredDefense as Defense component.

### Building Placement Validation

- Circle-vs-circle overlap (buildings, obstacles)
- Terrain slope and passability
- Water depth check
- Faction grid-aware snapping
- Wall hub snap distance: 2.0 units (chain placement)
- Shift+click: stay in placement mode for repeated placement

---

## 13. Religion & Sects

### Sect Point Income

| Source | Points |
|--------|--------|
| Culture adoption (Era 2) | 2 RP |

The Temple has no levels, so the old Temple-level RP grants and the Shrine
bonus are gone. Religion points now follow
[Religion.md](Design/Religion.md).

### Sect Adoption Cost

- Culture affinity: 1 RP
- Foreign sect: 2-3 RP

### The 12 Sects

#### Alanthor-Affinity

| Sect | Passive | Tech | Spell (Cooldown) |
|------|---------|------|------------------|
| **Renewal** | +20% income if all walls full HP | DietaryMandate: out-of-combat regen | RepairLevies (40s): rapid building repair |
| **Antiquity** | +20% research speed | ClockworkArchives: -15% research, -5% cooldown | CrystalSurvey (50s): reveal nodes + 30 Veilstone |
| **Living Stone** | +20% wall income, +10% build speed | TerracePlanning: +20% compartment Supplies | BulwarkRise (60s): +3 armor to buildings |
| **Veiled Memory** | +15% fog vision, -10% spell cooldown | HiddenRecords: -25% Veilstone retaliation | Shroud (55s): 12u mist (blocks vision, -20% speed) |

**Synergy pairs**: Renewal + Living Stone = "The Fortress" | Antiquity + Veiled Memory = "The Archive"

#### Runai-Affinity

| Sect | Passive | Tech | Spell (Cooldown) |
|------|---------|------|------------------|
| **Still Flame** | +15% trade income, +25% tariff | SanctifiedRoutes: +5 armor to route caravans | Embargo (60s): disable enemy trade 20s, siphon 30S |
| **Quiet Vault** | +30% bank interest | HiddenLedgers: retain 50% on depot destruction | LockdownVault (70s): unraidable 15s, slow enemies |
| **Mirror Rite** | +10% ranged accuracy, -5% spell cd | RefinedSilverInlays: +10% magic, -10% cd | ReflectiveWard (60s): reflect 25% spell + 10% physical |
| **Shard Judgment** | +10% law enforcement, -20% enemy build near trade | IronDecrees: -20% enemy build speed near nodes | EdictOfSeizure (65s): drain 50S from enemy over 10s |

**Synergy pairs**: Still Flame + Quiet Vault = "The Merchant" | Mirror Rite + Shard Judgment = "The Inquisitor"

#### Feraldis-Affinity

| Sect | Passive | Tech | Spell (Cooldown) |
|------|---------|------|------------------|
| **Ember Ash** | +12% melee damage, +10% train speed | WarTithe: +5S per enemy civilian kill | BattleFervor (55s): +25% attack & speed in 10u for 10s |
| **Hollow Brand** | 5% panic on hit | DesecrateStandards: -20% enemy morale auras | ProfaneRally (60s): pull enemies 2u + 30% slow 5s |
| **Flamewrought Chains** | 3% control stack per hit | VeilsteelLinks: +1% DR per iron ingot | BindTheCore (90s): pacify Veilstone sub-node 15s |
| **Unmaker's Grasp** | +20% vs Veilstone entities | ErasureRites: +20% Veilstone drop yield | Unravel (80s): heavy true damage to Veilstone unit |

**Synergy pairs**: Ember Ash + Hollow Brand = "The Warband" | Flamewrought Chains + Unmaker's Grasp = "The Purifier"

### Temple Power Scaling

Removed. The Temple of Ridan has no levels (`TempleLevelConfig` is deleted),
so there is no temple-level multiplier.

### Temple Cascade

Destroying a temple destroys all attached chapels (TempleCascadeDestroySystem).

---

## 14. Era Progression

| Era | Name | Requirement |
|-----|------|-------------|
| 1 | Dawn of Ashes | Starting era, universal roster |
| 2 | Age of Divergence | Build the culture landmark. Choose culture |

There are no later eras: the Temple-level eras 3-5 and the `Research_Era2`
research are deleted.

### Age-Up Process (Era 1 -> 2)

1. Age-up timer starts (AgeUpState.Remaining)
2. Timer ticks down each frame
3. On completion:
   - Set FactionProgress.Culture on the capital
   - The Shelter becomes the Fortress (same entity renamed, id `Fortress`)
   - Set FactionEra = 2 on faction bank
   - **Alanthor**: `AgeUpSystem.TransformGathererHutsForCulture` tags every Gatherer's Hut with `GathererHutAgeUpChoice` (the action panel then offers the per-hut conversion); nothing self-destructs
   - Rebuild visual with culture tone
   - Remove AgeUpState

---

## 15. Input & Commands

### Command Types (10 + extras)

| Command | Trigger | Behavior |
|---------|---------|----------|
| Move | Right-click ground | Sets DesiredDestination + UserMoveOrder. Clears attack/gather/build |
| Attack | Right-click enemy | Sets Target. Clears UserMoveOrder. Sets GuardPoint |
| AttackMove | Hotkey + right-click | Move with auto-acquire (no UserMoveOrder -> TargetingSystem can engage) |
| Patrol | Ctrl + right-click | Waypoint cycling between start and destination. Auto-acquires targets |
| Build | Worker + click building | Moves worker to site, starts construction |
| Gather | Right-click resource | Sets GatherCommand with deposit entity |
| Heal | Right-click friendly | Validates friendly + needs healing. Moves healer toward target |
| HoldPosition | Hotkey | Clears all commands. Adds HoldPositionTag. GuardPoint = current pos |
| Repair | Right-click damaged building | Moves worker to building, starts repair |
| Convert | Right-click Keep with worker | Worker -> Berserker conversion at Fiendstone Keep |

### Selection System

| Action | Behavior |
|--------|----------|
| Click | Select single entity (battalion members resolve to leader) |
| Double-click | All visible units of same UnitClass |
| Ctrl+double-click | All map-wide units of same type |
| Drag box | Multi-select (min 4px). Priority: units > buildings, military > economy |
| Ctrl+1-9 | Save control group |
| Shift+1-9 | Add to control group |
| 1-9 | Recall control group |
| Double-tap 1-9 | Center camera on group |

### Camera

| Parameter | Value |
|-----------|-------|
| Keyboard speed | 25 u/s (**arrow keys** — WASD is disabled so `A` is unambiguously attack-move) |
| Edge scroll speed | 30 u/s (border: 15px) |
| Zoom range | 15-80 |
| Rotation speed | *(disabled)* — `HandleRotation` (Q/E) exists but is never called |
| Tilt range | *(disabled)* — `HandleTilt` (R/F) exists but is never called |
| Move damping | 0.15 |
| Height damping | 0.1 |

> The camera is deliberately locked to a fixed angle and tilt; it only pans and
> zooms (`CameraController.Update`). Do not surface Q/E/R/F to the player as
> working controls — the tutorial did, and taught keys that do nothing.

---

## 16. Multiplayer & Lockstep

### Architecture

Deterministic tick-based simulation over UDP.

| Parameter | Value |
|-----------|-------|
| TICKS_PER_SECOND | 10 (100ms per tick) |
| INPUT_DELAY_TICKS | 2 (200ms buffering) |
| MAX_TICK_BUFFER | 60 ticks ahead |
| SYNC_CHECK_INTERVAL | 30 ticks |

### Network Protocol

```
TICK|playerIndex|tickNumber|commandCount|cmd1|cmd2|...
SYNC|tickNumber|checksum
PING|timestamp / PONG|timestamp
```

### Command Serialization

```
"Type,EntityId,PosX,PosY,PosZ,TargetId,SecondaryId,BuildingId"
```

14 command types: Move, Attack, Stop, Build, Train, Gather, SetRally, Heal, AttackMove, Repair, Convert, Patrol, HoldPosition, PlaceBuilding.

### Execution Flow

1. Player issues command -> queued at currentTick + INPUT_DELAY_TICKS
2. Send tick to all players
3. Advance only when ALL players confirm
4. Execute all commands for that tick deterministically
5. Periodic checksum validation (every 30 ticks)

### NetworkedEntity

Each entity has NetworkId (unique int, assigned at spawn) + SpawnTick. Thread-safe ID generator with sync capability.

---

## 17. UI Systems

### Panel Layout

| Panel | Position | Size | Content |
|-------|----------|------|---------|
| ResourceHUD | Bottom-left | 200x256 | Population, RP, Supplies, Iron, Veilstone, Veilsteel, Glow |
| EntityInfoPanel | Left of ResourceHUD | 320xDynamic | Single: portrait + stats. Multi: army breakdown grid |
| EntityActionPanel | Right side | 370xDynamic | Actions: build, train, research, vault, temple, stance |
| BuildCommandPannel | Overlay | - | Building placement preview with validation |
| MinimapUI | Bottom-right | 256x256 | Fog-of-war map, faction blips, camera frustum, click-to-move |

### ResourceHUD

- Updates every 0.25s (cached per faction)
- Shows income rates for all 7 resource types
- Alanthor-specific: wall income breakdown

### EntityActionPanel Action Types

| ActionType | Trigger | Content |
|------------|---------|---------|
| BuildingPlacement | Worker selected | Building placement buttons by era/culture |
| UnitTraining | Barracks/etc selected | Training queue (max 5), unit buttons |
| UnitTrainingAndResearch | Fortress/Barracks selected | Training + tech tree buttons |
| VaultManagement | Vault selected | Deposit/withdraw interface |
| Temple | Temple selected | Sect selection (no level upgrade; the Temple upgrade action is deleted) |
| BattalionStance | Battalion selected | Formation/stance buttons |

### Minimap

| Parameter | Value |
|-----------|-------|
| Resolution | 128 samples |
| Refresh | 0.1s |
| World bounds | (-125, -125) to (125, 125) |
| Unit blip radius | 2px |
| Building blip radius | 3px |

### Movement Line Display (Waypoint Indicators)

Color-coded line + marker from selected units to their destination:

| Command Type | Line Color | Marker Color |
|-------------|------------|-------------|
| Attack (AttackCommand or Target on battalion leader) | Red | Red |
| Support (GatherCommand, BuildOrder, HealCommand) | Green | Green |
| Movement (default) | Gold | Gold |

Battalion leaders use average member position as line origin. Battalion members are excluded (they follow formation, not individual destinations).

---

## 18. Presentation & Visuals

### Procedural Unit Generation

| Category | Scale | IDs |
|----------|-------|-----|
| Era 1 | 3.5x | Worker (200), Swordsman (201), Archer (202), legacy worker id (203), Scout (206), Litharch (207), Berserker (210) |
| Runai | 3.5x | Spearman (330), Skirmisher (331), Raider (332), Catapult (333) |
| Alanthor | 3.5x | Sentinel (334), Crossbowman (335), Cataphract (336), Ballista (337) |
| Feraldis | 3.5x | Hunter (338), Warboar Rider (339), Siege Ram (340) |
| Sect | 3.5x | 370-381 (ScarGuard through Nullblade) |
| Mounted | 2.9x | Raiders, Cataphracts, Warboar Riders |
| Siege | 3.1x | Catapults, Ballistas, Rams |

### Procedural Building Generation

| Category | IDs |
|----------|-----|
| Era 1 Core | default building (100), GatherersHut (101), Hut (102), Barracks (510) |
| Religious | Temple (520), Vault (530), Keep (540) |
| Runai | Outpost (350), TradeHub (351), Bazaar (352), SiegeWorkshop (353) |
| Alanthor | Tower (354), Garrison (355), Stable (356), SiegeYard (357), Wall Hub (550), Segment (551) |
| Feraldis | HuntingLodge (358), LoggingStation (359), Longhouse (360), TotemTower (361), SiegeYard (362) |
| Chapels | 390-401 |

### Culture Color Accents

| Culture | Primary Accent |
|---------|---------------|
| Runai | Gold (0.76, 0.65, 0.45) |
| Alanthor | Grey (0.45, 0.45, 0.42) |
| Feraldis | Red (0.70, 0.18, 0.15) |

### EntityViewManager

Registry pattern: `Dict<Entity, GameObject>`. Bridges ECS entities to GameObjects for visual representation. PresentationSpawnSystem queries entities with PresentationID, instantiates/generates visuals, registers with manager, applies faction color.

### Construction Animation

Buildings emerge from ground (rising animation) during construction phase.

---

## 19. Tech Tree Diagrams

### Era 1 - Shared Tech Tree

```
                  +---------------------+
                  |  SHELTER (Start)    |
                  |  -> FORTRESS at     |
                  |     age-up          |
                  +----------+----------+
                             |
              +--------------+--------------+
              |                             |
    +---------v-------+           +---------v-------+
    | Stone Tools     |           | Armed Scouts    |
    +-----------------+           +-----------------+

    Age-up: build the culture landmark (no Research_Era2).
```

```
                        +------------+
                        |  BARRACKS  |
                        +------+-----+
                               |
                  +------------+------------+
                  |                         |
        +---------v--------+     +----------v--------+
        | Conscription     |     | Stone Weapons     |
        | faster training  |     |                   |
        | at any Barracks  |     |                   |
        +------------------+     +-------------------+

    Trains: Spearman (Age 0). Costs and effects: see the tech SOs in
    Age0/Buildings/Barracks/Research/.
```

### Era 2 - Runai Tech Tree

```
                     +---------------------+
                     | THESSARA'S BAZAAR   |
                     | (Mobile HQ)         |
                     +----------+----------+
                                |
          +---------------------+---------------------+
          |                     |                     |
+---------v----------+ +-------v---------+ +---------v----------+
| Long-Haul Tariffs  | | Pack Bazaar     | | Escorted Caravans  |
| 220S + 20I         | | 180S+10I+10C    | | 160S + 40C         |
| +15% trade income  | | -40% pack time  | | 2 escorts/caravan  |
| +25% if route >60u | | +200 HP packed  | | +2 pop per caravan |
+--------------------+ +-----------------+ +--------------------+


              RUNAI BUILDING UNLOCK TREE

    +----------+     +-----------+     +--------------+
    | Outpost  |---->| Trade Hub |---->| Runai Vault  |
    | 140S+20I |     | 240S+40I  |     | 1500S+250I   |
    | Route    |     | Spawns    |     | +200C        |
    | anchor   |     | caravans  |     | 3% interest  |
    +----------+     +-----------+     +--------------+

    +------------------+     +-------------------+
    | Veilsteel        |     | Siege Workshop    |
    | Foundry          |     | 320S+140I+60C     |
    | 450S+120I+100C   |     | Trains:           |
    | Veilsteel craft  |     | Sand Ballista     |
    +------------------+     +-------------------+


              RUNAI UNIT ROSTER

    Bazaar ----+----> Spearman (melee, anti-cav)
               |----> Skirmisher (ranged, hit-and-run)
               +----> Raider (cavalry, mounted archer)

    Siege Workshop --> Sand Ballista (siege, long-range)

    Trade Hub ------> Caravan (auto-trade, uncontrollable)
                      Trade Patrol (auto-escort x5)
```

### Era 2 - Alanthor Tech Tree

```
                     +---------------------+
                     | FORTRESS (Alanthor) |
                     | trains Worker,      |
                     | Scout, Ledger,      |
                     | King Lexor          |
                     +----------+----------+
                                |
     +--------------------------+---------------------------+
     |                          |                           |
  Iron / Veilstone /       Mason Guild              Scouting Celestarii
  Veilsteel Tools


              ALANTHOR BUILDING UNLOCK TREE

    +-------------+     +------------+     +---------------+
    | Stone Wall  |<--->| Wall       |     | Watch Tower   |
    | hub         |     | Segment    |     |               |
    | Wall_Lvl1-3 |     |            |     |               |
    +-------------+     +------------+     +---------------+

    +----------+     +---------------+     +--------------+
    | Garrison |     | Royal Stable  |     | Siege Yard   |
    | (Barracks|     |               |     |              |
    | renamed) |     |               |     |              |
    +----------+     +---------------+     +--------------+

    +---------------+     +------------------+     +-------------------+
    | Archery Range |     | Guild (Gatherer's|     | Trading Outpost   |
    |               |     | Hut renamed)     |     | (was the Veilstone|
    |               |     |                  |     |  Mine)            |
    +---------------+     +------------------+     +-------------------+

    Veilsteel: Trading Outpost in forge mode (Smelter and Crucible deleted)
    Costs, HP and levels: see the SOs under Civs/Alanthor/Buildings/.


              ALANTHOR UNIT ROSTER

    Garrison ------+----> Swordsman (L1)
                   +----> Nobleman (L2)
                   +----> Sentinel (L3)

    Archery Range -+----> Archer
                   +----> Crossbowman (L2)
                   +----> Longbowman (L3)

    Royal Stable --+----> Outrider (L1)
                   +----> Cataphract (L3)

    Siege Yard ----+----> Battering Ram (L1)
                   +----> Catapult (L2)
                   +----> Cannon (L3)

    Fortress ------+----> Ledger (L2), King Lexor (L3)
```

### Era 2 - Feraldis Tech Tree

```
                     +---------------------+
                     |  FIENDSTONE KEEP    |
                     | +25% train speed    |
                     | Ranged attack       |
                     | Berserker convert   |
                     +----------+----------+
                                |
                   +------------+------------+
                   |                         |
         +---------v----------+    +---------v----------+
         | Pillage            |    | Iron Fury          |
         | 160S               |    | 120S + 40I         |
         | +15S +1I per       |    | Units carry 5 Iron |
         | non-military kill  |    | +2% attack/ingot   |
         +--------------------+    +--------------------+


              FERALDIS BUILDING UNLOCK TREE

    +---------------+     +------------------+
    | Hunting Lodge |     | Logging Station  |
    | 160S+20I      |     | 160S+20I         |
    | Upgraded hut  |     | Upgraded hut     |
    | (wildlife)    |     | (trees)          |
    +---------------+     +------------------+

    +---------------+     +--------------+     +---------------+
    | Fiend Foundry |     | Totem Tower  |     | Longhouse     |
    | 200S+80I+30C  |     | 120S+60I     |     | 260S+100I     |
    | Veilsteel     |     | 4 garrison   |     | Batch train   |
    | forging       |     | +25% on      |     | 5/10 units    |
    |               |     | bloody ground|     | -5%cost -10%t |
    +---------------+     +--------------+     | +10 pop       |
                                               +---------------+

    +------------------+
    | Siege Yard       |
    | 260S+120I+40C    |
    | Trains:          |
    | Siege Ram        |
    +------------------+


              FERALDIS UNIT ROSTER

    Longhouse -----+----> Berserker (high DPS, unhealable)
                   +----> Warboar Rider (fast cavalry)

    Siege Yard --------> Siege Ram (300 HP battering ram)

    Keep + Worker ------> Berserker (conversion, no cost)

    Keep + Hunters ----> Hunter (close-range axe thrower)
```

### Sect Tech Tree (All Cultures)

```
              TEMPLE OF RIDAN (no levels, one per faction)
              +---------------------------+
              |  RP rules: Religion.md    |
              +-------------+-------------+
                            |
              Sect adoption (1 RP affinity / 2-3 RP foreign)
                            |
         +------------------+------------------+
         |                  |                  |
    ALANTHOR           RUNAI              FERALDIS
    AFFINITY           AFFINITY           AFFINITY
    (1 RP each)        (1 RP each)        (1 RP each)
         |                  |                  |
    +----+----+        +----+----+        +----+----+
    |         |        |         |        |         |
 Renewal  Antiquity  Still    Quiet    Ember    Hollow
    |         |      Flame    Vault     Ash     Brand
 Living   Veiled     |         |        |         |
 Stone    Memory   Mirror   Shard   Flamewrought  Unmaker's
                    Rite   Judgment   Chains       Grasp


              SYNERGY PAIRS (Stronger-than-sum bonuses)

    Alanthor:  Renewal + Living Stone  = "The Fortress"
               Antiquity + Veiled Memory = "The Archive"

    Runai:     Still Flame + Quiet Vault = "The Merchant"
               Mirror Rite + Shard Judgment = "The Inquisitor"

    Feraldis:  Ember Ash + Hollow Brand = "The Warband"
               Flamewrought Chains + Unmaker's Grasp = "The Purifier"
```

### Complete Era Progression Diagram

```
    AGE 0                         AGE 1
    Dawn of Ashes                 Age of Divergence
    +----------------+            +------------------+
    | Universal      |  build the | Choose Culture:  |
    | roster         |  culture   |  +-- RUNAI       |
    | Shelter        +----------->+  +-- ALANTHOR    |
    | (capital)      |  landmark  |  +-- FERALDIS    |
    |                |            | Shelter becomes  |
    | Temple of Ridan|            | the Fortress     |
    | (1 RP, no lvls)|            +------------------+
    +----------------+

    No Temple levels and no eras beyond Age 1.
    Religion points: see docs/Design/Religion.md
```

### Damage Type Effectiveness Diagram

```
                        TARGETS
                 Light  Heavy  Ranged  Cav   Struct  S.Human
    MELEE    [   1.0    1.0    1.1    0.9    0.2     0.2   ]
    RANGED   [   1.1    0.9    1.0    0.8    0.15    0.15  ]
D   SIEGE    [   0.6    0.8    0.8    0.7    3.0     2.4   ]
A   MAGIC    [   1.1    0.9    1.1    1.0    0.5     0.45  ]
M   TRUE     [   1.0    1.0    1.0    1.0    1.0     1.0   ]
G

    KEY MATCHUPS:
    Siege vs Structure:  3.0x  (siege weapons destroy buildings)
    Ranged vs Structure: 0.15x (archers barely scratch walls)
    Melee vs Cavalry:    0.9x  (slight cavalry resistance)
    Spearman vs Cavalry: 0.9x * 1.5 = 1.35x (anti-cav bonus)
    Magic vs Heavy:      0.9x  (armor resists magic somewhat)
    True vs anything:    1.0x  (ignores all armor)
```

### Resource Flow Diagram

```
    IRON DEPOSITS                    CRYSTAL CADAVERS
    (500 iron each)                  (300 veilstone each)
    12-20 per map                    Spawn on creature death
         |                                |
         | Workers (1/2s)                  | Workers (1/1.5s)
         v                                v
    +----------+    +----------+    +----------+
    |   IRON   |    | SUPPLIES |    | CRYSTAL  |
    +----+-----+    +-----+----+    +-----+----+
         |               |               |
         +-------+-------+-------+-------+
                 |               |
           +-----v------+  +-----v-----+
           | TRADING    |  | Buildings |
           | OUTPOST    |  | & Units   |
           | (forge,    |  | (costs)   |
           | Alanthor)  |  +-----------+
           +-----+------+
                 |
           +-----v------+
           | VEILSTEEL   |
           | (elite      |
           |  units)     |
           +-------------+

    PASSIVE INCOME:
    Shelter/Fortress> Supplies (rate in SO)
    Gatherer Hut --> Supplies (slot-income ladder on SO)
    Mines --------> iron / veilstone (slot-income ladder on SO)
    Trade Hub ----> Caravans -> Supplies (distance-scaled)
    Wall Enclosure> Supplies (area-scaled, Alanthor only)
    Vault --------> interest on deposits (interestPerMinute x level)
```

---

## 20. Healing System

### LitharchHealingSystem

| Parameter | Value |
|-----------|-------|
| SearchInterval | 1.0s (auto-search periodicity) |
| HealTickInterval | 1.0s (heal application rate) |
| SearchRadius | HealRange x 3 (wider than heal range) |
| Heal formula | `healAmount = (int)(healRate * 1.0)` (min 1 HP) |

### State Machine

```
Idle --> HealCommand received --> Active Healing --> Target full HP --> Idle
Idle --> Auto-search found injured --> Active Healing --> Target full HP --> Idle
Active --> UserMoveOrder issued --> Idle (interrupt healing)
```

### Phases (per frame)

1. **Process HealCommand**: Validate target (exists, alive, same faction, not UnhealableTag). Set HealTarget, IsHealing=1. Remove command.
2. **Auto-search**: Skip if valid target exists. Every 1s, find nearest injured friendly within SearchRadius. Exclude self, different faction, UnhealableTag, dead, full HP.
3. **Move & Heal**: If distance > HealRange, move to target (DesiredDestination). If within range, accumulate HealTimer, apply healing each tick.

---

## 21. Spell & Ability System

### Architecture

- **SpellDefinition.cs**: Data definitions for all 12 sect spells
- **SpellCastSystem.cs**: MonoBehaviour singleton handling targeting and execution
- **SpellState.cs**: MonoBehaviour singleton tracking per-faction cooldowns
- **SpellBuffSystem.cs**: ECS ISystem ticking buff/debuff/invulnerable timers

### Spell Definitions

| Spell | Sect | Cooldown | Range | Radius | Duration | Effect | Value |
|-------|------|----------|-------|--------|----------|--------|-------|
| Repair Levies | Renewal | 40s | 30 | 15 | instant | Heal | 200 HP to buildings |
| Veilstone Survey | Antiquity | 50s | Global | 0 | 30s | Vision | Reveal veilstone nodes |
| Bulwark Rise | Living Stone | 60s | 30 | 15 | 20s | Buff | +3 Armor to buildings |
| Shroud | Veiled Memory | 55s | 30 | 12 | 15s | Vision | Blocks enemy vision, -20% speed |
| Embargo | Still Flame | 60s | 30 | 20 | 20s | Disable | Disable enemy trade |
| Lockdown Vault | Quiet Vault | 70s | 20 | 10 | 15s | Invulnerable | Buildings unraidable |
| Reflective Ward | Mirror Rite | 60s | 25 | 12 | 10s | Buff | 25% spell reflect |
| Edict of Seizure | Shard Judgment | 65s | 30 | 15 | 10s | Debuff | Drain 50 Supplies over 10s |
| Battle Fervor | Ember Ash | 55s | 25 | 10 | 10s | Buff | 1.25x damage + 1.25x speed |
| Profane Rally | Hollow Brand | 60s | 25 | 10 | 5s | Debuff | 30% slow |
| Bind the Core | Flamewrought Chains | 90s | 30 | 0 | 15s | Disable | Pacify Veilstone sub-node |
| Unravel | Unmaker's Grasp | 80s | 25 | 0 | instant | Damage | 300 true damage |

### Casting Flow

1. Player clicks spell in SpellPanel/ActiveAbilityBar
2. `SpellCastSystem.BeginTargeting(faction, spell)` enters targeting mode
3. Player clicks target position
4. System checks `SpellState.IsOnCooldown()` - reject if on cooldown
5. Effect applied by type (Heal/Buff/Debuff/Damage/Invulnerable/Vision/Disable)
6. `SpellState.StartCooldown(faction, spellId, duration)` starts cooldown

### Cooldown Reduction

```
effectiveCooldown = baseCooldown * (1 - SpellCooldownReduction)
```
Where SpellCooldownReduction comes from sect multipliers (e.g., Veiled Memory -10%, Mirror Rite -5%).

### Buff/Debuff Components

**SpellBuff**: ArmorBonus, DamageMultiplier, SpeedMultiplier, DamageReflect, TimeRemaining. Removed when timer expires.

**SpellDebuff**: SpeedReduction, SuppliesDrainPerSecond, TimeRemaining. Removed when timer expires.

**Invulnerable**: TimeRemaining. Building takes no damage while active. Removed when timer expires.

---

## 22. Pillage Economy

### PillageSystem

Runs BEFORE DeathSystem. Only triggers for **Feraldis culture** killers.

| Kill Type | Condition | Reward |
|-----------|-----------|--------|
| Non-military unit | Damage <= 5 | +15 Supplies, +1 Iron |
| Military unit | Damage > 5 | +5 Supplies |
| Building destroyed | BuildingTag | +50 Supplies, +5 Iron |

Requires `LastDamagedByFaction` component for kill credit. Killer faction must have Feraldis culture (checked via `FactionColors.GetFactionCulture()`). No self-reward (killer != victim faction).

---

## 23. Research System

### ResearchSystem

FIFO queue processing with timer, mirrors TrainingSystem pattern.

1. **Idle** (Busy=0): Check queue, verify tech not already researched, look up in `TechCatalog` (the tech SO). Set Busy=1, Remaining=researchTime (default 30s fallback).
2. **Active** (Busy=1): Remaining -= dt each frame.
3. **Complete** (Remaining<=0): Call `FactionResearchState.CompleteResearch(faction, techId)`. Pop from queue. Fires OnTechCompleted event.

### TechEffectSystem

MonoBehaviour singleton, event-driven. Subscribes to `FactionResearchState.OnTechCompleted`.

| Effect | Target | Formula |
|--------|--------|---------|
| gatherSpeedMult | Workers (WorkerTag) | WorkerState.GatherSpeedMultiplier *= value |
| meleeAttackSpeedMult | Melee units | AttackCooldown.Cooldown /= value (shorter = faster) |
| meleeDefenseAdd | Units with Defense | Defense.Melee += value |

Effects apply to existing units on tech completion. Newly spawned units get effects via TrainingSystem at spawn time.

---

## 24. Building Repair System

| Parameter | Value |
|-----------|-------|
| Reach | the construction rule: `BuildingConstructionSystem.asset` via `BuilderStand` (Age_0.md § Worker) |
| RepairRatePerWorker | 15 HP/second |
| RepairCostMultiplier | 1.2x (20% surcharge) |

### Repair Cost Formula

```
damageRatio = 1.0 - (currentHP / maxHP)
repairCost = originalBuildCost * damageRatio * 1.2
```

### Workflow

1. Player right-clicks damaged building with worker -> RepairOrder assigned
2. Worker moves to building (within 4.0 units)
3. On arrival: cost paid once (CostPaid flag), resources deducted
4. During repair: HP increases at 15 HP/s per worker (additive with multiple workers)
5. On full HP: RepairOrder removed

Edge cases: under-construction buildings rejected, destroyed during repair -> order removed, can't afford -> order removed without repair.

---

## 25. Command Queue & Patrol

### Command Queue System

Shift+click enables multi-waypoint queuing. Sequential FIFO drain of QueuedCommand buffers.

- Runs BEFORE MovementSystem
- Requires `CommandQueueActive` component on entity
- Only advances when current command complete (no DesiredDestination, no Target)
- Pops first QueuedCommand, executes via type-specific helper (Move, AttackMove, Patrol)
- When queue empty, removes CommandQueueActive

### Patrol System

Waypoint cycling between start and destination. Burst-compiled.

- Runs AFTER MovementSystem, BEFORE TargetingSystem
- Requires PatrolTag, PatrolAgent, PatrolWaypoint buffer
- Only advances when unit arrives (DesiredDestination.Has=0)
- Skips if in combat (Target != null)
- Cycling: `nextIndex = (currentIndex + 1) % waypoints.Length` (ping-pong)
- Updates GuardPoint for post-combat return
- PatrolTag units treated like AttackMoveTag by TargetingSystem (auto-acquire enemies in LoS)

---

## 26. Self-Destruct System

`SelfDestructSystem` (`Systems/Work/`) ticks any `SelfDestructTimer`
(declared in `Age0/Buildings/GatherersHut/GatherersHutComponents.cs`) and, on
expiry, refunds part of the build cost and destroys the building. **Age-up no
longer adds that timer**: Alanthor Gatherer's Huts are tagged with
`GathererHutAgeUpChoice` by `AgeUpSystem.TransformGathererHutsForCulture`
instead (see section 14). The system stays for anything that still stamps a
timer; the UI shows the countdown through `EntityExtractors`.

---

## 27. Temple & Chapels

### Temple Levels (removed)

The Temple of Ridan has no levels. `TempleLevelConfig`, `TempleUpgradeSystem`
(and its `TempleUpgradeState`), the Temple upgrade lockstep command (id 28,
retired) and the AI's Temple leveling are deleted. The Temple costs 1 Religion
Point and is limited to one per faction.

### Temple Chapel Build System

7-slot buffer per temple. Each slot has state machine:
- State 0: Idle
- State 1: Building (BuildProgress += dt)
- State 2: Complete (BuildProgress >= BuildTime)

On completion: spawn chapel entity, grant +1 RP bonus, recalculate sect passives.

---

## 28. Population Sync

### PopulationSyncSystem

Runs every frame BEFORE TrainingSystem.

**Max Population** = Sum of `PopulationProvider.Amount` from all completed buildings (no UnderConstruction). Capped at AbsoluteMax.

**Current Population** = Sum of `PopulationCost.Amount` from all living units.

Updates `FactionPopulation { Max, Current }` on faction bank entity.

---

## 29. Victory Conditions

### VictoryConditionSystem

MonoBehaviour singleton. Check interval: 2 seconds. Grace period: 10 seconds after game start.

**Elimination condition**: Faction owns 0 completed buildings.

**Game end**: Only 1 faction remains alive.

### Flow

1. Every 2s: count completed buildings per faction
2. Faction with 0 buildings -> eliminated. Record via GameStatsTracker
3. If local player eliminated -> immediate defeat trigger
4. When aliveFactions.Count <= 1 -> game over, show PostGameStatsUI

**Surrender**: Public method triggered by End Game button. Eliminates local player immediately.

**Disabled in**: Sandbox mode, BattalionTest mode.

---

## 30. Influence & Territory Painting

GPU-driven per-faction territory visualization on terrain.

### Architecture

- **InfluenceManager**: Owns 512x512 ARGB32 RenderTexture (InfluenceMap) + RFloat BloodMap
- **Channel mapping**: R=Alanthor, G=Runai, B=Feraldis, A=Veilstone
- **InfluenceBridge**: Polls ECS state every 2s, pushes to faction painters

### Alanthor Influence (R Channel)

- Filled polygons from wall enclosure vertices (compute shader point-in-polygon)
- Circles around Watch Towers (radius: 15 world units)
- Pipeline: clear scratch -> compute polygons -> paint tower circles -> composite to R

### Runai Influence (G Channel)

- Capsule shapes between trading post pairs (active trade lanes)
- Lane width: 4 world units (half-width)
- Pipeline: clear scratch -> paint capsules -> composite to G

### Feraldis Influence (B Channel)

Two-stage system:

1. **Blood accumulation**: `SpillBlood(pos, amount)` called on unit death. Splat radius: lerp(3, 12, amount). Blood persists indefinitely.
2. **Totem claiming**: Totem Towers claim blood-soaked territory within claimRadius (20 world units). Blood threshold: 0.1. Pipeline: read BloodMap -> test distance+threshold -> composite to B.

### Terrain layer textures (2026-08-27)

`InfluenceTerrainPainter` drives Unity **terrain layers by name** —
`AlanthorInfluence`, `RunaiiInfluence`, `FeraldisInfluence`, `CurseInfluence`,
`Blood`, `VeilstonePatch` — loaded from `Assets/Resources/TerrainLayers/`.
Missing layers are silently skipped, which is what makes this failure quiet.

Those `.terrainlayer` assets reference their textures **by GUID**, and all six
targets had been dangling: they lived under
`Assets/GameData/Scenes/Maps/8FFA/` and went out as collateral in
`066d3a58 chore(world): drop the 4FFA / 8FFA test maps`. Every influence layer
had been rendering with no diffuse ever since — Alanthor lost its paving-stone
bricks, curse rendered nothing, and blood fell back to a flat remap-tinted fill.

They now live at **`Assets/GameData/Art/TerrainLayers/`** (GUIDs preserved, so
the layer assets resolve without edits), matching the rule that shared art the
presentation code paints with belongs under `GameData/Art/`:

| Layer | Diffuse | Also |
|---|---|---|
| AlanthorInfluence | `PavingStones070_2K-PNG_Color.png` | `_NormalGL` |
| CurseInfluence | `RockSubstance003_COMPILED_basecolor.tga` | `_normal` |
| Blood | `PaintedPlasterSubstance002_COMPILED_basecolor.tga` | `guts_height.png` (mask) |

**Blood is weight-capped**, unlike the influence layers: `BloodWeightMax = 0.6`
(ramp 0.25 -> 0.85). At a full 1.0 the layer REPLACES the ground, so saturated
blood read as one continuous red sheet; holding the ceiling below 1 keeps the
terrain visible underneath, letting the layer's own mask shape puddles.

---

## 31. AI Behaviors

### Veilstone Hunt Behavior

| Parameter | Value |
|-----------|-------|
| Check interval | 8s |
| Hunt range | 80 units from base |
| Max hunters per target | 3 |

Finds veilstone entities (units + buildings) within range. Round-robin assigns idle military units. Defers AttackCommand via AICommandAdapter.

### Defense Behavior

| Parameter | Value |
|-----------|-------|
| Check interval | 1s |
| Threat detection radius | 50 units |
| Emergency radius | 25 units |
| Rally distance | 10 units |

**Emergency** (< 25u): ALL combat units rally to intercept (30% toward threat).
**Standard** (25-50u): Idle units only rally (25% toward threat).
Updates AISharedKnowledge with enemy position, time, strength.

### Scouting Behavior

| Parameter | Value |
|-----------|-------|
| Update interval | 2s |
| Desired scouts | 2 |
| Zone grid | 5x5 (25 zones, 60u each) |
| Zone revisit time | 120s |
| Sighting expiry | 30s |

Zone-based exploration. Scouts routed to least-explored zones. Enemy sightings consolidated within 20u merge distance. Strength estimated: HP.Max + (Damage * 5) per unit, +50 per building.

### AI Command Adapter

Routing layer converting AI decisions to CommandRouter calls. Enforces multiplayer check (host-only in multiplayer). Provides formation movement: grid layout with configurable spacing (default 2.5u).

---

## 32. Terrain Generation

### ProceduralTerrain

| Parameter | Value |
|-----------|-------|
| Heightmap resolution | 1025x1025 |
| Control texture | 1024x1024 |
| Max height | 100 world units |
| Water height | 20 world units |
| Default seed | 12345 |

### Noise Layers

| Layer | Scale | Amplitude | Notes |
|-------|-------|-----------|-------|
| Continental | 0.008 | - | FBM 5 octaves, persistence 0.5. Ocean threshold 0.35 |
| Domain warp | 0.005 | 60u strength | Organic coastlines |
| Hills | 0.025 | 15u | Medium frequency detail |
| Mountains | 0.012 | 35u | Only above 0.55 base threshold |

### Spawn Zones

- Flatten radius: 40 world units per player
- Target height: 30 world units
- Blend radius: 20 units (smooth transition)
- Distance from center: 50% of map half-size
- Edge falloff: 30% of map half as ocean border

### Terrain Layers

Sand, Grass, Dirt, Rock, Snow, Border. 512x512 textures, tiling 15.

---

## 33. Game Bootstrap

### Initialization Order (GameBootstrap.cs)

1. **EnsureECSWorld()** - Create/verify DefaultGameObjectInjectionWorld
2. **Mode check** - BattalionTest/Scenario early exit paths
3. **Multiplayer lockstep** - LockstepBootstrap.InitializeLockstepNow() (if multiplayer)
4. **InitializeDataSystems()** - touches the static `TechCatalog`, which loads `Resources/TechTreeCatalog.asset` (the SO references; there is no JSON fallback)
5. **CreateManagersObject()** - Runtime managers GO with ~30 components (EntityViewManager, PresentationSpawnSystem, SelectionSystem, RTSInputManager, all UI panels, VictoryConditionSystem, FactionResearchState, TechEffectSystem, AStarPathStore, etc.)
6. **InitializeWorld()** - ProceduralTerrain, PassabilityGrid, FlowFieldManager, FogOfWarManager
7. **InitializeFactions()** - EconomyBootstrap.EnsureFactionBanks(), spawn players via coroutine (`PlayerSpawnSystem`: capital, one House, 3 Workers, 5 Spearmen, 1 Scout)
8. **InitializeAI()** - AIBootstrap.InitializeAIPlayers() (skipped in Sandbox/PathfindingTest)
9. **PostInitializationSync()** - Final synchronization

### Game Modes

- **Normal**: Full initialization (steps 1-9)
- **BattalionTest**: InitializeDataSystems() + PathfindingTestSetup.Bootstrap()
- **Scenario**: InitializeDataSystems() + ScenarioSetup.Bootstrap()

---

## 34. Building Footprints

Footprints are game data and live on the SO: `BuildingDef.footprintCells`
(a `Vector2Int`, in cells of the 2 m build grid). `BuildingSizeConfig`
(`GameSystems/Core/Settings/`) no longer holds a table - `GetSize` reads the
SO's `footprintCells` and returns metres (1 m nav cells); only the ids with
no BuildingDefSO (the chapels and the curse's well) keep a code-seeded size.
Decision 34 moved the old code table onto the SOs. The
cell size, snap rule and per-building shapes are defined in
[Build_Grid.md](Design/Build_Grid.md).

### Build Times

Build times are the SO field `buildTime` (`BuildingDef`); the old code
table (Royal Stable, Siege Yard, Wall Hub, Vault, Keep, Palisade and the
rest) was moved onto the SOs by decision 34.

---

## 35. Rally Point System

### RallyPoint Component

```
RallyPoint { Position: float3, Has: byte (0=none, 1=set) }
```

- Set via right-click on ground with building selected (through CommandRouter.SetRallyPoint)
- Synced via lockstep in multiplayer
- Trained units directed to rally point on spawn

### Visual Display (RallyPointDisplay)

| Parameter | Value |
|-----------|-------|
| Marker color | (0.2, 0.6, 1.0, 0.8) light blue |
| Line color | (0.2, 0.6, 1.0, 0.4) lighter blue |
| Marker size | 0.6 scale |
| Line width | 0.08 |
| Line segments | 10 (terrain-following) |

Only displays when building selected AND RallyPoint.Has == 1. Marker rotates. Line samples terrain height per segment.

---

## Appendix A: Veilstone Subsystem Details

### Veilstone Death Drop System

- Intercepts border entity deaths BEFORE DeathSystem
- Cadaver loot amount = entity's BuildCost in veilstone
- Main node cadavers: radius 2.0. Regular cadavers: radius 0.8
- **Hard cap: 32 cadaver nodes alive simultaneously**. Excess deaths don't spawn cadavers.

### Veilstone Extinction & Respawn

| Parameter | Value |
|-----------|-------|
| RespawnDelay | 180s (3 minutes) |
| MinDistFromPlayers | 60 units |
| Spawn attempts | 30 per frame |
| SpawnRadius | MapHalfSize * 0.7 |

When all BorderMainNodes destroyed: sets IsExtinct=1, starts timer. On timer expiry: find valid position (passable, 60u+ from all player capitals (`HallTag`), within map bounds). Spawns new main node + 100 veilstone to White faction. Deterministic random seed for multiplayer.

### Border Ground Recession

| Parameter | Value |
|-----------|-------|
| RecessionDuration | 60 seconds |

**Phase 1**: On node death, orphaned tiles (OwnerNode destroyed) tagged as CursedGroundReceding with staggered timer (0-60s, deterministic hash per entity index).

**Phase 2**: Each frame decrements TimeRemaining. On expiry: unpaint border ground visual, destroy tile entity. Creates gradual dissolve effect over 60-second window.

### The curse's three creatures (rewritten 2026-12-27)

Rules: Design/Curse_And_Shardroot.md § "Links between the curse's creatures" and § "The Godsplinter". Numbers: the unit SOs and `BorderSettings.asset`.

| System | What it does |
|--------|--------------|
| `CrystallingLinkSystem` | Every half second links each Crystalling to its nearest others (`CrystallingLinks`); every tick, after all blows and shots and before `DeathSystem`, takes what the linked ones owe for each other. `CrystallingLink.Strengthen` is called by the melee swing, `CrystallingLink.Divide` by `ShieldDamage.Absorb` |
| `VeilstingerLinkSystem` | Keeps, merges and fills groups by network id, moves and fills each group's point, picks its target and fires the combined shot. What is true of a group stands on each member (`VeilstingerLink`) |
| `VeilstingerCombatSystem` | One Veilstinger: stops and faces its target, two darts from the lance; walks into reach, steps back when somebody is too near. Linked, it only stands and faces |
| `GodsplinterCombatSystem` | One act at a time (`GodsplinterAct.Bombard` / `Ram`), on the clock of its motion; the volley of five darts beside it on a clock of its own. An act holds it in place through `Fortified`. `GodsplinterAct.Fly` is its last: `TakeWing` decides, `AimFlight` turns it, `Fly` moves it by itself (no steering), throws whoever is in the way (`Launched`) and ends it at the first hostile building with one siege hit |
| `CurseRisingSystem` | Holds a new one in place and lets it strike nobody until it is out of the ground (`CurseRising.Left`) |

Both long-range creatures report their reach to `TargetingSystem` (`AttackReach`), so in a formation attack-move they open fire at that distance. **Neither has an `AttackCooldown`**, and `TargetingSystem` gives them none: whoever has one and a target is fought with by `MeleeCombatSystem` as well.

A wave's size counts the links: `CurseTerritorySystem.DraftFromGarrisons` adds up `CombatPowerOf`, times `BorderSettingsSO.CrystallingsTogether` / `VeilstingersTogether` for as many of a kind as march; `SimpleAISystem.CurseUnitPower` uses the same two for what the computer players expect at a curse node.

### Caravans

See Trade Economy (Runai), above. The trading post chains and their lanes are gone.

---

## 36. Complete Sect System (4 Pillars x 12 Sects)

Each sect provides 4 gameplay elements: a passive faction bonus, a unique building, a unique unit with an active skill, and a powerful strategic spell (BFME2-style).

### 36.1 Passive Multiplier System

Passives are computed by `FactionSectState` (MonoBehaviour singleton) and consumed by game systems. (The old temple-level scaling is gone: the Temple has no levels.)

#### Multiplier Fields (SectMultipliers struct)

| Field | Default | Type | Consumed By |
|-------|---------|------|-------------|
| ResearchSpeed | 1.0 | Multiplicative | ResearchSystem (`remaining /= mult`) |
| BuildSpeed | 1.0 | Multiplicative | BuildingConstructionSystem (`buildRate *= mult`) |
| AllIncome | 1.0 | Multiplicative | ResourceTickSystem (`income *= mult`) |
| WallIncome | 1.0 | Multiplicative | WallEnclosureIncomeSystem (`income *= mult`) |
| TradeIncome | 1.0 | Multiplicative | TradingPostSystem + TraderMovementSystem (`cargo *= mult`) |
| VaultInterest | 1.0 | Multiplicative | VaultInterestSystem (`rate *= mult`) |
| MeleeDamage | 1.0 | Multiplicative | MeleeCombatSystem (`damage *= mult`) |
| RangedDamage | 1.0 | Multiplicative | RangedCombatSystem (`damage *= mult`) |
| DamageVsCrystal | 1.0 | Multiplicative | Melee+Ranged (`if CrystalTag: damage *= mult`) |
| AttackSpeed | 1.0 | Multiplicative | Melee+Ranged (`cooldown /= mult`) |
| BuildingHP | 1.0 | Multiplicative | BuildingConstructionSystem (on completion: `max *= mult`) |
| FogVisionBonus | 0.0 | Additive | FogOfWarSystem (`radius *= (1 + bonus)`) |
| RangedAccuracy | 0.0 | Additive | RangedCombatSystem (`aimDuration *= (1 - bonus)`) |
| PanicChance | 0.0 | Additive (%) | MeleeCombatSystem (random: SpellDebuff speed=0.5, 2s) |
| ControlChance | 0.0 | Additive (%) | MeleeCombatSystem (random: SpellDebuff speed=1.0, 1s) |
| MagicDamage | 1.0 | Multiplicative | (tech-derived) |
| SpellCooldownReduction | 0.0 | Additive | SpellState (`duration *= (1 - reduction)`) |
| RegenPerSecond | 0.0 | Additive | (tech-derived: out-of-combat regen) |

#### Passive Bonuses Per Sect

| Sect | Culture | Passive | Value |
|------|---------|---------|-------|
| Renewal | Alanthor | +20% income if all walls full HP | HasRenewal=true, RenewalIncomeBonus=0.20 |
| Antiquity | Alanthor | +20% research speed | ResearchSpeed += 0.20 |
| Living Stone | Alanthor | +20% wall income, +10% build speed | WallIncome += 0.20, BuildSpeed += 0.10 |
| Veiled Memory | Alanthor | +15% fog vision range | FogVisionBonus += 0.15 |
| Still Flame | Runai | +15% trade income | TradeIncome += 0.15 |
| Quiet Vault | Runai | +30% vault interest | VaultInterest += 0.30 |
| Mirror Rite | Runai | +10% ranged accuracy | RangedAccuracy += 0.10 |
| Shard Judgment | Runai | +10% all income | AllIncome += 0.10 |
| Ember Ash | Feraldis | +12% melee damage | MeleeDamage += 0.12 |
| Hollow Brand | Feraldis | 5% panic on melee hit | PanicChance = 0.05 |
| Flamewrought Chains | Feraldis | 3% root on melee hit | ControlChance = 0.03 |
| Unmaker's Grasp | Feraldis | +20% damage vs Veilstone | DamageVsCrystal += 0.20 |

#### Synergy Pairs (adopting both sects in a pair grants bonus)

| Pair Name | Sects | Bonus |
|-----------|-------|-------|
| The Fortress | Renewal + Living Stone | +10% building HP |
| The Archive | Antiquity + Veiled Memory | +15% research speed |
| The Merchant | Still Flame + Quiet Vault | +10% all income |
| The Inquisitor | Mirror Rite + Shard Judgment | +15% ranged damage |
| The Warband | Ember Ash + Hollow Brand | +10% attack speed |
| The Purifier | Flamewrought Chains + Unmaker's Grasp | +30% damage vs Veilstone |

---

### 36.2 Sect Buildings (12 Unique Structures)

Each sect unlocks a unique building (beyond the chapel) with an aura or special effect. All are 2x2 grid size. Auras handled by `SectBuildingAuraSystem` (1-second tick interval).

| Sect | Building | HP | Cost | PID | Aura Effect |
|------|----------|----|------|-----|-------------|
| Renewal | Sanctuary | 800 | 200S+60I+40C | 410 | Heals friendly units in 15u at +3 HP/tick |
| Antiquity | Archive Tower | 900 | 250S+80I+50C | 411 | Passive only (research speed via multiplier) |
| Living Stone | Stoneheart Bastion | 1200 | 300S+100I+40C | 412 | SpellBuff(ArmorBonus=3) to friendly buildings in 12u |
| Veiled Memory | Veil Spire | 600 | 180S+40I+60C | 413 | Permanent FogOfWar stamp in 30u (LoS=30) |
| Still Flame | Flame Beacon | 700 | 200S+50I+40C | 414 | Passive only (trade income via multiplier) |
| Quiet Vault | Strongbox | 1000 | 350S+80I+60C | 415 | 5% interest vault (VaultTag + VaultStorage) |
| Mirror Rite | Glass Sanctum | 700 | 200S+40I+80C | 416 | SpellBuff(DamageReflect=0.15) to friendly buildings in 10u |
| Shard Judgment | Tribunal | 900 | 250S+70I+50C | 417 | SpellDebuff marker on enemy buildings in 20u |
| Ember Ash | War Pyre | 800 | 200S+60I+30C | 418 | Passive only (attack speed via multiplier) |
| Hollow Brand | Dread Totem | 700 | 180S+50I+30C | 419 | SpellDebuff(SpeedReduction=0.10) to enemy units in 15u |
| Flamewrought Chains | Binding Pillar | 800 | 200S+60I+50C | 420 | 5 damage/tick to CrystalTag entities in 12u |
| Unmaker's Grasp | Purge Altar | 900 | 250S+80I+60C | 421 | Passive only (vs Veilstone via multiplier) |

---

### 36.3 Unit Active Skills (12 Abilities)

Each sect unit has a manually-activated skill. Managed by `UnitAbilitySystem` (3-phase ISystem). Activation via `CommandRouter.IssueAbility()` -> `AbilityActivated` component -> consumed by system.

#### Ability Components

| Component | Fields | Purpose |
|-----------|--------|---------|
| `UnitAbility` | Id (AbilityId), CooldownDuration, CooldownRemaining, Range | Attached to every sect unit at spawn |
| `AbilityActivated` | Target (Entity) | Transient one-frame command tag |
| `Condemned` | DamageMultiplier, TimeRemaining | Judicator's mark |
| `Fortified` | ArmorBonus, TimeRemaining | StoneWarden immobilization + armor |
| `IgniteBuff` | AttacksRemaining, BonusDamage | Ashblade fire damage |
| `VoidStrikeBuff` | BonusDamage, BonusVsCrystal | Nullblade bonus damage |
| `HealOverTime` | TotalHealing, Duration, Elapsed | ScarGuard self-heal |

#### 12 Abilities

| Sect | Unit | Skill | CD | Range | Effect |
|------|------|-------|----|-------|--------|
| Renewal | ScarGuard | RapidMend | 15s | Self | HealOverTime: 50 HP over 3s |
| Antiquity | Golem Autark | Arcane Pulse | 20s | Self (5u AOE) | 15 magic damage to all enemies in radius |
| Living Stone | StoneWarden | Fortify | 25s | Self | +5 armor (all types) for 8s, cannot move |
| Veiled Memory | Archivist Adept | Dispel | 12s | 14u | Remove ALL buffs/debuffs from target |
| Still Flame | FlameWarden | Sanction | 10s | 6u | Root target 2s (SpellDebuff speed=1.0) |
| Quiet Vault | VaultKeeper | Safeguard | 18s | Self (6u AOE) | +3 armor to friendly units for 5s |
| Mirror Rite | Glassmark Arcanist | Mirror Shield | 22s | Self | 30% damage reflect for 6s |
| Shard Judgment | Judicator | Condemn | 20s | 10u | Target takes +25% damage for 6s |
| Ember Ash | Ashblade | Ignite | 12s | Self | Next 3 attacks deal +8 fire damage |
| Hollow Brand | Brandbreaker | War Cry | 18s | Self (8u AOE) | -30% speed to enemies for 4s |
| Flamewrought Chains | Chaincaster | Chain Bind | 14s | 12u | Root target 3s (SpellDebuff speed=1.0) |
| Unmaker's Grasp | Nullblade | Void Strike | 20s | Self | Next attack +40 damage (+80 vs Veilstone) |

#### Combat Integration

These buffs are consumed by combat and movement systems:

| Integration Point | System | Effect |
|-------------------|--------|--------|
| Condemned | MeleeCombatSystem, RangedCombatSystem | `finalDamage *= condemned.DamageMultiplier` |
| IgniteBuff | MeleeCombatSystem, RangedCombatSystem | `finalDamage += bonusDamage`, decrement attacks, remove at 0 |
| VoidStrikeBuff | MeleeCombatSystem, RangedCombatSystem | `finalDamage += bonus` (or BonusVsCrystal if CrystalTag), consumed |
| DamageReflect | MeleeCombatSystem, RangedCombatSystem | `reflected = finalDamage * reflect`, applied to attacker |
| Fortified | MeleeCombatSystem, RangedCombatSystem | `defenseValue += armorBonus` |
| Fortified | MovementSystem | `speed = 0` (complete stop) |
| SpellDebuff | MovementSystem | `speed *= (1 - SpeedReduction)` |
| SpellBuff.SpeedMultiplier | MovementSystem | `speed *= SpeedMultiplier` |

#### UnitAbilitySystem Phases

1. **Phase 1**: Tick CooldownRemaining -= dt on all UnitAbility components
2. **Phase 2**: Process AbilityActivated entities. Switch on AbilityId, apply effect, start cooldown, remove tag via ECB
3. **Phase 3**: Tick duration timers (HealOverTime, Fortified, Condemned). Remove on expiry. HealOverTime heals proportionally each frame.

---

### 36.4 Strategic Spells (12 BFME2-Style Powers)

Dramatic, game-changing faction abilities. Each castable multiple times (cooldown-based). Managed by `SpellCastSystem` (MonoBehaviour) + `SpellState` (cooldown tracking). New effect systems: `SummonDespawnSystem`, `BurningGroundSystem`, `MindControlSystem`.

#### Spell Effect Components

| Component | Fields | Purpose |
|-----------|--------|---------|
| `SummonedUnit` | DespawnTimer | Temporary summoned troops (auto-destroy on timer) |
| `BurningGround` | DPS, TimeRemaining, Radius | Fire area denial tiles |
| `MindControlled` | OriginalFaction, TimeRemaining | Dominated unit (faction reverts on expiry) |
| `StealthTag` | TimeRemaining | Invisible to targeting beyond 3u |

#### 12 Strategic Spells

| Sect | Spell | CD | Style | Effect |
|------|-------|----|-------|--------|
| **Renewal** | Restoration Wave | 90s | Mass Heal | ALL friendly units heal 100 HP, buildings heal 200 HP (global, instant) |
| **Antiquity** | Arcane Bombardment | 120s | Artillery | 8 magic projectiles over 8s in 20u radius. Each bolt: 50 magic damage, 3u AOE |
| **Living Stone** | Earthquake | 150s | Destruction | 300 siege damage to enemy buildings in 25u (600 to walls). 2s stun on ground units |
| **Veiled Memory** | Veil of Shadows | 100s | Stealth | ALL friendly units globally gain StealthTag for 15s. Invisible to targeting beyond 3u |
| **Still Flame** | Summon Caravan Guard | 80s | Summon | 5 temporary FlameWarden units at target. Despawn after 60s |
| **Quiet Vault** | Golden Tribute | 70s | Economy | Instantly gain +500 Supplies, +200 Iron, +100 Veilstone. 30s production boost marker |
| **Mirror Rite** | Arcane Storm | 130s | Lightning | 16 lightning bolts over 8s (every 0.5s) in 20u radius. 30 magic + 10 splash per bolt |
| **Shard Judgment** | Dominate | 110s | Mind Control | Control nearest enemy unit for 30s. Faction swapped. Reverts on expiry or death |
| **Ember Ash** | Firestorm | 100s | Area Denial | 15u radius burning ground for 10s. 10 DPS to enemies inside. Grid of BurningGround tiles |
| **Hollow Brand** | Summon War Host | 120s | Summon | 3 Brandbreakers + 2 Ashblades at target. Temporary (60s despawn) |
| **Flamewrought Chains** | Chain Lightning | 90s | Chain Damage | 80 damage to primary target, chains to 5 enemies within 10u for 40 damage each |
| **Unmaker's Grasp** | Annihilation | 180s | Ultimate | Veilstone sub-node: instant kill. Veilstone main node / anything else: 500 true damage |

#### Spell Implementation Details

**Coroutine-based spells** (Arcane Bombardment, Arcane Storm): Use MonoBehaviour coroutines to spread effects over duration. Each tick spawns projectile entities or applies damage.

**Summoning spells**: Create units via `UnitFactory.Create()` at target position with `SummonedUnit` component. `SummonDespawnSystem` ticks despawn timers and destroys expired units.

**Firestorm**: Creates a grid of `BurningGround` entities (5u spacing) covering the radius. `BurningGroundSystem` deals DPS every 1 second to non-friendly units within each tile's radius. Tiles destroyed when TimeRemaining expires.

**Dominate**: Swaps target's `FactionTag.Value` to caster's faction. `MindControlSystem` ticks timer, reverts faction on expiry. Dead units have MindControlled removed immediately.

**Veil of Shadows**: Adds `StealthTag` to all friendly units globally. `TargetingSystem` skips entities with StealthTag unless attacker is within 3u (proximity reveal).

**Chain Lightning**: Iterative nearest-enemy search. Tracks hit entities via `NativeHashSet` to prevent double-hitting. 5 chains maximum from primary target.

#### Spell Casting Flow

```
Player clicks spell in UI
    -> SpellCastSystem.BeginTargeting(faction, spell)
        -> Player clicks target position
            -> SpellState.IsOnCooldown() check
                -> Switch on spell.Id: apply specific effect
                    -> SpellState.StartCooldown(faction, spellId, cooldown * (1 - SpellCooldownReduction))
```

#### Spell Cooldown Reduction

```
effectiveCooldown = baseCooldown * (1 - SpellCooldownReduction)
```

Where `SpellCooldownReduction` comes from sect passives (e.g., Veiled Memory -10%, Mirror Rite tech -10%).

---

### 36.5 Sect System Diagram

```
    SECT ADOPTION (1 RP affinity, 3 RP foreign)
    ============================================

    Each Sect Unlocks:
    +------------------+------------------+------------------+------------------+
    |    PASSIVE       |    BUILDING      |  UNIT + SKILL    |  STRATEGIC SPELL |
    |  (auto-applied)  | (buildable)      | (trainable)      | (castable)       |
    +------------------+------------------+------------------+------------------+
    | Multiplier added | Unique structure | Sect unit with   | BFME2-style      |
    | to FactionSect-  | with aura or     | activated ability | game-changing    |
    | State. Consumed  | special effect.  | (Q key / click). | power (cooldown- |
    | by 10+ game      | Built from       | Trained from     | based, targets   |
    | systems.         | chapel or        | chapel.          | area/global).    |
    |                  | unique slot.     |                  |                  |
    +------------------+------------------+------------------+------------------+



    ALANTHOR SECTS                 RUNAI SECTS                   FERALDIS SECTS
    ==============                 ===========                   ==============

    Renewal                        Still Flame                   Ember Ash
      Passive: +20% conditional     Passive: +15% trade           Passive: +12% melee
      Building: Sanctuary (heal)    Building: Flame Beacon        Building: War Pyre
      Unit: ScarGuard / RapidMend   Unit: FlameWarden / Sanction  Unit: Ashblade / Ignite
      Spell: Restoration Wave       Spell: Summon Caravan Guard   Spell: Firestorm

    Antiquity                      Quiet Vault                   Hollow Brand
      Passive: +20% research        Passive: +30% interest        Passive: 5% panic
      Building: Archive Tower       Building: Strongbox (5%)      Building: Dread Totem
      Unit: GolemAutark / Pulse     Unit: VaultKeeper / Safeguard Unit: Brandbreaker / WarCry
      Spell: Arcane Bombardment     Spell: Golden Tribute         Spell: Summon War Host

    Living Stone                   Mirror Rite                   Flamewrought Chains
      Passive: +20% wall +10% bld   Passive: +10% accuracy        Passive: 3% control
      Building: Stoneheart Bastion  Building: Glass Sanctum       Building: Binding Pillar
      Unit: StoneWarden / Fortify   Unit: Arcanist / MirrorShield Unit: Chaincaster / ChainBind
      Spell: Earthquake             Spell: Arcane Storm           Spell: Chain Lightning

    Veiled Memory                  Shard Judgment                Unmaker's Grasp
      Passive: +15% fog vision      Passive: +10% all income      Passive: +20% vs Veilstone
      Building: Veil Spire (fog)    Building: Tribunal (slow)     Building: Purge Altar
      Unit: Adept / Dispel          Unit: Judicator / Condemn     Unit: Nullblade / VoidStrike
      Spell: Veil of Shadows        Spell: Dominate               Spell: Annihilation
```

---

## 37. Unit Sandbox (balance-testing tool)

**Scenarios ▸ "Unit Sandbox (place any unit, live SO editing)"**
(`ScenarioType.Sandbox`, scene `Scenario_Sandbox`).

An empty flat map with no starting units, no AI and no victory check — you
build the board yourself and tune it while it runs. It exists because every
other scenario is a hardcoded layout in `ScenarioSetup.cs`, so trying a new
matchup used to mean editing C# and recompiling.

| Piece | Where |
|-------|-------|
| Palette, live resync, result readout, Research tab | `Presentation/UI/Ingame/SandboxPanel.cs` |
| Scenario hook (mounts the panel, spawns nothing) | `ScenarioSetup.SpawnSandbox` |
| Click suppression while armed / hovering | `RTSInputManager.ShouldIgnoreWorldClick` |
| Bottom-band HUD reservation | `GameUIManager.ReservedBottomScreenHeight` |
| Influence erase (added for the brush) | `PlayerInfluenceMap.Erase` |

### Research tab (2026-11-29)
Every technology in the catalog, grouped by the building that researches it
(culture-gated ones under "<building> - <culture>", the monument ruin buffs in
a group of their own), with a tick per technology for the faction picked at the
top. Prerequisites, level gates and costs are ignored - it is a test switch.

- **ON** calls `FactionResearchState.CompleteResearch`, the same event a
  finished research fires, so the faction's units already on the board get it.
  Units placed afterwards get everything researched too: `Spawn` runs
  `TechEffectSystem.ApplyCompletedTechEffects`, as `TrainingSystem` does.
- **OFF** has no un-apply in the game (research is permanent), so it calls
  `FactionResearchState.RevokeResearch` (test tools only) and **rebuilds the
  board** through `RespawnAll` - every recorded placement comes back without
  the technology, at full health and at its placed position.
- **All listed ON / OFF** act on the rows the filter shows.

Check it without a mouse: `Waning Border > Debug > Sandbox: Research Tab
Self-Test`.

### Placing
Two palette tabs, **Units** and **Buildings**. Pick an entry, pick a faction,
then click the ground. The brush stays armed for repeat placement;
**Ctrl+click** places one and disarms, **RMB / Esc** cancels.

Units take a brush size (x1/x5/x10/x20) and drop as a centred square block.
Buildings always place **one** — footprints differ per building and
`BuildingFactory.Create` snaps every placement to the 2 m build grid, so a
multi-brush would stack structures on the same cells. That same factory call
produces a **completed** structure: `UnderConstruction` is added by the player
placement path, not by the factory.

All eight factions are available, which is why `PreInit` raises `TotalPlayers`
to 8 for this scenario: `EconomyBootstrap` only creates that many banks, and an
entity whose faction has no bank trips every system that reads one.

### Grouping
The list is collapsed into one foldout per TechTree branch — **Age 0**,
**Alanthor**, **Runai**, **Feraldis**, **Sects**, **The Curse** — plus two
that keep what a player never trains or places out of the real roster
(2026-11-29): **Parts (made by the game)** (wall and palisade sections, gates
and wall towers, the engine an emplacement mounts, the Healing Ward) and
**Not in the game (no trainer)** (units no building's `trains[]` lists —
derived, so a unit leaves it the day something trains it). An empty group is
not drawn, so an Age 0 + Alanthor build shows no Runai or Feraldis header.
Rows read **"Name  (id)"** — the name the game shows, then the id the
factories use (the Militia is `Spearman`) — are sorted by name, and the filter
matches either. Typing in the filter box expands
every group with a hit; clearing it collapses back.

Culture comes from the **id prefix**, as it does at runtime (`Alanthor_`,
`Runai_`, `Feraldis_`, `Sect_`; the Sect of Renewal's works are `Renewal_`).
The prefix-less exceptions are `King Lexor`, `ArcheryRange` and
`VaultOfAlmierra` (Alanthor); everything else without a prefix — the Mine and
Veilstone Mine included — is Age 0. Nothing is hidden: what is not roster
sits in the two groups above.

### Editing stats without leaving play mode
`TechCatalog.TryGetUnit` / `TryGetBuilding` call `so.ApplyTo(cached)` on
**every** lookup, so an Inspector edit to a `UnitDefSO` / `BuildingDefSO` is
already visible to the next entity spawned — no catalog reload, no domain
reload, no recompile. The panel closes the other half: it snapshots each type's
def and pushes what changed onto entities **already on the field**, at 10 Hz.

It is a **change propagator, not a clamp** — it applies deltas, and only for
fields that moved. Re-pushing every field every tick would stomp research
bonuses, rank bumps and ability buffs the moment they applied. HP changes
preserve the wound fraction, so an entity at 50% stays at 50% of the new
maximum rather than silently healing mid-fight.

Live-syncable (shared components, every write `HasComponent`-guarded, which is
what lets one code path serve both kinds): `Health.Max`, `MoveSpeed`, `Damage`,
`AttackCooldown`, `LineOfSight`, `Radius`. Buildings carry no
speed/damage/cooldown in their def, so those stay 0 and never register as
changed.

**Not** live-syncable: anything held in a type-specific state struct —
`ArcherState.MinRange`/`MaxRange`/`AimTimeRequired`, projectile trajectory and
speed, the `Defense` block, building levels. **Respawn all** covers those: it
replays every recorded placement through the factories, so the board comes back
fully current with the SOs.

Units are identified by their `UnitTypeId` stamp; buildings carry no
equivalent, so the panel remembers what it placed (`_buildingIdByEntity`) —
complete by construction, since nothing else spawns in this scenario.

### Result readout
Damage is measured by watching `Health` deltas, the same way `DamageNumbersUI`
does — that covers melee, projectiles, AoE, spells, burn DOT and regen without
hooking a single combat system, and it only reads, so nothing can desync.

Per faction and per type (buildings marked `[B]`): alive/spawned, damage taken,
losses, healing received, and time to resolve (the clock freezes when one side
is left standing). Damage **dealt** is reported per side only, derived as the
sum of what every other side took — per-type attribution would need
attacker-side hooks and is deliberately not claimed.

### Terrain brush
A third tab, **Terrain**, paints three map layers. Hold LMB and drag; stamps
are throttled to 25/s so a slow drag does not deposit repeatedly into one cell.
Paint / Erase toggle, radius 2-60 m, strength 0.05-1.

| Layer | Writes to | Notes |
|-------|-----------|-------|
| **Blood** | `BloodMap` | `AddBlood` has a FIXED 2.5 m splat, so a wide brush **tiles** splats across the disc at `BloodMap.SplatRadius` spacing rather than passing a radius. Erase is `BloodMap.Drain`, which does take one. |
| **Curse** | `PlayerInfluenceMap` ch.8 **and** `VeilField.Saturation` | The curse has two layers and the brush writes both. What you SEE is the curse influence channel; what SIMULATES is the crust byte grid. In a match only the crust is authored and `VeilFieldSystem` deposits the channel from it - but that system is gated `RequireForUpdate<BorderNodeState>` ("no wells, no veil") and the sandbox starts with none, so painting saturation alone rendered **nothing**. The channel is now deposited directly; the crust write is best-effort on top (`-1` cells = this map has no veil field). Writing crust bumps **`Generation`** - `VeilNavStampSystem` re-mirrors impassable crust into the nav field only when that counter moves - after `CompleteAllTrackedJobs`, since `VeilFieldSystem` jobs share the array. |
| **Player influence** | `PlayerInfluenceMap` | `Deposit` into the brush faction's channel (0-7). |

`PlayerInfluenceMap.Erase` was added for this: `Deposit` clamps only the UPPER
bound, so a negative amount would drive cells below zero and leave territory
needing an equal positive deposit before it read as neutral again. Erasing is a
distinct operation, not negative depositing - the same relationship
`BloodMap.Drain` already had with `AddBlood`.

**These are live simulations, not a canvas.** Painted influence decays toward
neutral, blood decays inside influence, and the curse crust grows and recedes by
its own CA rules. The panel says so on screen, because otherwise fading paint
reads as a broken brush.

While the Terrain tab is open the brush owns the mouse outright
(`IsPlacing` is unconditionally true), so a drag paints instead of box-selecting.
Switch tabs to get selection back.

### Screen layout
Both overlays sit in the **top corners**. The in-game HUD owns the bottom band
across the full width (bottom-left dock, actions panel, minimap) and the match
clock owns top-centre, so the sandbox reads both reservations —
`GameUIManager.ReservedBottomScreenHeight` and
`GameClockHUD.ReservedScreenHeight` — rather than hardcoding rects. A HUD
re-layout moves the sandbox with it instead of silently overlapping; this is
the same contract `TopChoiceBar` already has with the clock. The readout is
height-capped and scrolls internally so it can never grow down into the HUD.

Speed controls (pause / .25x / **.5x** / **.75x** / 1x / 2x / 4x) drive
`Time.timeScale`, on every tab, split across two rows because seven buttons do
not fit one row at the panel width. The sub-1x steps are the ones that earn
their place in a balance tool - .5x and .75x are where a fight is slow enough to
read individual trades without the .25x crawl. The panel restores the scale to 1
on unload, since it is global and survives a scene load.
