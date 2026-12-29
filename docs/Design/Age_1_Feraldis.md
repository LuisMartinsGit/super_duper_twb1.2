# Age 1 — Feraldis

> **2026-12-27: THE BASIS, BUILT ([draft](Feraldis_Basis_Draft.md), confirmed by the
> developer).** This block wins over every block below it. Numbers are on the
> SOs, `Economy/FeraldisEconomy.asset`, `Ritual/Rituals.asset` and
> `Buildings/GreatForge/GreatForgeSystem.asset`; none has been playtested.
>
> **Population.** Feraldis fill the same cap as everyone (`populationCap`). A
> great unit takes population like any soldier: about ten for the Reaver and the
> Hailbringer, more for the Trampler, the Wallbreaker and the Crowned (its SO). Its
> place is **held from the moment it is paid for until it stands, and again while
> it lies dead**, as long as its building stands: new Thralls cannot fill it
> (`RitualHall.Reserved`). A drawing is refused when there is no room.
>
> **Slaves** are capped at `slaveCap`, standing and in training. Every Hut makes
> one free Slave a minute whatever its level, and waits at the cap.
>
> **Crews.** The Labor Camp, Mine, Veilstone Mine and Great Forge each take four
> Slaves, and each Slave brings in a quarter. No crew, no income; a full crew
> earns more than Alanthor's building of the same level.
>
> - *One building:* a wanted crew from none to full, plus and minus. Idle Slaves
>   walk in until it is met and replace the dead.
> - *The whole drove:* selecting any extractor also shows one column for each
>   resource (plus, its Slaves, minus). Plus sends one crew to the nearest building with
>   room: the nearest idle Slaves, or with none idle the nearest from the
>   resource with the most. Minus frees the smallest crew.
> - **They work inside** (2026-12-28, [decision 146](Unification_Decisions_2026-10-03.md)):
>   a Slave that arrives goes into the building and leaves the map. Nobody can
>   pick a crew off any more; when the building falls, its crew stands on the ground
>   beside it, alive. A Slave that is called away steps out first, and one that is
>   worked to death or fed to the Soulforge is carried out and leaves its blood there.
> - **What the building has inside stands over it**, always: how many of how many,
>   and what they bring in a minute, on an empty building too. The same income is on
>   its card and in the crew's tooltip. Allies see it while it is manned; enemies
>   see only how many, and only a building in their sight.
> - They walk there, and earn nothing on the way. A Slave sent to other work is no longer
>   wanted where it was.
> - Orders `FeraldisOp.CrewWanted` / `DroveShift`, rules in `Economy/Drove.cs`.
>
> **Levels.** The Hut, the Veilstone Mine and the four halls level 1 to 3 like the
> Hall of Masters, Labor Camp, Mine and Great Forge. The Hut houses more at each
> level; a hall's level opens its research. The Keep has no levels.
>
> **The Great Forge runs in no circle:** lives become veilstone (Soulforge),
> veilstone becomes iron (Arms Export), and there is no way back. Smelt and the
> Draught Furnaces are gone. It works in proportion to its crew; the Bellows make
> it faster and change no price.
>
> **Thralls.** Each hall trains its own: the **Thrall** (Hall of Blood), **Thrall Hurler**
> (Arrows), **Thrall Rider** (Wheels) and **Thrall Hauler** (Stones). All are weak,
> cheap, take one population, may be sacrificed, and **bleed in full whatever
> their health** (`thrallDeathBlood`): they are fuel first and soldiers second.
> The Hurler, Rider and Hauler wear the models of the old Axe Thrower, Raider and Siege Ram until
> theirs are made.
>
> **Names.** Reaver, Hailbringer, Trampler, Wallbreaker, the Crowned (the ids are
> unchanged). The Hall of Blood's second health tech is Scarred.
>
> **Research.** Each hall keeps its ladder, gated by the hall's level: weapons and
> Bloodrites for the giant and its Thrall, and one line for the Thralls. Berserk,
> Altered Self-Perception, Barbed Coils, Overcharge, Fire on the Move, Pen
> Expansion and Draught Furnaces are deleted with the units they served. **The
> Fiendstone Keep researches for every giant:** Deep Veins (a larger store), Old
> Thirst (more Glow from blood), Long Reach (drinks from further away), Slow Burn
> (more Glow by itself; needs Deep Veins), Stubborn Dead (more health to spend when
> dry; needs Old Thirst), Bonesetters (mends faster at home).
>
> **Still to come:** the art of the other halls, the economy buildings and the
> Thralls, moving great units, the sects, and an AI that can play this.

