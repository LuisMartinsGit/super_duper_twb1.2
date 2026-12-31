# Age 1 — Runai

> **2026-12-30 ([decision 154](Unification_Decisions_2026-10-03.md)):** a new economy (§ 3). Trading Posts and Mines pay the bank themselves, as much as Alanthor's. **One fleet of caravans** drives between Thessara's Crossing and the posts: slow, tough carts with soldiers of their own, **one good each, chosen by the player**, paid by the length of the road. **The Call** is a button on a caravan and on every hero (§ 8.1). Gone: stock and depots, the distance premium, Long-Haul Tariffs, Market Rights, the Waystations' tax and market, and the Sanctuary's sale of veilstone.

> **2026-12-29 ([decision 153](Unification_Decisions_2026-10-03.md)):** the Fortress has a panel of its own (§ 7.1): a Runai Worker and a Runai Scout, the two heroes, and four new techs - **Scouting Balloons, Sandcutting, Wayfinding, Desert Trials**. The Scout sends and leaves **balloons** (§ 6.7). The tool tiers come with the Fortress's levels; Pack Animals and Dune Riders are deleted.

> **2026-11-09 ([decision 42](Unification_Decisions_2026-10-03.md)):** veilstone is the only crystal; every veilsteel price is veilstone (2 per veilsteel); the tech names read "Shard …" (ids unchanged). Ground no longer decays when its soldiers leave — see Territory_Claims.md § 2.2.