> **2026-12-20, second direction: BLOOD POOLS, RITUAL SITES, THRALL LINES AND
> RUNES (developer direction).** This block wins over the one below it where
> they disagree. Rules marked * are defaults the developer has not confirmed.
> **Built so far: the Blood Pool and Glow rules, the runes, and the Great Forge back in the build menu.** The rest is design.
>
> **Glow (built).** This replaces the Glow paragraph of the block below; the
> faction income (Hall of Masters level, Veilstone Mines, the split between
> units) is gone.
>
> - A giant **rises empty**.
> - It makes a very small amount of Glow by itself, always: `glowRegen` on its
>   ritual (`Ritual/Rituals.asset`), plus what full Blood Pools add.
> - It **soaks up the blood it stands on** whenever it has room for more Glow,
>   and the blood leaves the ground.
> - Glow pays for its attacks (a drain while it fights*) and its abilities.
> - **Fighting with no Glow is paid in health**, up to `burnHealthCap` in all*;
>   that health comes back only at its own site, out of a fight. Health is
>   spent on fighting only, never to refill Glow. The per-unit switch stays.
> - With no Glow and that health spent, it stiffens (slow and weak) until it
>   has drunk enough to wake*.
>
> **Fiendstone Keep.** It researches the upgrades that benefit **every** giant
> (techs with `researchAt` the Keep). Not built. Proposed first set*: more Glow
> made, a larger Glow store, more Glow from blood, a wider reach for soaking
> blood, a higher health cap for fighting dry, faster mending at the site.
> Open: whether the Keep still draws a giant of its own.
>
> **Blood Pool (built).** A pool's store is counted in sacrificed lives and
> holds `poolCapacity` of them (`Ritual/Rituals.asset`). A Slave or Thrall
> thrown in is one life; blood spilled around the pool still runs in as
> fractions of a life (`poolLivesPerBlood`)*. **A giant costs resources (its
> unit SO's price) and blood (`slaves` on its ritual).** The resources are paid
> when the ritual is begun; the blood is taken in whole lives out of the
> faction's pools, at once if they hold enough and otherwise as they fill*.
> A pool therefore holds several giants' worth. Slaves and Thralls may still
> be sent to the site itself and count as blood*. The site's button shows the
> blood cost and what the pools hold. **While a pool is full it adds
> `poolFullGlow` Glow a second to every great unit of its faction**, each full
> pool adding its own*. A pool no longer refuels the units standing beside it*.
>
> **Ritual sites.** One site, one kind of giant, as below; but a site is now a
> whole production building for its arm, as an Alanthor trainer is:
>
> - it draws its giant for a number of sacrifices (`slaves` on the ritual);
> - it trains **the Thrall of its arm**;
> - it researches an **upgrade ladder for both**, passive skills included
>   (techs with `researchAt` the site).
>
> | Site | Giant (name*) | Its Thrall (name*) |
> |---|---|---|
> | Hall of Blood | Undead Berserker: **Reaver** | **Thrall** (spear; exists) |
> | Hall of Arrows | Arrow Engine: **Hailbringer** | **Thrall Hurler** (thrown axes) |
> | Hall of Wheels | Mechanical Chariot: **Trampler** | **Thrall Rider** |
> | Hall of Stones | Siege Engine: **Wallbreaker** | **Thrall Hauler** (a light ram)* |
> | Fiendstone Keep | Special Giant: **the Crowned** | none* |
>
> Open: whether the three-rank **paths** stay beside the ladder or the ladder
> replaces them (until decided they stand); whether a site's ladder is gated by
> site levels.
>
> **Runes (built 2026-12-20).** Every giant has three rune slots: **Utility**,
> **Attack** and **Wildcard**, six runes to choose from for each; a rune goes
> only in the slot of its own kind*. Every rune works through a clock: a
> duration, a delay, a cooldown, a ramp, or time itself.
>
> - **The Great Forge is back** in the Feraldis build menu, with its bays as
>   they were. Runes can be bought only while the faction owns a finished Great
>   Forge; the unit may be anywhere*.
> - A rune is **bought for one unit** (iron and veilstone, `fitIron` /
>   `fitVeilstone` on the rune's entry in `BoundBindings.asset`) and fitted at
>   once; there is no research*. Buying another rune for a full slot loses the
>   old one, with no refund*.
> - Runes are the unit's own: they are **lost when it falls***, unless it wore
>   the Second Life.
> - **Where**: with a giant selected, the dock's left tray is its runes: the
>   three slots in the first row. A click on a slot opens its six runes with their
>   prices; a click on one buys and fits it. A fitted rune that is an ability gets a
>   cast button under its slot, showing the seconds it runs or recharges. With
>   several giants selected a purchase or a cast goes to each of them.
> - **A giant casts by itself** (2026-12-28, [decision 146](Unification_Decisions_2026-10-03.md)):
>   in a fight it uses each ability it wears, from its path or a rune, when it is of
>   use. Borrowed Hour when its Glow runs low, Stillness when it is badly hurt,
>   Returning Hour while it is still hale, a blast, a push or a hold when enough
>   enemies stand in the circle, a burst when it has something to strike. It keeps
>   some Glow in hand. The buttons still cast at once. For the AI's giants too.
>   Code and numbers: `Civs/Feraldis/Ritual/GreatUnitAutoCast/`.
> - Buying and casting are lockstep orders (`FeraldisOp.RuneFit` / `RuneCast`);
>   rules in `Civs/Feraldis/Ritual/GreatRunes.cs`, clocks in `RuneState`.
>
> | Slot | Rune | Rule |
> |---|---|---|
> | Utility | First Breath | the opening seconds of every fight drain no Glow |
> | | Thirst | for a few seconds after what it was fighting dies, it draws more Glow from blood |
> | | the Deep Well | holds more Glow; refills faster the longer it has rested |
> | | the Short Road | after some seconds out of a fight it moves fast, until it fights again |
> | | Stillness | cast: stands almost still for a few seconds, gains armour and mends |
> | | the Returning Hour | cast: after a delay it is back where it stood, with at least the health it had |
> | Attack | Fury | cast: a few seconds of speed and damage |
> | | Mounting Wrath | damage climbs each second of fighting, to a cap; peace resets it |
> | | the Wail | cast: a blast round it that echoes once more a moment later |
> | | Echoes | every blow lands a second time, weaker, after a delay |
> | | Lingering Wounds | its wounds bleed for a long time (blocking healing meanwhile is not built) |
> | | the Stopped Heart | on a fixed beat its next blow holds the target still for a moment |
> | Wildcard | Rebuke | cast: throws enemies clear, then turns shots back for a few seconds |
> | | Unbinding | when it falls it bursts and leaves a pool of blood (no fuse yet) |
> | | the Stolen Hour | cast: every enemy in the circle is held in place for a short time |
> | | the Borrowed Hour | cast: full Glow now, none at all coming in for a while afterwards |
> | | the Second Life | when it falls its building draws it again after a wait, free, with its runes; the rune then rests a long time (kept on the building) |
> | | Ages | grows stronger for every minute it has stayed alive, to a cap; death resets it |
>
> Every number (prices, seconds, shares, caps) is on the rune's entry in
> `BoundBindings.asset`. Items marked * are defaults awaiting confirmation.

> **2026-12-20: GREAT UNITS AND RITUAL BUILDINGS (developer direction).** This
> block wins over everything below it that disagrees; the rest of the document
> is history for the buildings and units named here as retired. Numbers:
> `Ritual/Rituals.asset`, `Bound/BoundBindings.asset` (the `<Path>_1..3`
> entries), `Economy/FeraldisEconomy.asset` and the unit SOs. Rules marked *
> are defaults the developer has not confirmed.
>
> **Population.** Feraldis never reach the full cap: they stop at 100, which
> holds Slaves and **Thralls** (cheap infantry, `Feraldis_Spearman`). Huts never
> level. A finished Hut houses 5 and produces one free Slave a minute while
> there is room. Slaves cost population; their separate cap is gone.
>
> **Buildings.** Age 0 as every culture. The landmark is the Fiendstone Keep.
> The capital becomes the **Hall of Masters** (the only building that levels,
> with the Labor Camp and the Mine). Temple exactly as Alanthor's: no Blood
> Altar, no sacrifice there (kills and field sacrifices still pay religion
> points). Then the four ritual buildings, the **Mine** and **Labor Camp**, the
> **Blood Pool** and the **Veilstone Mine**. Retired: War Totem (the Great Forge returned the same day, see Runes above),
> Hunting Lodge, Logging Station, Foundry, every older Feraldis soldier and
> engine except the Thrall, the Overseer and Harkon Fiend.
>
> **Ritual buildings.** One building, one great unit. The kind of building is
> the kind of unit, its path add-ons are the unit's loadout, and any number may
> be built:
>
> | Building | Draws | Paths |
> |---|---|---|
> | Hall of Blood (the Barracks; also trains Thralls*) | Undead Berserker | Butcher (damage), Bulwark (tank) |
> | Hall of Arrows | Arrow Engine: ten targets a volley | Rain (rate of fire), Barbs (bleed), Pitch (fire) |
> | Hall of Wheels | Mechanical Chariot: tramples | War Banner (buff), Dread (debuff), Juggernaut (heavy cavalry) |
> | Hall of Stones | Siege Engine: enormous hits, very slow | Breaker (walls), Harvester (armies) |
> | Fiendstone Keep* | Special Giant | the Rune of Rebuke, or one path the player owns on any ritual building |
>
> - **Drawing** costs resources and a drove of Slaves. Idle Slaves walk in by
>   themselves* and die there, leaving blood; then the ritual runs its time.
>   Calling it off returns the resources, never the Slaves.
> - **Paths.** A building takes one path, three ranks. To change it, demolish the
>   building and raise another. The unit puts a new rank on only at its own
>   building and out of a fight. The Keep's choice is fixed while a giant stands.
>   The Hall of Blood shows its path on its ridge from the first rank on: two
>   crossed axes for the Butcher, a tower shield for the Bulwark (2026-12-26).
> - **The bond.** Destroying the building kills its unit.
> - **Revival.** If only the unit dies, its building takes sacrifices to bring it
>   back: lives alone (`reviveShare` of the number that drew it*), no resources,
>   then the ritual's time. It returns with everything built onto the building.
>   Slaves and Thralls sent there count at once; the Revive button also calls the
>   idle Slaves. Lives already given are kept if the calling is stopped.
> - **Who is sacrificed.** Slaves and Thralls, one life each, for a drawing, a
>   revival or the Blood Pool. Slaves walk in by themselves; Thralls only when
>   ordered, and never out of a selection that holds other soldiers.
> - Great units cost no population* but count on the territory meter*.
> - The unit's ordinary wounds and burned health mend at its own building*.
>
> **Glow** works as in [Feraldis_The_Bound.md](Feraldis_The_Bound.md): refill
> always, drain only while fighting, blood when empty, then up to half its own
> health, then slow and weak. The refill is **one income per faction split among
> its great units*** (`sharedGlowIncome` turns that off), raised by the Hall of
> Masters' level and by each finished Veilstone Mine up to a cap. Burning health
> starts on, with a switch per unit.
>
> **Crews.** Mines and Labor Camps earn nothing without Slaves. Each Slave at
> work has a chance every minute of dying, which leaves blood. Idle Slaves
> replace the dead up to the number the player put there*.
>
> **Build menu.** After the age-up it lists the Hut, Labor Camp, Mine and
> Veilstone Mine, the four ritual buildings, the Palisade and Lookout, and the
> Blood Pool. The Labor Camp and Mine can still be built from the button over
> their node. The Temple and sect buildings are in the religion panel.
>
> **Blood Pool.** Up to three*. Drinks the blood spilled around it into a store
> and refuels great units beside it; Slaves thrown in fill it too.
>
> **Veilstone Mine (after age-up).** Stands beside cursed veilstone (a cursed
> outcrop, or any outcrop on cursed ground), one for each outcrop, on owned,
> free or curse-held ground but never a rival's*. The curse refills a cursed
> outcrop, so it does not run out; once the outcrop is clean it does. It takes a
> crew like the other mines, does not suffer cursed-ground decay and does not lock its
> territory*. On a map with no cursed veilstone any outcrop will do*.
> **The curse never attacks Slaves or Veilstone Mines*** (`curseSparesSlaves`): it
> comes for soldiers, great units and every other building. Cursed ground does not
> hurt them either. Rival players can
> still raid them.
>
> **AI.** Until it can play these rules the AI does not pick Feraldis unless the
> lobby forces it (`aiPicksFeraldis`).

> **2026-11-09 ([decision 42](Unification_Decisions_2026-10-03.md)):** veilsteel no longer exists. Every veilsteel price is veilstone (2 per veilsteel); the Great Forge's Veilsteel bay turns iron into veilstone; the curse-node bounty pays veilstone only; the tech names read "Shard …" (ids unchanged). Ground no longer decays when its soldiers leave — see Territory_Claims.md § 2.2.

> **2026-11-07:** heroes changed. [Heroes.md](Heroes.md) is canon for hero stats, levels, auto-cast (no manual hero abilities below level 10; reach = the hero's line of sight), level-10 abilities, revival at the same level, and who carries the Shardroot. Text here that disagrees is out of date.

> **Industrial dark-magic Vikings who mean to rid the world of the curse.**
> Feraldis live on the border, between the curse and the sea. They do not
> fear it and they do not worship it: they burn it out, mine what it leaves,
> and forge it into weapons. Their economy is bodies and furnaces, their army
> is fast and lethal up close, their siege is the best in the game — and a
> Feraldis player who stops fighting starves.
>
> **Doc version: 2026-10-12 — full redesign (developer direction, decided in
> chat 2026-10-12).** Supersedes every earlier version of this document: the
> Raider Camp, the Plunderer, the House raider waves, "every warrior
> plunders", the Raiding Surveys, the old influence model (War Totems as the
> influence engine, marching influence, influence that never decays), the
> workerless Feraldis Mine and the Corruptor are **retired**. The 2026-08-05
> blood rules (frenzy on blood, bleeding is blood, fire eats blood) STAND.
> The previous text is in git history (`git show v0.0.41:docs/Design/Age_1_Feraldis.md`).
>
> **Amended 2026-10-13 (developer direction):** religion points come from
> **drawing blood** — every enemy kill and every sacrifice, Altar or not
> (§5, Religion.md §7); the cultured Barracks is the **Longhouse** (§7.2);
> the palisade becomes the Feraldis **Wooden Wall** at age-up (§7.7); and a
> slave can build no other culture's building (§3.1).
>
> **Data lives on the SOs** ([Unification decisions](Unification_Decisions_2026-10-03.md)):
> this doc keeps rules and reasons. Every cost, HP, damage, range, time,
> share and multiplier is on the Feraldis SOs under
> `Assets/GameData/TechTree/Civs/Feraldis/` or on the named config asset;
> on a conflict the SO wins. Values the developer set in conversation are
> recorded here only as the seed each config field was authored with.
>
> **See also:** [Age_1_Alanthor.md](Age_1_Alanthor.md) (the balance yardstick),
> [Veilstone_Economy.md](Veilstone_Economy.md) §3.2 and §5,
> [Religion.md](Religion.md) §7, [Territory_Claims.md](Territory_Claims.md)
> §5, [Combat_Pacing.md](Combat_Pacing.md), [Teams.md](Teams.md) §2,
> [Heroes.md](Heroes.md) §6.

---

## 1. Identity

| Aspect | Feraldis |
|---|---|
| Relationship to the curse | **Wants it gone.** Kills of curse units and razed curse nodes pay them in veilstone (§3.6); their hero razes curse nodes outright (§8) |
| Look | Industrial dark-magic Vikings: timber halls and longhouses, iron furnaces and smokestacks, rune-lit machinery that runs on blood and veilstone |
| Economy signature | **Slaves** staff the extractors (§3.1); one **Great Forge** turns veilstone and iron into veilsteel (§4); late-game supplies come **only from raiding** (§3.5) |
| Combat signature | **Fast, deadly in close quarters**, short ranges, light armour; **frenzy on blood** (§6.1); the **best siege in the game** (§7.5) |
| Religion signature | **Drawing blood** — kills and sacrifices pay religion points, more at the Blood Altar (§5) |
| Population | army population is the game cap from age-up (unchanged); **slaves are capped separately** by the Slave Pens (§3.2) |

**Design yardstick — Alanthor.** Alanthor's economy is buildings that keep
paying (Vault, extractor levels, the Farm and the Market; nodes never run out
since [decision 55](Unification_Decisions_2026-10-03.md), and the Trading Outpost chain is retired); it wins by outlasting. Feraldis peaks earlier, carries its value in
bodies that can be killed and in one Forge that can be razed, and keeps
pace after minute 30 **only while it raids**. At equal investment the Great
Forge loop is tuned to match the Outpost loop's net; Feraldis reaches its
ceiling sooner and loses more when the Forge falls.

---

## 2. Age-up

At age-up into Feraldis (by building the **Fiendstone Keep**, the Feraldis
landmark — [Age_0.md](Age_0.md)):

| Age 0 entity | Becomes | Notes |
|---|---|---|
| Shelter (`Fortress`) | **Fortress** | the capital, L1 free, L2–L3 bought, like every culture's ([Age_1_Alanthor.md § Fortress](Age_1_Alanthor.md)); Feraldis level SOs `Civs/Feraldis/Buildings/Fortress/Fortress_Lvl1..3` |
| Worker | **Slave** | every standing Worker is converted in place (same entity, HP fraction kept); Workers can no longer be trained — the Fortress trains Slaves |
| Barracks | **Longhouse** | cultured rename (same entity) — was "War Hall" until 2026-10-13 (§7.2) |
| Hut | **Slave Pens** | cultured rename; houses slaves, not soldiers (§3.2) |
| Gatherer's Hut | **Work Camp** | cultured rename; an ordinary supply extractor staffed by slaves (§3.1). **No Raider Camp, no Plunderers** |
| Mine / Veilstone Mine | Mine / Veilstone Mine | staffed by slaves (§3.1) |
| Temple of Ridan | **Blood Altar** | cultured rename; chapels, sects and the Litharch unchanged; adds sacrifice (§5) |
| Palisade | **Wooden Wall** | raised automatically to its one cultured level — sturdier, no further levels; tower and gate fittings (§7.7) |

**Nothing spawns at age-up.** The House raider waves are retired.

---

## 3. The economy

### 3.1 Slaves staff the extractors

**Nobody gathers** stays true ([Regions.md](Regions.md) §4): there is no
carrying and no drop-off. A slave is ordered onto a Work Camp, Mine or
Veilstone Mine and **works inside it** (since 2026-12-28; until then it stood at
the node, visible and killable), and the building credits the bank directly through the territory
tick exactly as today.

- Each extractor has a **crew** of a few slots (`crewSlots` on the building SO).
- **An unstaffed extractor pays a reduced share** of its slot income; each
  slave adds to it, and a **full crew out-earns** an Alanthor Guild / Mine
  of the same level — the premium for slaves that cost supplies, walk there
  and die. The curve is `crewIncomeAtZero` / `crewIncomeAtFull`
  (`FeraldisEconomy.asset`).
- **Feraldis mine veilstone fast** ([Veilstone_Economy.md §3.2](Veilstone_Economy.md)).
  The outcrop no longer drains or runs out ([decision 55](Unification_Decisions_2026-10-03.md)); a crew still raises
  what the Mine pays.
- Slaves still **build and repair**, exactly as Workers did — **only the
  Age 0 buildings and the Feraldis ones** (2026-10-13). No Alanthor or Runai
  building (Archery Range, Royal Stable, Siege Yard, stone
  wall, …) is offered to a slave or accepted from any order; the one rule is
  `CultureGate.CanFactionBuild`, read by the build palette and enforced by
  `CommandRouter` for the AI and every lockstep order. The reverse holds for
  Alanthor and Runai.
- Killing a staffing slave is how an enemy raids a Feraldis economy; a slave
  on a node is a target, the building is not the only one.

### 3.2 Slave Pens

The cultured Hut. Army population is already the game cap for Feraldis, so
the Pens do not house soldiers: they set the **slave cap** — the most slaves
a faction may own is the sum of its Pens' capacities (by level, on the level
SOs) plus the Fortress's own. Training a slave past the cap is refused like
any population block. Slaves count against the slave cap, **not** the army
population.

### 3.3 The Overseer

A unique unit (one per faction) trained at the Fortress from **L2** — the
counterpart of Alanthor's Ledger. Slaves near the Overseer work faster (crew
output and Forge stoking, §4). Radius and bonus on its SO.