> **2026-11-07:** heroes changed. [Heroes.md](Heroes.md) is canon for hero stats, levels, auto-cast (no manual hero abilities below level 10; reach = the hero's line of sight), level-10 abilities, revival at the same level, and who carries the Shardroot. Text here that disagrees is out of date.

> **Nomad traders who hold the curse sacred.** The Runai do not dig the
> curse's crystal and they do not fight it: they build Sanctuaries over it,
> pray, and in the end command it. Their ground pays like anyone's; their
> **wealth is on the road**: heavy carts between Thessara's Crossing and their
> posts, worth the more the longer the way, each with its own soldiers. Their
> army fires on the move, climbs walls and flies its siege over them.
>
> **Doc version: 2026-10-14 — second design pass (developer direction, chat
> 2026-10-14), its economy replaced on 2026-12-30 (above).** What stands of it:
> Sanctuaries produce religion points only; Waystations are watch towers; every
> caravan has an **escort squad**; caravans travel the **road graph**
> ([Roads.md §0](Roads.md)); four trainers in Alanthor's shape; flying siege;
> wall scaling; **The Call**. Earlier text is in git history.
>
> **Data lives on the SOs** ([Unification decisions](Unification_Decisions_2026-10-03.md)):
> this doc keeps rules and reasons. Every cost, HP, damage, range, time,
> rate and multiplier is on the Runai SOs under
> `Assets/GameData/TechTree/Civs/Runai/` (and `Age0/Buildings/ThessarasCrossing/`)
> or on the named config asset (`RunaiTradeSystem.asset`,
> `RunaiSanctuarySystem.asset`, `RunaiCombat.asset`); on a conflict the SO
> wins. **Every Runai number is a placeholder** until the first balance pass.
>
> **See also:** [Overview.md § Movement axis](Overview.md), [Age_0.md](Age_0.md),
> [Age_1_Alanthor.md](Age_1_Alanthor.md), [Age_1_Feraldis.md](Age_1_Feraldis.md),
> [Veilstone_Economy.md](Veilstone_Economy.md) §3.3, [Territory_Claims.md](Territory_Claims.md),
> [Roads.md](Roads.md), [Combat_Pacing.md](Combat_Pacing.md).

---

## 1. Identity

| Aspect | Runai |
|---|---|
| Relationship to movement | **Embodies it** — the wealth is what the caravans carry, and a longer road pays more |
| Relationship to the curse | **Sacred.** Sanctuaries on veilstone outcrops make religion points; the curse never targets a territory that holds one; the Sanctuary ladder ends in command of the curse (§5) |
| Economy signature | **Caravans** (§3) |
| Combat signature | Fires on the move, scales walls (§6.5), flies its siege (§6.4) |
| Identity-defining absences | **No walls** (palisades stop at age-up, as for Alanthor) and **no Houses** (full population at age-up; the Hut becomes the Waystation, §4.3) |

### 1.1 Look (art direction)

**Monumental sandstone** — Arabian / Egyptian temples: domes, open
colonnades. **The core of the look is awnings, drapes and floating sections of the
building** (2026-12-27): silk flowing in the wind, and domes, tower heads and pavilions
that hang in the air on magic. Air balloons are a rare extra, not on every building.
**Palette: sandstone, silver, teal (drapery), purple (decoration).**

**All of them are painted (2026-12-28), and no balloon is left:** the Fortress, the Temple of
Ridan, the Trading Post, the Mine, the Sanctuary, the Waystation, the Route Guard, the
Arrowyard, the Grazing Grounds, the Wagonworks and Thessara's Crossing. **What each looks like
at its levels is in [Art_Direction.md](Art_Direction.md) § 6.8.** The models come from
`tools/blender/painted_buildings/runai/` and go in through `Waning Border > Art > Painted
Buildings`.

*Before (2026-10-14 to 2026-12-28)* they were composed from the Synty Fantasy Kingdom kit by
`GameSystems/Editor/PrefabAuthoring/RunaiKitAuthor.cs`, with a balloon each from L3:

| Building | Form | Path |
|---|---|---|
| Fortress | domed palace, pointed iwan, minarets (2 → 4) | `Runai/Lv1..3` in the Fortress prefab |
| Route Guard | pylon-gated drill court, colonnaded hall, teal-domed towers | `Runai/Lv1..3` in the Barracks prefab |
| Trading Post | silk market stall, domed kiosk | `Runai/Lv1..3` in the Gatherer's Hut prefab |
| Arrowyard | colonnade gallery over a target range, loggia, archers' tower | own variant prefab |
| Grazing Grounds | arcaded stable, paddock, silk pavilion | own variant prefab |
| Wagonworks | silk canopy over the slip, balloon envelope, crane | own variant prefab |
| Sanctuary | teal-domed shrine, colonnade ring, lantern balloons | own variant prefab |
| Thessara's Crossing | great silver dome, four iwans, four minarets, balloons | one form |
| Waystation | road tower with lantern dome and balcony | per-level prefabs on the level SOs |
| Mine | pithead under silk, headframe, balloon hoist | `Runai/Lv1..3` in the Mine prefab |

Runai **units** still borrow existing models.

---

## 2. Age-up — Thessara's Crossing

**Thessara's Crossing is the Runai landmark** ([Age_0.md § Age-up by landmark](Age_0.md)):
building it in Age 0 is the age-up into Runai. It is filed in
`Age0/Buildings/ThessarasCrossing/` beside the Vault and the Keep; its
research is post-age-up Runai content and files in
`Civs/Runai/Buildings/ThessarasCrossing/Research/`. One per faction. It is
the **home of the caravans** (§3.2) and of the trade research (§7.2). The AI
sites it like the Fiendstone Keep — at the base's chokepoint — and ignores
the wall-ring reservation (the Runai never wall it).

| Age 0 entity | Becomes | Notes |
|---|---|---|
| Shelter (`Fortress`) | **Fortress** | takes the caravans in while the Crossing is down (§3.2); levels `Civs/Runai/Buildings/Fortress/Fortress_Lvl1..3` |
| Worker | **Runai Worker** (`Runai_Worker`) | the Alanthor Worker in the Runai's own dress, with the same numbers: builds and repairs. **Desert Trials** arms it (§7.1). The Workers on the field change at once |
| Scout | **Runai Scout** (`Runai_Scout`) | the Alanthor Scout, and it can send a balloon (§6.7). Changes at once too |
| Barracks | **Route Guard** | the infantry trainer |
| Hut | **Waystation** | standing Houses **collapse** at age-up; a Hut built after it is a watch tower that speeds caravans up (§4.3); provides no population |
| Gatherer's Hut | **Trading Post** | makes supplies; an end of the caravans' roads (§3.1) |
| Mine | Mine | makes iron; an end of the caravans' roads (§3.1) |
| Veilstone Mine | **Sanctuary** | converted in place (§5) |
| Temple of Ridan | Temple of Ridan | the same building with a look of its own: awnings, drapes, a floating dome and floating tower heads (Art_Direction.md § 6.8) |
| Palisade | stays timber; no new palisade | as for Alanthor |

**Population:** the full game cap from age-up (`RunaiPopOverride`). **Every
standing House collapses at age-up** (2026-10-14) — the Runai need no housing,
and a Hut built from then on is a Waystation.

---

## 3. The economy — ground and road

### 3.1 The ground

- **Trading Posts** (supplies) and **Mines** (iron) pay the bank by themselves, at
  home and abroad, and as much as Alanthor's Guild and Mine at the same level and
  for the same price of a level. Held ground pays as for every culture.
- **A veilstone outcrop pays the Runai no veilstone**, with a Sanctuary on it or
  without. The Sanctuary makes religion points and nothing else (§5.1).

### 3.2 The fleet

Thessara's Crossing keeps **one fleet of caravans** (`Runai_Caravan`), free: the
number is `fleetByLevel` on `RunaiTradeSystem.asset`, one step per **Caravans**
research (§7.2). More posts do not mean more caravans, only longer roads to choose
from.

- **A slow, tough cart**: slower than any soldier, with the health of a small
  building and heavy armour. It costs no population, claims no ground and takes no
  orders but the two below.
- **Its cargo is one good: supplies, iron or veilstone.** The player chooses it,
  caravan by caravan on the caravan's own panel, or by number at the Crossing (a
  column per good: plus, how many, minus). The choice counts from the **next
  loading**. A caravan nobody has chosen for takes what the fewest others carry,
  veilstone first. It is worth the same number of units whichever good it is.
- **Its road** runs between the Crossing and one **post**: a finished Trading Post,
  Mine or Sanctuary of the faction. By itself it takes the one that brings the most in a
  minute, and every other caravan on a road makes that road a worse choice (`sharePenalty`):
  the long roads are shared out before anyone takes a short one. **A right-click on another
  post** sends it there from now on, a right-click on the Crossing leaves the choice to it
  again.
- It is **loaded both ways and paid at each end**: it stands for `loadSeconds`, takes
  its cargo, drives, and is paid when it arrives. What a trip pays is settled when it
  leaves.
- **While the Crossing is down the Fortress takes its place** until it is rebuilt.
  With neither, the caravans wait.
- **A lost caravan** comes back free after `respawnSeconds`. **Whoever destroys one
  gets half of what it carries** (`lootShare`).
- **The cargo shows on the wagon**: sacks for supplies, bars for iron, crystals for
  veilstone, in up to three heaps, the higher the more it is worth; an empty wagon looks
  empty.
- Every payment rises over the place as "+N [icon]" (`ResourceGainPopups`).

### 3.3 What a trip pays

`payPerMetre` x road x (1 + road / `bonusLength`) x the load, with the road counted up to
`roadCap`. So a road twice as long pays more than twice, and more by the minute too, up to
the cap: beyond it the way only takes longer. The load grows with **Bigger Loads** (§7.2).
**Swift Wheels** make the same road shorter in time.

The measure is Alanthor's income beside its extractors: a fresh fleet on short roads earns
what a pair of Farms earns, a fully researched one on long roads what level 3 Farms and a
full Vault earn. How long the roads are is up to the player, and so is the danger on them.

### 3.4 The soldiers of a caravan

Every caravan has its own **squad** (`escortSquads`), from the first day, free and without
population. It grows with the **Escort** research (§7.2). They are `Runai_EscortGuard`
(melee), `Runai_EscortArcher` (ranged) and `Runai_EscortRider` (cavalry).

- They walk beside their caravan and **go for enemy soldiers and creatures of the curse
  that come within `guardRadius` of it**, not for Workers, Scouts or buildings.