### 3.4 The raze bounty

**Destroying an enemy building pays the destroyer a quarter of what it cost**
— its build price **plus every level its owner bought** — in the same
resource mix (`razeBountyShare`, seeded at 25 %). Wall pieces count.
Planned buildings (no ground broken) and cancelled sites pay nothing; a
building its owner demolished pays nothing. It is never profitable on its
own (the owner lost all of it), but it swings fights and means siege is
never dead money.

### 3.5 Raiding is the late-game supply

After the opening (nodes never run out since [decision 55](Unification_Decisions_2026-10-03.md); this used to read
"after the nodes run dry"), **Feraldis late-game supplies come only from raiding**
— Feraldis claims pay no supplies. A Feraldis player who avoids
fights is meant to lose. The sources:

| Source | Rule |
|---|---|
| **Raze bounty** | §3.4 — buildings are priced mostly in supplies |
| **Pillage** | killing an enemy unit pays a share of its whole cost, **as supplies** (`pillageShare`) — Alanthor soldiers cost iron and veilstone, so a share of the supply cost alone would pay nothing; slaves and workers count |
| **Siphon** | a Feraldis unit attacking an enemy **extractor or Fortress** drains supplies from that faction's bank to its own (`siphonPerSecond`, never below zero) |
| **The curse** | pays **no supplies** (§3.6) — otherwise farming the curse would be a way to avoid other players |