- **When they or the caravan are attacked they pursue**, up to `chaseRadius` from the
  caravan. Then they turn round, and take on nobody new before they are back at it.
- **The caravan waits** while they fight, for `fightWaitSeconds` at most: then it drives on
  and they follow.
- The fallen are replaced when the caravan stands at the Crossing again.
- They are nobody's to command until **The Call** (§8.1).

### 3.5 Why

Alanthor holds ground and grows rich behind walls, Feraldis raids. The Runai can earn as
much as Alanthor only by driving far, and what drives far can be cut off. The enemy knows
where the road leads; the player decides how long it is, what is worth carrying, and when
to take the soldiers away from it. Feraldis hunts the caravans; the AI of every culture
targets them (§9).

---

## 4. Buildings

| Building | Role |
|---|---|
| **Route Guard** (cultured Barracks) | infantry: 3 melee tiers (§6.1) |
| **Arrowyard** (`Runai_Arrowyard`) | ranged: 3 tiers, stronger than Alanthor's (§6.2) |
| **Grazing Grounds** (`Runai_GrazingGrounds`) | cavalry: 2 melee + 1 ranged cavalry (§6.3) |
| **Wagonworks** (`Runai_SiegeWorkshop`) | siege, flying (§6.4) |
| **Trading Post** (cultured Gatherer's Hut) | supplies (§3.1) |
| Mine | iron (§3.1) |
| **Waystation** (cultured Hut) | §4.3 |
| **Sanctuary** (`Runai_Sanctuary`) | §5 |
| **Thessara's Crossing** | landmark, home of the caravans, trade research |

All trainers level L1-L3 (level SOs in their folders). The **Waystation
levels** too (`Waystation_Lvl1..3`). As for every culture, a level is
**faction-wide per building type** — one level-up raises every building of
the type, and new ones are built at it
([Overview.md § Building levels](Overview.md#building-levels-faction-wide)).

### 4.3 Waystation — the Runai watch tower

- The cultured Hut. **Free placement** — anywhere on owned ground, no route
  rule. **No garrison.** **At most 20.**
- It **shoots arrows** like a watch tower; its levels (L1-L3) raise the
  attack (the authored `attack` on its level SOs).
- **Caravans within `waystationRadius` move faster** (`waystationSpeedPct`);
  Road March (§7.3) extends that to every Runai unit.
- It taxes nothing and is no market (decision 154).
- No population. **At most 20** per faction (the Hut SO's `maxPerFaction`).

### 4.7 Retired

`Runai_Outpost`, `Runai_TradeHub`, the old chain `Runai_TradingPost`,
`ThessarasBazaar`, `Runai_Vault`, `Runai_VeilsteelFoundry`, the
trader-warriors (`Runai_TraderWarrior`) and the Runai Catapult.

---

## 5. The Sanctuary and the curse

### 5.1 The building

- **Built atop a veilstone outcrop.** By default on an **Inactive** outcrop
  only; **Consecrated Ground** (Sanctuary research) lets it be built on a
  **Cursed** one — in ground the curse holds too (the Runai exception to the
  build gate, [Territory_Claims.md §5](Territory_Claims.md)) — where the curse
  node **sleeps** (raises no garrison).
- It **never drains the outcrop**, and it **produces only religion points**
  (`rpPerMinute`, more on a cursed outcrop).
- It sells nothing (decision 154): the Runai's veilstone comes on their caravans (§3.2).
- **The curse never targets a territory that holds a Runai Sanctuary** — no
  curse wave, raid or conquest is sent at it.
- Levels L1-L3 (`Sanctuary_Lvl1..3`); the ladder below is gated on them.

### 5.2 The curse ladder (Sanctuary research)

| Tech | Gate | Effect |
|---|---|---|
| **Veiled Pilgrims** | L1 | curse units never auto-target Runai caravans, escorts or workers |
| **Consecrated Ground** | L1 | Sanctuaries may be built on Cursed outcrops (§5.1) |
| **Hushed Veil** | L2, after Veiled Pilgrims | curse units notice Runai units only up close; no curse wave is sent against the faction |
| **Communion** | L2, after Hushed Veil | Runai units regenerate on curse-held ground |
| **Veilbound** | L3, after Communion | curse units near a Sanctuary join the faction, one at a time |
| **Voice of the Veil** | L3, after Veilbound | **peace with the curse** (`Alliances`) and Veilbound reaches far — the Runai control the curse |

The Shardroot rule stands above it: a Runai holder of the Shardroot loses the
peace while holding it.

---

## 6. The army

Same tiers as Alanthor: **three melee, three ranged (stronger), two cavalry
plus one ranged cavalry, and siege.** Every combat unit carries a class tag
and a weight tag ([Combat_Pacing.md](Combat_Pacing.md)).

### 6.1 Route Guard — infantry

| Unit | Gate | Tags | Bonus vs | Role |
|---|---|---|---|---|
| Spearman | — | Infantry, Light | Cavalry | the Age 0 line unit |
| **Dune Guard** (`Runai_DuneGuard`) | L1 | Infantry, Light | Siege | line infantry |
| **Road Warden** (`Runai_RoadWarden`) | L2 | Infantry, Heavy | Cavalry | the escort; Escort Duty |
| **Sandstrider** (`Runai_Sandstrider`) | L3 | Infantry, Light | — | elite, fastest foot |

### 6.2 Arrowyard — ranged

| Unit | Gate | Tags | Bonus vs | Role |
|---|---|---|---|---|
| **Skirmisher** (`Runai_Skirmisher`) | L1 | Ranged, Light | Infantry | javelins |
| **Slinger** (`Runai_Slinger`) | L2 | Ranged, Light | Cavalry | long reach, fast |
| **Sun Archer** (`Runai_SunArcher`) | L3 | Ranged, Light | — | top of the ladder; out-hits the Longbowman |

### 6.3 Grazing Grounds — cavalry

| Unit | Gate | Tags | Bonus vs | Role |
|---|---|---|---|---|
| **Raider** (`Runai_Raider`) | L1 | Cavalry, Light | Ranged | fastest cavalry |
| **Horse Archer** (`Runai_HorseArcher`) | L2 | Cavalry, Ranged, Light | Infantry | ranged cavalry; fires on the move after Parthian Shot; **can hit flying machines** |
| **Camel Lancer** (`Runai_CamelLancer`) | L3 | Cavalry, Heavy | Cavalry | heavy cavalry |

### 6.4 Wagonworks — flying siege

| Unit | Gate | Tags | Bonus vs | Role |
|---|---|---|---|---|
| **Sky Barge** (`Runai_SkyBarge`) | L1 | Siege, Flying | Building | a balloon bomber; **replaces the Catapult** |
| War Wagon (`Runai_WarWagon`) | L2 | Siege, Heavy | — | carries a squad, fires on the move |
| Siege Caravan (`Runai_SiegeCaravan`) | L3 | Siege, Heavy | Building | long-range building killer |

An attack of any of them is **one shot**, worth the damage on its SO, and a Sky Barge's bomb
lands where it was aimed, like the stone of the Catapult it replaces (2026-12-31, decision 161).

**Flying units** (`FlyingTag`) **ignore pathfinding** — they move in a straight
line over walls, cliffs, water and forests — and **can be hit only by
ranged units** (damage type Ranged: archers, skirmishers, the Horse Archer…,
the War Wagon with the squad that shoots from it: decision 160),
**ballistas** (the Alanthor Ballista, the emplaced ballista, a tower's
ballista bolt) **and buildings that shoot** arrows or bolts (2026-12-30,
decision 157). Melee units cannot touch them, and neither can anything thrown
at the ground: a Cannon, a catapult, the Keep's Trebuchet, any splash.

### 6.5 Wall scaling

**Scaling Hooks** (Route Guard research): Runai **infantry** may climb onto the
**rampart** of an enemy stone wall anywhere along it — not only through a
hub, tower or gate — and fight on the deck or drop down inside. Cavalry,
siege and workers cannot.

### 6.6 Autonomous

`Runai_Caravan` and the escort units (§3.4).

### 6.7 The Scout and its balloons

A **balloon** sees, and does nothing else. It takes no orders and no population, holds
no ground, and counts neither as an army nor as a loss: not for the score, not for
defeat, not for religion points or experience.

- **Send Balloon** (every Runai Scout, on order): the player points, and a balloon
  leaves the Scout in that direction. It flies in a straight line over walls, cliffs,
  water and forests until it reaches the edge of the map, and is gone there. The click
  only gives the direction: it may lie in the dark, and no distance is too far.
- **Scouting Balloons** (Fortress research, §7.1): on its way a Scout leaves a balloon
  behind every `dropSeconds`. It hangs where it was left for `hangSeconds`. A Scout that
  stands still leaves no second one while its last one still hangs over it.
- It **can be shot down**, by the same ones that hit a Sky Barge (§6.4): ranged units,
  ballistas and buildings that shoot. Melee units cannot reach it, and a blast on the
  ground passes under it. **A building goes for it last** (2026-12-30, decision 157): a
  balloon only sees, so whoever else is in reach comes first, unless its owner tells it
  to shoot the balloon.
- Its health, sight and speed are on its own SO (`Runai_ScoutBalloon`); the two times are on
  `ScoutBalloonSystem.asset`.

---

## 7. Research

Every Runai tech is **faction-wide** (decision 31). Each trainer carries a
weapon ladder, a veterancy ladder and — in place of an armour ladder — a
**Stride ladder**; siege keeps an armour ladder.

### 7.0 Trading Post (the cultured Gatherer's Hut)

**Supply Survey I-III** (2026-10-20, gated Trading Post L1 / L2 / L3): every
Trading Post also produces supplies a minute, drawn from no node
([Veilstone_Economy.md §5.2](Veilstone_Economy.md); the surveys were cut on 2026-11-09, and
nodes never run out since [decision 55](Unification_Decisions_2026-10-03.md), so there is nothing to outlive). It is paid to the bank like all
the post makes.

### 7.1 Fortress

The panel (developer, 2026-12-29), four cells a row:

| | | | |
|---|---|---|---|
| Worker | Scout | Caravan Master · L2 | Wayfinder · L3 |
| **Scouting Balloons** | **Sandcutting** | **Wayfinding** | **Desert Trials** |
| Field Intelligence · L3 | | | |
| | | | level up |

- **Scouting Balloons**: Scouts leave balloons behind them (§6.7).
- **Sandcutting**: every building costs less, by the share on its SO. It is the price of
  placing one: a repair follows the lower price, a cancelled or demolished building gives
  back what was really paid, and raising a building's level costs what it did.
- **Wayfinding**: every building of the faction sees further, by the share on its SO: the
  standing ones at once, new ones when they are finished. (The Wayfinder's first ability
  has the same name, §8.2. They have nothing to do with each other.)
- **Desert Trials**: Workers have twice the health and a modest ranged attack. An armed
  Worker shoots what it is told to shoot. With nothing to do it also shoots an enemy that
  comes within its reach, but it never runs after one and never leaves its work for one.
  Sent on an attack-move it fights its way along like a soldier.
- **Field Intelligence** is every culture's ([Territory_Claims.md §7.4](Territory_Claims.md)).
- **The tool tiers come with the level**, as for Alanthor (decision 53): Iron Tools at L2,
  Veilstone and Shard Tools at L3. They are never researched.
- **Stone Tools and Armed Scouts have no cell**: they belong to the Shelter. A Runai side
  researches them before it ages up or not at all, the computer like a player (`closedTo` on
  their SOs).
- **Pack Animals and Dune Riders are deleted** (decision 153): they have no cell.

### 7.2 Thessara's Crossing

The panel (developer, 2026-12-30), four cells a row, and beside it a column per good with
plus, the number of caravans that carry it, and minus (§3.2):

| | | | |
|---|---|---|---|
| **Caravans** I-III | **Bigger Loads** I-III | **Swift Wheels** I-II | |
| **Strong Axles** I-II | **Wagon Archers** | **Hunker Down** | |
| **Escort** I-III | **Hardened Escorts** I-II | | |

- **Caravans**: the fleet grows, a step each (§3.2).
- **Bigger Loads**: every trip pays more (`loadMultipliers`).
- **Swift Wheels**: caravans drive faster.
- **Strong Axles**: caravans have more health, then more armour.
- **Wagon Archers**: a caravan shoots back at what attacks it.
- **Hunker Down**: a caravan that falls to half its health stops and is hard to hurt for a
  while, by itself, once until it is mended above half again.
- **Escort**: the squad of every caravan grows (§3.4).
- **Hardened Escorts**: its soldiers are tougher and hit harder.

### 7.3 Route Guard

Weapons, Stride, veterancy; **Road March** · **Escort Duty** · **Desert Cloaks**
· **Scaling Hooks** (§6.5).

### 7.4 Arrowyard

Arrow tiers, Stride, veterancy; **Fletching** (range).

### 7.5 Grazing Grounds

Lances, Stride, veterancy; **Remounts** · **Parthian Shot** · **Feigned Retreat**.

### 7.6 Wagonworks

Munitions, plating, crews; **Wagon Laager**.

### 7.7 Sanctuary

§5.2.

---

## 8. Heroes and abilities

### 8.1 The Call

It takes the soldiers of the caravans and makes them the player's own for `callSeconds`. They
take orders like any unit and cost no population. Two places have the button:

- **A caravan**: its own squad, where it stands. The caravan drives on alone. With several
  caravans selected, all their squads.
- **A hero**, and the Caravan Master: every squad in the hero's territory **and in the
  territories bordering it** appears beside the hero.

The player presses it. It is the one ability below level 10 a hero of a player's does not cast
by itself ([Heroes.md](Heroes.md) §3), because it leaves the caravans without soldiers. **Return to
Wagons** sends them back early: on the caravan its own, on the called soldiers all of them.
Then, or when the time is up, they walk back to their caravans; nobody guards those until
they are there. That is the price of an extra army. Its cooldown is long and on the ability's SO;
pressed where nobody can come, it costs none. A called soldier rides in no War Wagon and mans
no wall.

Workers and Litharchs do not have it any more (decision 154).

### 8.2 The Wayfinder

`Runai_Wayfinder`, Fortress L3, one per faction, levels 1-10 from kills:
Wayfinding (1), Mirage (3), Caravan of Swords (5), Exodus (10). Has
The Call (§8.1).

### 8.3 The Caravan Master

`Runai_CaravanMaster`, Fortress L2, one per faction: caravans near him are
faster, and one that leaves while he stands by carries more. **Scatter** turns
every caravan in reach back to the nearer end of its road; one that comes back to
where it loaded is not paid. Has The Call (§8.1).

---

## 9. AI

- **Every AI goes for caravans**: an army takes one it sees for its objective and follows it
  as long as it sees it, and soldiers break off for one that passes. There are no
  parties sent out for them alone: a wave is the whole army
  ([decision 111](Unification_Decisions_2026-10-03.md)).
- The Runai AI: chooses Thessara's Crossing, builds the four trainers, levels
  them, trains every tier, builds Sanctuaries and Waystations, researches
  the caravans, their soldiers and the curse ladder. It researches the four Fortress
  techs, and its Scouts send their balloons over ground it has not seen for long.
- **Its caravans** ([Game_AI.md § 7e](Game_AI.md)): it loads them with what it lacks, lets them
  choose their roads, buys what raises their income step by step so that it earns what the
  Alanthor AI gets out of its Farms and its Vault at the same minute, and presses The Call
  when a hero of its is in a fight that can go either way. Its army count leaves the
  caravans' soldiers out.

---

## 10. Open items

- The art of the wagons, their cargo, the soldiers and the Crossing: stand-ins (§3.2, decision 154).
- Every number (all placeholders).