To make it bite, **Feraldis territory claims pay no supplies** — only their
iron and veilstone ([Veilstone_Economy.md §5](Veilstone_Economy.md)). The
Fortress keeps its own supply income as the floor that stops a beaten
Feraldis being soft-locked; it is enough to keep a few slaves alive, never an
army.

**Recovering from a collapse: Melt Down** (§4.3). A beaten Feraldis melts
soldiers at the Forge to rebuild, at the price of its next attack.

### 3.6 The curse pays veilstone

From age-up a Feraldis faction is paid by the curse in veilstone **as well
as** religion points (2026-10-13 — until then veilstone replaced the points,
which soft-locked a Feraldis player with no RP):

- **a curse unit killed** (last hit, as Religion.md §1) pays veilstone
  scaled by the unit (`curseKillVeilstone*`) **and** its Religion.md §1
  points (§5);
- **a curse node destroyed** pays a lump of **veilstone and veilsteel**
  (`curseNodeVeilstone`, `curseNodeVeilsteel`) — on top of the Religion
  Point every node pays its destroyer (Religion.md §2).

Before age-up the Religion.md §1 rules apply to Feraldis as to everyone.

---

## 4. The Great Forge

> Every Feraldis building level (Hall of Axes, Rig Yard, Engine Works, War
> Hall, Slave Pens, Great Forge, Fortress) is **faction-wide per building
> type**, as for every culture: one level-up raises every building of the
> type, and new ones are built at it
> ([Overview.md § Building levels](Overview.md#building-levels-faction-wide)).

`Feraldis_GreatForge` — **one per faction**, levels L1–L3. The industrial
heart of the culture and the building an enemy most wants to raze.

### 4.1 Bays

The Forge holds up to **four bays**, each bought separately at a rising
price (the per-bay ramp — `bayCostRamp`). Each bay runs **one recipe** at a time, has its own level
(L1–L3, rate multiplier on the level SO) and can be set to **Hold**:

| Recipe | In | Out | Alanthor counterpart |
|---|---|---|---|
| **Soulforge** | slaves fed into the furnace | veilstone | Buy Veilstone |
| **Veilsteel** | veilstone + iron | veilsteel | Forge Veilsteel |
| **Arms Export** | veilsteel | **iron only** | Sell Veilsteel |

- The three make a **closed loop that runs forever**: supplies buy slaves,
  slaves become veilstone, veilstone and iron become veilsteel, veilsteel
  exports for iron. Supplies are the throttle — no raiding, no slaves, no
  loop (§3.5).
- **Soulforge consumes slaves**: a bay on Soulforge takes the slaves ordered
  into the Forge one at a time. The line of slaves walking to the Forge is
  the loop's weak point.
- **Slaves crewing a bay speed it** (the same crew rule as §3.1).
- **The Forge is the only Feraldis source of veilsteel** besides curse nodes
  (§3.6). There is no veilsteel mining and no Feraldis Outpost.
- Curse veilstone (§3.6) feeds the Veilsteel bay directly.

### 4.2 Forge research

| Tech | Gate | Effect |
|---|---|---|
| **Bellows I / II / III** | — / L2 / L3 | every bay's inputs cost progressively less (the Trade Agreements counterpart) |
| **Draught Furnaces** | after Bellows I | every bay runs faster (the Swift Caravans counterpart) |
| **War Smithing I / II** | L2 / L3 | unlock the veilstone and veilsteel **weapon tiers** at every Feraldis trainer — the Forge level, not the trainer's, gates the top tiers |

### 4.3 Melt Down

A soldier ordered into the Forge is melted for a **share of its training
cost** (`meltRefundShare`), paid back in the resources it was bought with.

- **The refund scales with current HP** — a wounded soldier is worth less,
  so a beaten army cannot be cashed in at full value to deny the enemy its
  pillage.
- It is **always less than the soldier cost** and **below the pillage an
  enemy earns** for the same unit (`meltRefundShare < pillageShare` in
  effect), so melting a doomed army is never better than fighting with it.
- **Heroes cannot be melted.** Slaves are not melted — they go to the
  Soulforge.
- The soldier must **walk to the Forge**.

---

## 5. Religion — drawing blood (2026-10-13)

The Temple of Ridan becomes the **Blood Altar** at age-up (same entity,
same six chapel faces; sects, chapels and the Litharch are unchanged —
sects are the same for everyone). [Religion.md](Religion.md) §7 is the
religion-points rule for Feraldis: **drawing blood pays points**, with or
without an Altar, all of it through the **same escalating ladder** as curse
kills (Religion.md §1), so mass killing and mass sacrifice both run out of
value quickly.

- **Kills.** Every enemy unit a Feraldis faction kills (last hit, any
  hostile unit — the curse's included) pays points scaled by its cost
  (`killPtsPerCost`, floor `killPtsMin`). A curse kill pays its Religion.md
  §1 points **and** its veilstone (§3.6). Allies and teammates pay nothing
  (`Alliances.AreHostile`).
- **Sacrifice at the Altar.** A unit ordered into the Altar is killed there
  and pays points scaled by what it cost (`sacrificePtsPerCost`; veterans and
  expensive units pay more, slaves a little), **times
  `altarSacrificeMultiplier`**. Heroes cannot be sacrificed.
- **Field sacrifice.** A slave can be sacrificed **anywhere** (an ability on
  the slave). It dies, leaves a blood pool — frenzy ground and a totem
  site — and pays the same points an Altar sacrifice of it would before the
  multiplier; within `altarSacrificeRadius` of one of the faction's finished
  Altars it counts as made at the Altar and is multiplied too. It needs no
  Altar: a Feraldis faction that ages up with no RP and no Altar bleeds its
  way to the Altar's `templeRp`.
- **The Altar stands on a permanent blood pool** — the ground under it is
  saturated and never fades; a home totem can be planted beside it.
- The Temple's slow point trickle and the Tithe stand.
- Every religion point a Feraldis faction earns counts down the Shardroot
  counter like anyone's.
- The AI field-sacrifices a spare slave (at its usual rate limit) when it has
  no finished Altar, and uses the Altar when it has one.

The five values (`killPtsPerCost`, `killPtsMin`, `sacrificePtsPerCost`,
`altarSacrificeMultiplier`, `altarSacrificeRadius`) are on
`FeraldisEconomy.asset`.

---

## 6. Blood

### 6.1 The standing rules (2026-08-05, unchanged)

1. Blood is real ground state (`BloodMap`). A unit's death leaves some; the
   curse's units and machines tagged `BloodlessTag` (the Ledger, 2026-12-24)
   leave none.
2. **Frenzy on blood**: every Feraldis unit standing on blood fights harder
   and faster (values on the Frenzy config).
3. Bleeding drips blood — every bleed paints the ground its own army
   frenzies on.
4. Fire eats blood — Feraldis fire ignites a pool, consuming it to burn
   everything standing in it.

**Only the Berserker fights better at low HP** (§7.2). There is no
army-wide low-HP rule.

### 6.2 Totems

`Feraldis_WarTotem` — placed **only on blood**, and **may be placed on blood
in a territory no other faction owns** (the one Feraldis exception to the
build gate, [Territory_Claims.md §5](Territory_Claims.md)) — so a Suicidal's
pool or a War Chariot's trail opens new ground. A finished totem **holds**
its territory like any building.

A totem **drinks** the blood in its radius into two counters:

- **Lifetime blood** — everything it has ever drunk. It never goes down, and
  it is what **evolves** the totem to its next tier.
- **Stored blood** — what it holds now. It is **spent on rites**.

Spending never slows evolution.

| Tier | Name | Passive aura (radius) | Rites (timed, cost stored blood) |
|---|---|---|---|
| I | **Blood Pylon** | frenzy lingers longer after a unit leaves blood | **Bloodlust** (attack speed) · **Hunger** (lifesteal) |
| II | **Gore Engine** | — the tier-I aura, stronger | tier-I rites stronger · **Red Mist** (units in radius cannot drop below 1 HP for a few seconds) |
| III | **Skull Furnace** | kills in radius heal the killer | **Blood Moon** (the whole radius counts as blood for a while) |

A totem whose pool runs dry and whose store is empty collapses after a
grace period (the 2026-08-07 rule stands — it stops totem spam). Lifetime
thresholds, rite costs, durations and strengths are on `FeraldisTotem.asset`.

---

## 7. The army

**Doctrine.** Fast, lightly armoured, lethal up close. Most Feraldis infantry
is **Light**, so Alanthor's anti-Heavy Sentinel is wasted on it while
Alanthor's Archers (bonus vs Infantry) still punish it in the open; Feraldis'
answer to range is speed. Every melee unit has a way to stick to its target
(slow, pull, bleed). Siege beats Alanthor's siege on damage and mobility;
Alanthor's siege and wall emplacements outrange it, so Feraldis must rush
the wall line through the fire.

**Every combat unit carries a class tag and a weight tag** ([Combat_Pacing.md](Combat_Pacing.md)).

### 7.1 The Fortress

| Unit | Gate | Tags | Role |
|---|---|---|---|
| **Slave** (`Feraldis_Slave`) | — | Worker, Light | builds, repairs, staffs, feeds the Forge, field sacrifice |
| Scout | — | Light | as everyone |
| **Overseer** (`Feraldis_Overseer`) | L2 | Light | §3.3 — one per faction |
| **Harkon Fiend** (`Feraldis_HarkonFiend`) | L3 | Infantry, Heavy | the hero, §8 |

### 7.2 Longhouse — cultured Barracks

| Unit | Gate | Tags | Bonus vs | Role |
|---|---|---|---|---|
| **Spearman** (`Feraldis_Spearman`) | L1 | Infantry, **Light** | Cavalry | cheap, fast; the anti-cavalry leg |
| **Bloodletter** | L2 | Infantry, Light | — | fast whirling area attack that bleeds everything it hits |
| **Suicidal** | L2 | Infantry, Heavy | — | soaks arrows, explodes into a large blood pool (not siege damage) |
| **Berserker** | L3 | Infantry, Heavy | Heavy | trained here again (no longer conversion-only); the elite melee |

**The Barracks IS the Longhouse (2026-10-13).** The Age 0 Barracks is
renamed the **Longhouse** at a Feraldis age-up — the SAME entity, its roster
the Barracks def's `trains[]` (culture-gated by id prefix) and its research
the techs whose `researchAt` is the Barracks (filed under
`Civs/Feraldis/Buildings/WarHall/Research/`). Its level names are on the
level SOs `Civs/Feraldis/Buildings/WarHall/WarHall_Lvl1..3` (the folder keeps
its old name for now; the art pipeline addresses it by path). The separately
placeable `Feraldis_Longhouse` building is **retired** — off the build palette
and refused by `CommandRouter` — so there are never two Longhouses with one
role.

**The Berserker's two researches** (Longhouse), both required before they work:

| Tech | Gate | Effect |
|---|---|---|
| **Berserk** | L1 | at **a quarter HP** the Berserker goes berserk: much more attack and some more speed (seeded +50 % / +20 %) |
| **Altered Self-Perception** | L3, after Berserk | at **1 HP** the Berserker becomes **invulnerable for a short time** (seeded 10 s), then **dies unless healed** above the threshold by then |

They replace the Death Frenzy. Healing in that window comes from Feraldis'
own sources (totem Hunger, Skull Furnace, the hero) — the Altar's heal penalty
still stands.

### 7.3 Hall of Axes — the ranged building (Age 1, `Feraldis_HallOfAxes`)

| Unit | Gate | Tags | Bonus vs | Role |
|---|---|---|---|---|
| **Archer** (`Feraldis_Archer`) | L1 | Ranged, Light | Infantry | **more range and less damage than Alanthor's Archer** — the one patient unit; covers the approach |
| **Axe Thrower** (`Feraldis_Hunter`) | L2 | Ranged, Light | — | point-blank damage plus bleed |
| **Firethrower** | L3 | Ranged, Light | — | ignites blood (§6.1) |

### 7.4 Rig Yard — the cavalry building (`Feraldis_Pasture`, displayed "Rig Yard")

| Unit | Gate | Tags | Bonus vs | Role |
|---|---|---|---|---|
| **Raider** (`Feraldis_Raider`) | L1 | Cavalry, Light | Ranged | fast harasser that leaves buildings burning — the raze-bounty and siphon tool |
| **War Chariot** | L2 | Cavalry, Heavy | Ranged | leaves a blood trail; **bladed wheels damage infantry it drives through**; Feraldis' heavy cavalry a level before Alanthor's Cataphract |

### 7.5 Engine Works — siege (`Feraldis_SiegeYard`, displayed "Engine Works")

Only siege damages walls ([Combat_Pacing.md § The Wall Rule](Combat_Pacing.md));
Feraldis has four engines for it.

| Engine | Gate | Bonus vs | Rule |
|---|---|---|---|
| **Ram Rig** (`Feraldis_RamRig`) | L1 | Building | a moderately fast, **fragile explosive on wheels**. It drives to its ordered structure and **explodes on contact with that structure, or wherever it dies**. The explosion is siege damage and **hits everything** in its radius — enemies, allies and its own escort. Units cannot set it off by touching it, only by killing it |
| **Harpoon Rig** (`Feraldis_HarpoonRig`) | L2 | — | fires a harpoon at a **unit** and leaves a **barbed-wire line from the rig to the target** for a short time (seeded 3 s). Anything crossing it — **friend or foe** — takes damage and heavy bleed (which paints blood). Fire it across the enemy's escape path, not between the armies |
| **Corpse Engine** (`Feraldis_CorpseEngine`) | L2 | Building, Infantry | lobbed splash; **every impact leaves a blood pool**, so a bombarded wall line becomes frenzy ground and totem sites |
| **War Rig** (`Feraldis_WarRig`) | L3 | Building | the flagship: a furnace-driven land-ship that **carries a squad of infantry** (unload at the breach) and a turret cannon that **fires on the move**. Shorter range than a Trebuchet, more damage. Costs veilsteel |

The Ram Rig's and the Harpoon Rig's damage is the deliberate exception to
"allies cannot damage each other" ([Teams.md](Teams.md) §2).

### 7.6 Research

Every Feraldis tech is **faction-wide** (decision 31). Each trainer carries
the four-tier weapon ladder of its class (the top two tiers gated by War
Smithing, §4.2), the veterancy ladder, and a **Blood ladder in place of
Alanthor's armour ladder** (Frenzy stronger and longer-lasting per tier) —
siege keeps an armour ladder, because it has to survive the rush.

| Building | Specials (gate) |
|---|---|
| **Longhouse** | Conscription (—) · **Warpath Sprint** (L1: out-of-combat speed burst) · **Hamstring** (L2: melee hits slow the target) · **No Retreat** (L3: frenzied units cannot be slowed or stunned) · Berserk / Altered Self-Perception (§7.2) |
| **Hall of Axes** | Choreographed Volleys (—) · **Barbed Heads** (L1: longer bleed) · **Quick Hands** (L2: faster throwing) · **Pitch Pots** (L3: fire burns longer and spreads to adjacent blood) |
| **Rig Yard** | **Spiked Wheels** (L1: stronger wheel damage) · **Blood-Burners** (L2: active speed burst during which the riders **can** attack) · **Ride-By** (L3: Raiders attack without stopping) |
| **Engine Works** | **Fire on the Move** (L1: Corpse Engine and Harpoon Rig) · **Barbed Coils** (L2: the Harpoon Rig's wire lasts longer) · **Blood Boilers** (L2: every engine moves faster on blood) · **Overcharge** (L3: War Rig cannon active — a damage burst that costs the rig HP) |
| **Fortress** | **Iron / Veilstone / Veilsteel Chains** (slave work speed — the Feraldis tool ladder) · **Pen Expansion** (L2: more slaves allowed) · **Bloodsight** (—: Scouts see bleeding enemies through fog) |
| **Great Forge** | §4.2 |

### 7.7 Walls — the Wooden Wall (2026-10-13)

Feraldis never leave timber ([Age_0.md § Palisade](Age_0.md)), and they do
not climb a wall ladder either:

- **At age-up every Feraldis palisade is raised automatically** to the
  **Wooden Wall**, the palisade's one Feraldis level — sturdier than the
  Age 0 fence. No research, no upgrade button, no cost; palisade raised
  later stands at it from the start. Name and HP multiplier are on
  `Civs/Feraldis/Buildings/Palisade/Palisade_Lvl1.asset`.
- **There are no further levels and no upgrades** — no Battlements, no
  Shielded Ramparts (those are the Alanthor stone wall's).
- **Fittings: the wall tower and the gate only.** The Wooden Wall is the one
  palisade that carries a tower; it never mounts a Ballista or a Trebuchet.
  It can still be branched (Convert to Hub), which is drawing, not a fitting.
- **Feraldis cannot build the Alanthor stone wall** (§3.1).

### 7.8 Retired

The **Corruptor** (`Feraldis_Iconoclast`) has no job since wells were
removed and is off every roster. The **Warboar Rider**, the **Plunderer**,
the **Raider Camp**, the **House raider**, the **Fiend Foundry**, the
**Veilsteel Forge** spec and the **Totem Tower** are retired (ids may stay in
code until cleaned up; nothing routes to them). The stand-alone
**`Feraldis_Longhouse`** building is retired too (2026-10-13): the cultured
Barracks is the Longhouse (§7.2).

---

## 8. Harkon Fiend — the hero

`Feraldis_HarkonFiend`, trained at the Fortress from L3, one per faction,
levels 1–10 from kills ([Heroes.md](Heroes.md)).

| Level | Ability | Effect |
|---|---|---|
| 1 | **Warcry** | nearby allies frenzy as if standing on blood, for a few seconds |
| 3 | **Leap** | jumps into a melee and slows on landing |
| 5 | **Raze** | **instantly destroys a target building** — wall pieces and **curse nodes** included ("the tip of the spear"). Against a **capital-class** building (Fortress, Vault of Almiérra, Fiendstone Keep, Great Forge, Temple / Altar) it deals a share of its HP instead (seeded 30 %). Very long cooldown (seeded 5 min). Pays the raze bounty |
| 10 | **Blood Oath** | every Feraldis unit near him cannot die for a short window |

**Raze is the one non-siege attack that may damage a wall** — the explicit
exception to the Wall Rule ([Combat_Pacing.md](Combat_Pacing.md)). One Raze
opens one segment: Harkon opens the breach, the rigs widen it.

---

## 9. How it balances against Alanthor

| Alanthor strength | Feraldis answer | Alanthor's counter back |
|---|---|---|
| Longbow lines | speed (Sprint, Blood-Burners) + Raider / Chariot bonus vs Ranged | Crossbowmen and Spearmen against the cavalry |
| Stone walls | four fast engines, the Ram Rig, Raze | Trebuchet and wall emplacements outrange every Feraldis engine; Swordsman bonus vs Siege at the breach |
| Armour ladders | frenzy, bleed, Hamstring, the Berserker | fight off the blood; kill at range |
| Patience (Vault, surveys, Outposts) | raiding income, the Forge loop | raid the slaves, raze the Forge, refuse fights |

**Watch in playtest:** snowballing. A Feraldis that loses its late fights
cannot refill supplies; the lever is the Fortress floor and Melt Down, not
the raiding rates.

---

## 10. Open items

- Whether Alanthor's Trade Agreements III discount is intended — the Forge's
  Bellows ladder is tuned against it.
- Art: every new unit and building uses placeholder or reused visuals until
  art exists.
