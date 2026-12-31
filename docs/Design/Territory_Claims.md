# Territory Claims & the Curse

> **2026-11-11 ([decision 55](Unification_Decisions_2026-10-03.md)): income without ground.**
> The Alanthor **Farm** (Workers inside it pay supplies) and **Market** (iron and veilstone
> bought for supplies at fixed prices) let a player live with no node at all. Both obey the
> build gate of §5 (owned ground only), and a Farm never stands on a node. Rules:
> [Age_1_Alanthor.md § Farm / § Market](Age_1_Alanthor.md).

> **Doc version: 2026-09-29 — FOURTH MODEL. Canon for how ground is owned, by
> players and by the curse, and for how a match is won.** Supersedes:
>
> - [Regions.md](Regions.md) §2 (claiming by building a Hall, adjacency,
>   worker-in-territory, escalating Hall cost) and §3 (the curse's conquest
>   rule, pure nodes, anchors). Regions.md §1 (map structure, region kinds,
>   where a border is), §4 node quotas and §7 (showing territories) STAND.
> - [Curse_And_Shardroot.md](Curse_And_Shardroot.md): **wells, verbs, rites,
>   the Backlash and well-domination victory are removed.** §2.13's army
>   cadence and growth, the hostile-ground exposure model (§2.5b) and the
>   Shardroot's carry / store / detonate rules (§3.1) STAND where this file
>   does not replace them.
> - [Age_0.md](Age_0.md) Hall and Fortress sections — **the Hall is removed**;
>   the capital is the Shelter (Age 0), which becomes the Fortress at age-up;
>   the Fortress inherits the Hall's roster and research and is buildable.
>
> Everything here is **(new — not yet in code)**.

---

## 1. The model in one paragraph

> **2026-11-09 ([decision 42](Unification_Decisions_2026-10-03.md)):** an empty
> territory **no longer decays** and cut-off ground **no longer wears down** (§ 10).
> Ground changes hands by conquest only, or decays while the curse holds two or more
> of its nodes (§ 2.2). Read "decays" below in that light.

Ground belongs to whoever **stands on it**. Every territory carries one
ownership meter, 0-100. Military units fill it, an enemy standing alone drains
it, and an empty, unbuilt territory decays back to nobody. Two hostile sides
standing in the same territory play a **tug of war** — the stronger army (by
population) pushes the meter its way, at the difference in strength
(§ 2.2, 2026-10-20; it used to freeze). Buildings **hold** ground against decay;
buildings on resource nodes, and Fortresses, **lock** it so it cannot be
drained at all. The curse plays by the same meter, counting double, and it
builds its own nodes on resource nodes, which lock ground exactly as a player's
extractor does.

## 2. The meter

Each territory stores **a holder** (a faction, the curse, or nobody) and
**a value** 0-100.

| State | Condition |
|---|---|
| **Unclaimed** | value 0, or value > 0 but the holder has never reached 100 (a claim in progress) |
| **Claimed** | the holder reached 100 and the value has not since returned to 0 |
| **Cursed** | claimed, and the holder is the curse |

**Only a claimed territory is owned.** A claim in progress grants nothing:
no building, no income.

### 2.1 Who counts

A unit counts toward its faction's **claim weight** in the territory it
stands in when it is:

- a **military** unit — soldiers, cavalry, siege, sect heroes and King Lexor
  count; **Workers, Scouts and caravans do not**;
- alive, finished training, and not a temporary summon (Honour thy Pledge,
  Raise Anew and the like do not claim — same rule as Heroes.md §1.1 XP).

Its weight is its **population cost**. A faction's weight in a territory is

`weight = (Σ popCost) ^ claimExponent`

with `claimExponent` = **1.0** to start (linear in population). Set it to
0.5 for the square-root curve if deathballs claim too fast in play. The meter
parameters (`claimExponent`, `claimRate`, `decayRate`) are config values in
`Assets/GameSystems/World/Regions/TerritoryOwnership.asset`; the numbers quoted in
this section are the rule's starting values, and the asset wins.

**The curse** counts **×2** (§6.1), and only while it is standing, not
passing (§6.2). Curse units carry no population cost, so they weigh by tier:
crystalling 1, veilstinger 2, godsplinter 3 (before the ×2).

### 2.2 Rates (per second, evaluated at 1 Hz on the lockstep clock)

| Situation in the territory | Effect on the value |
|---|---|
| **Two or more mutually hostile sides** have weight > 0 | **Tug of war** (2026-10-20) — the strongest side moves the meter by `(its weight − the strongest hostile side's weight) × claimRate`, exactly as if it stood there alone with that much weight; equal weights move nothing |
| Only the **holder's** side (or nobody holding yet, and one side present) has weight — or it is the stronger in a tug of war | rises by `weight × claimRate` (claimRate = 1), capped at 100 |
| Only a **challenger's** side has weight — or it is the stronger in a tug of war | falls by `weight × claimRate`; at 0 the challenger becomes the holder and the value starts rising |
| **Nobody** has weight, and **the curse holds two or more nodes** in the territory (2026-11-09) | falls by `decayRate` (on `TerritoryClaimSystem.asset`) |
| Nobody has weight otherwise — buildings or not | **Held** — no change. Ground no longer decays when its soldiers leave (2026-11-09, decision 42): it is lost only by conquest, or to the curse as above |
| The territory is **locked** (§3) | the value is pinned at 100; challengers cannot drain it |

So an unclaimed territory takes **100 points** to claim, and taking one
somebody else has claimed takes **200** — drain, then fill. A standing claim is
worth something.

**The tug of war (2026-10-20).** Developer: "In large territories it is
impossible to conquer because there is always an enemy present. Revert to army
strength tug of war. Population is the value to compare." Until then two
hostile sides on the same ground **froze** it, so one straggler in a corner of
a large territory blocked a claim for good. Now strength is compared: each
side's weight is its population weight (§ 2.1), the strongest side pushes by
the **difference**, and a dead-even standoff holds still. One scout-sized
remnant barely slows an army; two equal armies stand and fight for it. A
**lock** (§ 3) still stops any drain, and ground with cursed cells still gains
for nobody (§ 6.9.4), whoever is stronger.

**A side is a coalition.** Allies never contest each other (Teams.md): their
population **adds up** into one side's strength, so an ally standing on the
holder's ground helps it hold, and allies attacking together push together.
Only one member gains on the meter: the holder, when the holder's side is the
stronger; otherwise the heaviest member of the stronger side that may take
the ground (§ 10). Allies never drain each other.

### 2.3 What changes at the edges

- **Reaching 100** — the territory becomes claimed by the holder. Ownership
  event: borders, minimap and ground rebuild (Regions.md §3b — event-driven,
  never per frame).
- **Falling to 0 from claimed** — the territory becomes unclaimed. **Every
  building the former owner has in it collapses**: walls, houses, towers,
  foundations, everything. A *foundation* is a building placed but not yet
  finished; it neither holds nor locks (§3) and it collapses with the rest.

## 3. Holding and locking

| Structure (finished) | Stops decay (**holds**) | Stops draining (**locks**) |
|---|---|---|
| Any building | yes | no |
| A building **on a resource node** (extractor, Gatherer's Hut on a supply node, …) | yes | **yes** |
| A **Fortress** | yes | **yes** |
| A curse node (§6) | yes (for the curse) | **yes** |
| Anything under construction | no | no |

**A territory stays locked while ANY locking structure stands.** To take locked
ground you raze every extractor and Fortress in it, then drain it. Walls and
towers slow that down; they do not stop it.

**Holding ground does not, by itself, let you see it.** Owned territory is
fogged like any other ground — you need sight sources on it. The one exception
is Antiquity's research **Cartography** (Sects.md §4, 2026-10-19): with it,
every territory you hold is **fully visible** (live sight, enemy units and all,
exactly to the territory's border and nothing beyond), for you and your
team-mates, and counts as seen for every simulation sight test (sect powers'
aim rule). Lose the territory and it falls back to explored (remembered) fog.

### 3.1 A blocked claim shows what blocks it (2026-10-25)

> **Playtest request.** In a large territory, finding the one extractor that
> locks it was a bothersome hunt — one the AI never has to make.

While a player is **conquering** a territory and the meter will not move for
it because of a structure, the structures responsible are **revealed to that
player** — visible through the fog and marked on screen — for as long as the
block lasts:

- **Locked** (this section's table): the player's coalition leads the tug of
  war (§2.2), it is the side that would drain the meter, and the holder's
  locking structures stand. Every one of the **holder's locking structures in
  that territory** (Fortress, node buildings, Sanctuaries)
  is revealed.
- **Cursed** (§6.9.4): the player's coalition leads on ground with cursed
  cells in it, so the meter cannot rise. The player sees **the cursed ground
  itself** — every cursed cell of that territory, exactly where it lies, is
  visible through the fog (and stays explored afterwards), so the player can
  see what must be cleansed — and every **living curse node in that
  territory** is revealed and marked as well. Only the cursed cells are
  shown, not the rest of the territory; anything standing on them is seen
  like anything else in sight. The shown area follows the curse as it creeps
  or recedes while the block lasts.
- "Conquering" means exactly what the meter means by it: soldiers that count
  for the claim (§2.1) standing in the territory, a coalition that leads, and
  a side allowed to take the ground (§10 — aged up, bordering its
  Fortress-connected ground). A holder filling its own claimed ground
  conquers nothing; one still filling an unclaimed claim does.
- The reveal goes to the conquering side; its **team-mates** see it through
  the shared sight ([Teams.md](Teams.md)). It ends shortly after the block
  does — the structure is razed, the soldiers leave, or the curse is gone.
- **What** is revealed is decided by the claim tick on the lockstep clock
  (TerritoryClaimSystem), from simulation state only; the fog stamp and the
  markers are presentation. Markers: `UI/World/EndgameMarkers.cs` draws a
  diamond (off screen: an edge arrow) on every revealed blocker, without the
  Field Intelligence research §7.4 needs. The cursed cells go into the fog
  grid (`FogOfWarManager.SetCurseSight`, fed by `FogOfWarSystem` from
  `TerritoryClaimSystem.CurseBlockedSides`), re-cut only when the blocked set
  or the cursed ground changes.
- Reuses the fog reveal of [Combat_Pacing.md](Combat_Pacing.md) § A shot
  gives the shooter away (`FogReveal`); how long one claim tick keeps a
  blocker revealed is `lockRevealDuration` in `FogRevealSystem.asset` (longer
  than the claim tick, so the reveal does not flicker between ticks).

## 4. The Fortress

**Every player starts with a Shelter** — the Age 0 form of the capital —
which claims and locks the home territory from tick 0 (home meter = 100, holder = that player).
Beside it stands one finished **House** (Hut, 2026-09-30) on a diagonal
just outside the capital, so the opening population cap is **the Shelter's
housing plus one House's** — both read from their SOs (`Fortress.asset` and
`Hut.asset` `populationProvided`; decision 8, 2026-10-03, is what retired the
old "13"). The opening army — 5 Spearmen, 1 Scout and 3 Workers (decision 19;
no Archers, Age 0 is the melee age) — fits under that cap with room for the
first trainings, so the first extra House is an early but not an immediate
need.

**At age-up the Shelter automatically becomes the Fortress** (2026-10-03),
for every culture: the same building renamed, internal id `Fortress`, with
levels L1-L3 (Alanthor's are `Civs/Alanthor/Buildings/Fortress/Fortress_Lvl1..3`).
Everything below that says "Fortress" applies to the Shelter too.

**The Fortress is buildable** — it is how a player secures ground that has no
resource nodes, or doubles the lock on ground that has. It is **the most
expensive thing in the game**:

| | |
|---|---|
| Cost | on the `Fortress` SO. **Rule:** it must stay the most expensive building and above the age-up landmark's price |
| Limit | **one per player, ever** (decision 69, 2026-11-17; it was one per territory) |
| Placement | only in a territory you own (the ordinary build gate, §5) |
| Hosts | trains Worker and Scout (Alanthor adds the Ledger and King Lexor), researches Stone Tools / Armed Scouts (the Runai only before the age-up; Alanthor adds the tool ladder, Mason Guild and Scouting Celestarii — all `researchAt: Fortress`), banks resources |

**There is no Hall, no King's Court and no Town Hall** (deleted 2026-10-03).
Their roster and research belong to the capital — the Shelter in Age 0, the
Fortress after — and every culture's cultured capital is the Fortress.

## 5. The build gate

**Every building may be placed only in a territory you own** (claimed, holder
is you). No exceptions: the Hall's "may be built on ground you do not hold"
rule died with the Hall, and so did adjacency, the worker-inside rule and the
escalating Hall price. Expansion is paid for in army time and in extractors,
not in a claim building.

**Walls included, every metre of them (2026-09-30).** A wall hub must stand on
ground you own, and so must the whole curtain between two hubs: a wall between
two of your hubs may not cut across a neighbour's corner. A drawn wall that
leaves your ground anywhere is refused whole, before anything is paid. Checked
where the order executes, for players and AI alike.

**The one exception: the Feraldis War Totem (2026-10-12).** A totem is placed
on blood, and it may be placed on blood in a territory **no other faction
owns** (unowned, or the Feraldis player's own) — so blood spilt beyond the
border opens new ground ([Age_1_Feraldis.md §6.2](Age_1_Feraldis.md)). Never
in a territory another faction holds.

The placement ghost and the command executor both check ownership at the tick
the order runs (the same two-place enforcement Regions.md §2 established), and
a refusal names the rule.

## 6. The curse as a claimant

> **2026-10-16 — the curse no longer OWNS territories.** It spreads CURSED
> GROUND, a field on the map (§6.9), and a territory with any cursed ground in
> it is simply **unconquerable** for players. §6.1-6.2 (curse claim weight)
> are retired; where §6.3-6.8 say the curse "holds", "claims" or "takes" a
> territory, read: the territory has a living curse node in it (§6.9.4). The
> node circle, creep, unit staining and sacrifices of §6.9 replace the
> radius bullet of §6.3.

The curse is not a player: no economy, no tech, no brain. It claims ground,
builds nodes, and fields armies — nothing else (Regions.md §3's scope rule
stands).

### 6.1 Double weight — retired 2026-10-16

~~A curse unit's claim weight is `2 × popCost`.~~ Curse units no longer add to
any territory's meter (§6.9.4).

### 6.2 Standing, not passing

A curse unit counts only when it **means to be there**: it is idle, or its
current order's destination lies inside this territory. A raid party marching
*through* a territory to reach another claims nothing on the way.
*(Players are not under this rule. If player armies passing through turn out
to flip ground too cheaply, the same rule applies to them.)*

### 6.3 Curse nodes (a.k.a. pylons)

> **2026-10-01:** veilsteel deposits are removed from the map, and what a
> veilstone outcrop under a curse node means (Cursed state, replenished
> reserve, pacified when the node dies) is canon in
> [Veilstone_Economy.md](Veilstone_Economy.md) §2.

- **Built on any resource node** — supply, iron, veilstone or veilsteel.
  The curse builds a node only in a territory it has **claimed**, by the units
  standing there; the node takes `nodeBuildSeconds` and does not lock while
  under construction.
- **Locks** the territory (§3), and **is destructible**. There are no
  indestructible pure nodes any more.
- **Fields its own garrison** — the §2.13 army: whole-spawn every
  `armySpawnSeconds`, growing ×`armyGrowth` per spawn. **Every node spawns
  (2026-10-03)**, not one per territory: a territory with four curse nodes
  fields four garrisons of `garrisonCap` each, and each garrison guards the
  node it rose from (§6.7).
- ~~**Cursed ground is a RADIUS, not a territory.**~~ **Superseded
  2026-10-16 by §6.9:** a node curses its `nodeAuraRadius` circle AT ONCE,
  and from there cursed ground creeps, is stained by curse units and spread
  by sacrifices. The hostile-ground effect (Curse_And_Shardroot.md §2.5b)
  applies on cursed ground, wherever it has reached.

### 6.4 Where the curse starts

At match start the curse raises `initialNodes` nodes (default: one per player)
on **random resource nodes**, chosen from the match seed so every lockstep
peer agrees. Two exclusions and one fairness rule:

- never in a player's **start territory**;
- **fairness**: the draw is rejected and redrawn (deterministically) until
  every player's graph distance (`RegionMap.AreAdjacent` hops) to their
  nearest curse node differs by at most one.

### 6.5 How the curse spreads

**Fill before spreading (2026-09-29).** The curse takes EVERY resource node in
ground it holds before it reaches for new ground: while a held territory has a
free node (no curse node, no building on it), the dispatch goes there instead —
a merge party from that territory, raising a curse node on it. ~~Only the
Shardroot hunt outranks this.~~ The hunt no longer competes for this slot
(2026-10-07, §6.6).

Every `expansionSeconds` the curse sends a party of `mergePartySize` from a
held territory to an adjacent one it does not hold (the §2.13 harassment
party). There the party **stands** and claims by the meter:

- **Unclaimed, or claimed but not locked** — it drains and claims, then builds
  a node on a resource node in it (if the territory has one).
- **Locked** — ~~it raids~~ **not a target (2026-10-03).** The curse only
  advances on ground it means to take, and locked ground cannot be taken, so
  a locked territory is never picked. A claim party whose target is locked
  under it while it stands there gives up and walks home to its garrison.
  There are no raids.
- **Player ground during the opening grace (2026-10-05)** — before
  `claimGraceSeconds` of match time, a territory a player holds (claimed,
  locked or not) is **not a target** either: the opening claims only
  unclaimed ground, so a player who starts beside the curse is not
  contested before the first attack wave. Each dispatch that the grace
  narrows logs `[CurseTerritory] GRACE: party held (before first wave)`.
  The Shardroot hunt (§6.6) ignores the grace, and a fill party never needs
  it (it works the curse's own ground). Default: the same second as
  `firstWaveSeconds`.

**Conquest focus (2026-10-07).** Developer directive: *"Curse should focus on
conquering and holding territories."*

- **Several claims at once.** Up to `maxConcurrentClaims` claim and fill
  parties may be out together (it used to be one: a single takeover was the
  curse's whole attention). Each expansion check still sends at most one
  more, and a territory or node a party is already on is never picked twice.
- **Reconquest first.** Among the territories it can take, the curse prefers
  ground it **held and lost**, then **unlocked player ground**, then natural
  ground; within the preferred group the pick is the one seeded draw the
  check always makes (the same on every peer, whichever group wins).
- **Locked ground is taken by conquest waves** (§6.8), not by claim parties:
  a wave breaks the lock, then stays and claims.
- **Holding.** No draft — party, wave, hunt or guard — takes a node's
  garrison below `garrisonMinPerNode` (§6.8), so every held node keeps its
  defenders while the curse advances.

**If the curse holds no node at all**, it re-seeds one after `reseedSeconds`
(default 180 s) under the §6.4 rules. The curse can be driven back, never out:
it is the only source of religion points (Religion.md).

### 6.6 The Shardroot

There are no wells, so there is no host well and no Maw backstop.

- **Source**: the Shardroot rides out with the curse — on every curse spawn,
  a `shardrootChance` roll puts it on one unit (Curse_And_Shardroot.md §2.13
  rule 5). **Backstop**: the first spawn after `shardrootGuaranteeSeconds`
  (720 s) carries it if it is not out yet. Exactly one per match.
- **Carry / store / detonate**: unchanged from Curse_And_Shardroot.md §3.1,
  with **Fortress** in place of Hall as the store that awakens the Shardbound
  Hero (for Alanthor, King Lexor).
- **The curse hunts the holder (revised 2026-10-07).** Developer directive:
  *"Curse defends the Shardroot and focuses its attention on the player who
  owns it."* While any player holds it (carrier, hero or enshrining Temple):
  - the curse's garrison size and spawn rate rise by `shardrootCurseBonus`
    (size × (1 + bonus), interval ÷ (1 + bonus));
  - **hunt parties on their own clock.** Every `shardrootHuntSeconds` (the
    first at once when a player takes it) a hunt party of
    `shardrootHuntPartySize` (× the bonus) is drafted from the garrisons
    nearest the holder and presses the holder for as long as they hold it,
    then walks home. At most `shardrootMaxHunts` are out at once. The hunt
    **no longer takes the expansion slot**: claims and fills (§6.5) go on
    while the curse hunts;
  - **every attack wave goes for the holder** (§6.8), and waves come faster:
    the interval is multiplied by `shardrootHolderWaveIntervalMult`;
  - **garrisons go for the holder first**: a garrison whose node has the
    holder within `shardrootHolderAggroRadius` attacks the holder ahead of
    any other intruder (its `guardLeashRadius` still holds). Garrisons still
    defend their own node against anyone else — the curse ignores
    non-holders, it does not let them walk in.
- **The curse guards the Shardroot on the ground (2026-10-07).** Curse units
  still cannot pick the artifact up. While it lies on the ground (a dead
  carrier's drop, a ruined Temple's), the curse drafts a **guard** of
  `shardrootGuardPartySize` from the garrisons nearest it, topped up every
  check. The guard stands Defensive on the artifact: it engages hostiles
  within `shardrootGuardRadius` of it and drops a fight past
  `shardrootGuardLeashRadius` — it denies the pickup by fighting near it.
  A hunt party that has just put the artifact back on the ground joins the
  guard. When a player takes it, the guard **becomes a hunt party** on the
  holder; when it leaves the ground any other way, the guard rejoins the
  garrison.
- **A curse bearer stays home.** The curse unit that carries the Shardroot
  out of a spawn is never drafted into a party, guard or wave: it stays with
  its garrison, so the artifact sits behind the curse's defences.

### 6.7 The curse defends; it advances only to take (2026-10-03)

The curse is a **defensive** force that spreads, not an army that hunts.

- **Garrisons guard their node.** A garrison unit engages only hostiles
  within `guardRadius` of the node it guards, and never chases past
  `guardLeashRadius` from it: past that it drops the fight and walks back.
  It no longer sweeps its whole territory for intruders. A unit whose node
  dies adopts the nearest live node in its territory.
  **A garrison unit stands Defensive (2026-10-05)** — it only returns fire
  on its own; every other engagement is the guard order above (an
  attack-move on an intruder inside `guardRadius`). Why: on the default
  Aggressive stance an idle defender auto-acquired anything in its own line
  of sight, so a defender standing at the edge of its guard radius shot
  player buildings up to `guardRadius` + its sight away and walked out to
  `guardLeashRadius` to finish them. That was the curse "raiding" the
  extractors of whoever started beside it (the 2026-10-05 Sundered Crown
  log: one Gatherer's Hut 35 m from a node was destroyed ten times before
  the first wave ever formed). The guard order looks for intruding UNITS
  in the garrison's own territory, and a player building cannot stand on
  curse ground, so a building is engaged only when it shoots at a defender
  (a tower) or stands in the path of a guard order's attack-move. Drafted
  units (claim, fill and hunt parties, attack waves) stand
  Aggressive while drafted and go back to Defensive when they rejoin a
  garrison. This is the curse's exception to Stances.md §4.
- **Only claim parties and attack waves leave home** (waves since
  2026-10-04, §6.8). A claim party goes only for an adjacent, unlocked
  territory it can take (§6.5), or to fill a free node in ground it holds;
  an attack wave marches on a player (§6.8). Both are DRAFTED out of the
  garrisons (never below `garrisonMinPerNode` a node) — the garrison is the
  curse's only spawner. A unit still on garrison duty never leaves: the
  rules above are unchanged by waves.
- **The Shardroot hunt and guard** (§6.6, revised 2026-10-07) are the two
  other forces that leave home: hunt parties go for the holder, and a guard
  stands over the artifact while it lies on the ground.
- Why: the curse is the only source of religion points (Religion.md), and a
  curse that roams and raids punishes everyone at random. A curse that sits
  on its nodes is a target players choose to attack, and the reward is theirs.

### 6.8 Curse waves and the cap (2026-10-04)

Developer directives: *"Curse should send waves towards the players"*,
*"Curse must be capped at 250 units"*, and the spawn model: *"all spawn as
garrison, then waves are 30% of that."* The curse still defends (§6.7); on
top of that it now **attacks on a clock**, and its whole army has a hard
ceiling. Every number below is a field on `BorderSettings.asset` — this
section names the field, the asset holds the value.

**One spawner: the garrison.** In the living curse **every** curse unit
rises as **garrison** of a node (§6.3, `armySpawnSeconds`). Nothing else
spawns. Claim and fill parties (§6.5), the Shardroot hunt (§6.6) and the
attack waves below are **drafted out of the garrison pool**:

- A draft takes garrison units that are not in a fight; a defender already
  fighting stays in it.
- **No node is stripped bare:** a draft never takes a node's garrison below
  `garrisonMinPerNode`.
- A party wants `mergePartySize` units for a claim or fill,
  `shardrootHuntPartySize` for a hunt and `shardrootGuardPartySize` for the
  Shardroot guard (claims, fills and hunts × the §6.6 bonus while someone
  holds the Shardroot). The unit bearing the Shardroot is never drafted. It takes them from the sending
  territory's garrisons first, then from the guard posts nearest it. If
  there are not enough spare units, the party goes **smaller**; if there are
  none at all, it is **skipped** (logged either way).
- Drafted units leave the garrison count, so their node fields them again
  at its next army spawn (§6.3) — that regrowth is what feeds the next
  draft.

**Attack waves.**

- **When.** The first wave forms at `firstWaveSeconds` of match time, then
  one every `waveIntervalSeconds` (× `shardrootHolderWaveIntervalMult` while
  a player holds the Shardroot, §6.6). The clock runs on whether or not a
  wave could actually be sent.
- **Whom — the strong carry the curse (2026-10-05).** Supersedes the
  nearest-player rule and its `waveTargetDistanceSlack` rotation, which the
  2026-10-05 Sundered Crown log showed feeding the weakest player: the
  Easy AI, whose base sat nearest the curse, took four of six waves (24,
  43, 63 and 75 units) while the Hard AI that had just eaten two
  neighbours took none. Now:
  - Every living player (a standing building) has a **strength**: its
    army power share (the sum, over its combat units, of
    √(damage per second × current HP) — the same geometric mean
    `UnitPower` uses, on live stats) blended with its territory share by
    `waveShareTerritoryWeight` (0 = army only, 1 = territories only).
  - Its **wave share** is that strength, floored at `waveShareFloor` so
    nobody is ever forgotten, renormalised to sum to 1.
  - Shares accrue as **credit**; each wave goes to the eligible player
    with the most credit (faction order breaking ties, the same on every
    peer) and costs that player one wave. Over a match each player's
    count of waves converges on their share: the strongest get the most,
    the weakest the fewest — a deterministic schedule, no draw.
  - **Cooldown.** A player is not eligible while a wave is out against
    them, nor for `wavePlayerCooldownSeconds` after it turned home. When
    every living player is cooling down, the slot is **skipped**.
  - **While a player holds the Shardroot, every wave goes for the holder**
    — §6.6's "every offensive curse force" includes waves. The holder hunt
    ignores shares and cooldown and drafts the full `waveDraftFraction`.
- **How big — sized to the target (2026-10-05).** The ceiling is still
  **`waveDraftFraction` of all the curse's garrison units**; under it the
  wave is drafted, nearest the target first (guard posts by distance to the
  objective, entity order breaking ties — the same on every peer, never
  below `garrisonMinPerNode` a node), **only until its own power reaches
  `waveSizeVsPower` × the target's army power × the target's difficulty
  multiplier** (below), and never smaller than `waveMinSize`. **Its power counts its links
  (2026-12-28):** the more Crystallings and Veilstingers march together, the more each of them
  counts ([Curse_And_Shardroot.md](Curse_And_Shardroot.md) § "Links between the curse's
  creatures", `crystallingLinkWorth`, `veilstingerLinkWorth`), so a wave of them is
  smaller, not stronger, than the same wave was before they linked up. A player with
  no army is met by `waveMinSize` units, not by a third of the curse. If
  the ceiling itself comes to fewer than `waveMinSize`, the slot is
  **skipped**, not banked.
- **Difficulty.** `waveSizeByDifficulty` is a four-entry table — Easy,
  Normal, Hard, Expert — multiplying the wave-size budget against a player
  by that player's AI difficulty (the lobby slot's). **Human players count
  as Normal.** Default: Easy lighter, Normal and Hard as authored, Expert
  heavier; the values are on the asset. It changes how big a wave is, not
  how often a player is chosen (strength already does that).
- **Log.** Each slot logs the shares (`WAVE shares — <faction> <share>
  (army <power>, <territories> terr)…`) and each launch
  `WAVE n -> <faction> (share s, size k vs power p)`.
- **What it attacks.** The target player's **nearest territory** — the one
  holding their building nearest the curse — and in it, their nearest
  production building (anything that trains units) for preference, else
  their nearest building there. The wave marches in formation, attack-moving,
  and fights. Whenever it stands idle it re-targets: the nearest hostile unit
  in that territory, else the nearest of the player's buildings there, else
  the player's nearest building anywhere (whose territory becomes the new
  one). A wave hunting the Shardroot holder re-aims at the holder instead.
- **Conquest waves (2026-10-07, `conquestWaves`).** When the target holds a
  **locked** territory that borders curse ground, the wave marches on that
  territory instead — the one whose locking structure stands nearest a curse
  node — and its objectives are **the structures that lock it** (extractors,
  Fortresses — §3). Idle, it goes for the next locking
  structure there before any unit. The moment the territory is **unlocked**,
  the wave does not go home: it **becomes a claim party** on it (§6.5 — it
  stands until the meter turns, then raises a curse node on a free resource
  node). That claim is not counted against `maxConcurrentClaims`: the ground
  was won in battle. Logged `[CurseTerritory] CONQUEST — …`.
- **Going home.** After `waveDurationSeconds`, or once it is reduced below
  `waveRetreatFraction` of the size it set out with, or when the target
  player has nothing left standing, the wave turns back: its units **become
  garrison** of the curse node nearest them at once, and the §6.7 leash walks
  them home (a fight past `guardLeashRadius` is dropped). They count toward
  that node's garrison from then on.
- **Warning.** Every wave pings the minimap at the curse node nearest the
  target and at its objective, logs `[CurseTerritory] WAVE …`, and the
  targeted player is told a curse wave is coming.
- Waves stand on player ground and therefore claim it (§6.1, §6.2) — that is
  intended: a wave left alone in a territory drains it.

**The cap.** ~~Live curse units never exceed `maxCurseUnits`.~~
**The cap follows the ground (2026-10-07).** Developer directive: *"Curse
unit cap should be proportional to territories held (max of 1000 units)."*
Live curse units — every curse creature, whatever raised it — never exceed
`curseUnitsBase` + `curseUnitsPerTerritory` × the territories the curse
holds, and never `maxCurseUnits` (the ceiling, the directive's maximum).
A curse that conquers fields more; a curse driven back fields less — its
surplus is not culled, it is simply not replaced. The held count is the
ownership meter's, so every peer reads the same cap. There is **one gate**: every spawn path asks
how much room is left under the cap (live units counted once per ask) and
raises at most that many. In the living curse the only spawner is the
garrison, so **the cap bounds the garrisons**, and waves and parties — being
drafted from them — are bounded with them. When the room is short at an army
spawn, **nodes under attack** (a hostile within `guardRadius`) are topped up
before any other node. The curse's event spawns — blood pools on cursed
ground, a failed rite's backlash, a corrupted well's defenders, a worker
turned by the veil, the Feraldis Violent Extraction final wave — take
whatever room is left at the moment they fire, and raise nothing at the cap
(an infected worker still dies; no creature rises).

### 6.9 Cursed ground (2026-10-16)

Developer directive: *"Cursed ground propagates immediately in the radius of
the nodes, then propagates in a natural looking way and with the curse.
Territories are no longer owned by the curse, they are just unconquerable.
The curse should show on the minimap respecting the shape it has on the
terrain. The debuff happens whenever a unit is on top of the curse."*

#### 6.9.1 The field

Cursed ground is a field over the whole map in **triangles** (2026-12-26;
before, in the build grid's squares). Developer: *"The curse is too much like
a square grid. Can we make it a triangular grid so that it looks more
matural"*. Their sides are about 3 m long, no two triangles are alike and no
direction runs through the map, so the curse ends in broken crystal edges at
every angle. On average one is as much ground as one build cell (4 m²): what
is counted or paid by the cell is worth what it was. The same map always has
the same triangles (`Border/CurseGround/CurseLattice.cs`).

A cell is cursed or clean; a cursed cell remembers the curse node that
**feeds** it. It is simulation state — every lockstep peer computes the same
field, it is in the state hash and in saved games — and it is the ONE answer
to "is this ground cursed": the debuff, the claim rule, the crystal shell
drawn over it, the minimap and the AI's route-finding all read it.
Water, cliffs and other impassable ground is never cursed: a cell must lie in
a territory AND have walkable terrain in it (not blocked by the
PassabilityGrid's terrain mask: mountains, cliff faces, deep water, forest),
which every peer reads identically. Buildings do not block it.

**The drawn edge is the damage edge (2026-12-24, developer: "There must be a
CLEAR edge to the crystal curse (this is important for gameplay because units
inside take damage)", "cell field is the truth source").** On ground one can
walk, the shell ends along the triangles' own sides, in one bright line
([Art_Direction.md](Art_Direction.md) §6.6). The look alone goes further where
nobody can stand: it climbs the cliffs, outcrops and trees that border cursed
ground (this replaces the 2026-10-17 rule that it stops at a mountain's foot).
Those cells are still never cursed, and no line is drawn along them.

#### 6.9.2 How it spreads

1. **A node curses its circle at once.** When a curse node rises (and at
   match start), every passable cell within `nodeAuraRadius` of it turns
   cursed, fed by that node. A circle, this one and every other in this
   section, takes the cells whose three corners all lie in it, or nearly: its
   rim has no teeth, and its cells are as much ground as the circle is.
2. **Creep.** Every `groundCreepSeconds` the front advances: each clean
   passable cell next to cursed ground turns cursed with a chance set by
   `groundCreepChance`, varied by a seeded noise so the edge grows in
   organic fingers, not rings. That is the chance of a cell the curse touches
   on one side; with every further side it is `groundFillBias` times as large,
   so gaps close and the front stays a broken edge instead of a comb. The
   curse goes round a cliff, never through it: it passes from cell to cell
   only over a side that can be walked across, and a cell that a cliff cuts
   in two hands nothing on. Creep stops `groundCreepMaxDistance` from the
   feeding node — creep alone cannot eat the map.
3. **Curse units stain it.** Ground under a STANDING curse unit (§6.2's
   rule: idle, or its order's destination is here) turns cursed much faster:
   its cell and the cells around it, within `groundStainRadius`, each turn
   with `groundStainChance` per creep step, with no distance limit. Staining
   is how the curse carries its ground into new territory.
4. **Sacrifices curse ground where they die** (§6.9.5).

New cursed ground is fed by the node feeding the cursed ground it grew from;
ground with no cursed neighbour (a sacrifice in the open) is fed by the
nearest living curse node.

#### 6.9.3 How it recedes

When a curse node dies, the ground it fed is **orphaned**. An orphaned cell
that touches ground still fed by a living node is adopted by that node, so
connected cursed ground fed by other nodes stays. The rest **recedes**: every
creep step, an orphaned cell next to clean ground turns clean with
`groundRecedeChance` (and `groundFillBias` with every further side, so single
points break off first) — the edge eats inward, the same organic shape in
reverse — until it is gone. If a new node rises nearby first, its creep
re-adopts what is left.

#### 6.9.4 Territories

- **The curse owns no territory.** Curse units add nothing to any meter
  (§6.1 retired). Where the curse's own logic needs a "held" territory (its
  garrisons, fill parties, expansion), it means **a territory with a living
  curse node in it**.
- **Unconquerable.** A territory with ANY cursed ground in it cannot gain
  claim for a player: the meter does not rise there. Decay is unchanged — a
  player who already holds it keeps it while it stays built or occupied
  (§2.3), but ground they abandon decays as usual and nobody can claim it
  again until its cursed ground is gone.
- **Expansion** (§6.5) keeps its shape: a party walks to an adjacent
  territory, stands there (staining it, sacrificing, §6.9.5) for
  `mergeSeconds`, and raises a curse node on a resource node in it. It no
  longer waits for a meter — there is none for the curse — but it still
  pauses while hostiles are within `mergeDefendRadius`.

#### 6.9.5 The sacrifice ("Veil Offering")

Every curse creature (Crystalling, Veilstinger, Godsplinter) has an active
ability: it **channels for 15 s, then dies**, and the ground within a radius
of where it died turns cursed at once. Bigger creatures curse more: the
radius is the ability's base radius × the creature's claim size (1 / 2 / 3).
Only **death or a stun** breaks the channel; damage does not. The death pays
no kill to anyone (no religion points, no bounty). The curse uses it during
expansion: a party standing in its target territory offers up members,
`sacrificeShare` of the party at most, one every `sacrificeIntervalSeconds`.
The channel time and base radius are the ability's data
(`Border/Units/Abilities/VeilOffering`).

#### 6.9.6 What it does to units and buildings

The hostile-ground effect (Curse_And_Shardroot.md §2.5b) applies to every
non-curse unit **standing on a cursed cell** — wherever the ground has
reached, not within a fixed circle. Its two tiers keep their meaning: the
lighter tier anywhere on cursed ground, the deep tier on cursed ground close
to a living node (the inner part of `nodeAuraRadius`); buildings crumble only
on deep ground.

#### 6.9.7 The Litharch's Cleanse plants a Cleansing Ward (2026-10-22)

Every Litharch has an active ability, **Cleanse**: the player (or the AI)
**places a Cleansing Ward** the way any building is placed, except that the
Litharch stands off and does it from a distance — a small stone ward with a
crystal on it. The Litharch is free the moment it lands; the ward does the
work.

- **Placement is building placement (2026-11-06).** The cast shows the ward's
  ghost, the build grid and its footprint, **snapped to the 2 m build grid**,
  white where it may stand and red where it may not, and a refused click names
  the rule and keeps placing. It answers to the building geometry rules (map
  edge, terrain, overlap, resource nodes, obstacles, the owner's own plans).
  It does **not** answer to the territory gate or the cursed-ground rule: a
  ward exists to stand on cursed ground no one holds yet. It must lie within
  the card's reach of the Litharch (shown as a second ring); it is not clamped
  to the reach any more, because a ward that lands somewhere other than its
  ghost is not placement. The simulation re-runs the same test, so a refused
  cast costs no cooldown. The rule for every building an ability raises:
  [Build_Grid.md § Buildings raised by abilities](Build_Grid.md).

- **The ward is a building** the player owns. It stands **until it is
  destroyed** — it has no lifetime. Its HP, armour, body and sight are on
  `CleanseWardSystem.asset` (beside the ability).
- **The starting circle** (the ability's radius) is cleared of cursed ground
  the moment the ward lands, with its falloff band thinned at once.
- **It pulses** every `pulseSeconds` (2 s, on the asset): each pulse clears
  the circle again and **grows** it by a constant **area** a pulse (the
  ability's rate times the pulse length), so the radius slows as it widens,
  up to the ability's maximum radius. Between pulses a living node's creep
  may stain the edge back; the next pulse takes it again — **the curse
  retreats in steps**. **The circle is full with the fifth pulse after the ward was
  planted** (2026-12-26, developer: *"about 5-6 pulses to drive the curse away
  completely"*), and the ability's rate is set for that. On screen each pulse is
  **a calm wave like rings on still water**, from the ward to the edge of the clean
  circle, and that edge stands there faintly between two pulses and grows with the
  circle. Where the wave meets the curse stands **a wall of light**: the pulse drives
  it on, and it pushes the crystal back before it; between two pulses it stands low
  and holds the line. A Cleanse Pulse is the same wave with the same wall, stronger,
  once, out from where it lands (2026-12-26; before, one blue aura that looped). The
  ground is clean the moment the ward pulses; on screen the crystal goes when the wall
  comes to it, up to a second later. The ward is a crystal statue, and its pulse is
  heard: [Art_Direction.md § 6.8](Art_Direction.md) (`WardPulseVfx`). Its prefab is on
  `CleanseWardSystem.asset`.
- **A falloff band** outside the circle is thinned on every pulse: a cursed
  cell in the band clears with a chance that is 1 at the circle and falls to
  0 at the band's outer edge, so the cleared ground keeps a soft edge. The
  dice fall for each corner, and a triangle goes when its three corners do:
  the clean ground ends in one ragged line and leaves no crumbs.
- **The curse goes for wards.** A curse unit with a ward in its scan picks it
  before anything else (`TargetingSystem`, the ward flag), and an attack wave
  sent at a faction strikes a ward in the territory before its production
  buildings (`CurseTerritorySystem.Waves`). A ward is therefore something the
  player must **defend**; left alone, the curse tears it down and takes the
  ground back.
- **How many, how close** — the Field Hospital's rule (now the Healing
  Ward's, [Sects.md](Sects.md) Renewal): a team (a faction and
  its allies) keeps at most `capPerTeam` wards standing, and no two closer
  than `minSpacingMetres` (`CleanseWardSystem.asset`). A cast past the cap or
  too close is refused and costs no cooldown; the AI never sends a Litharch
  to a spot it could not plant.
- **A ward never decays** (§6.9.9): it stands on cursed ground by design.
- **The cooldown** is charged at the cast, as for any card. There is no
  channel to break: being hit or ordered away no longer matters.
- A ward is not placeable from the build palette, costs nothing beyond the
  cast, and counts for nothing in the Score.

Every number of the circle — starting radius, reach, cooldown, area a second,
maximum radius, falloff width — is the ability's data
(`TempleOfRidan/Units/Litharch/Abilities/Cleanse/Cleanse.asset`); the ward's
own body, pulse and art are `CleanseWardSystem.asset`. The 2026-10-18 model
(the Litharch channelling in place, healing allies in the circle, broken by a
hit or an order) is retired; the `CleanseHeal` effect on the card is unused.

**Cleanse Pulse (2026-11-06)** is the Litharch's second cleansing ability, for
when ground has to be cleared now and nothing need stand there afterwards: an
aimed ring (not a placement), a **single strong pulse** that clears its whole
circle and thins a falloff band in one burst, and **leaves no building** — so
there is nothing to defend, no team cap and no spacing rule, and nothing keeps
a living node's creep from growing back. Aimed beyond its reach it lands at the
edge of the reach, toward the point. Its numbers are on
`TempleOfRidan/Units/Litharch/Abilities/CleansePulse/CleansePulse.asset`. The
AI uses it where a ward is refused or still on cooldown.

The Litharch is the one non-hero unit allowed **several active abilities**:
Cleanse and Cleanse Pulse from the start, and the Healing Ward once the
Sect of Renewal's research is bought. The dock's skills tray draws one button per
active, so all are castable.

#### 6.9.8 Owned ground sheds the curse (2026-10-18)

In a territory **owned** by a faction that has **chosen a culture other than
Runai** (Alanthor or Feraldis), cursed ground **fades**: every creep step a
cursed cell next to clean ground turns clean with `groundRecedeChance` — the
same edge-inward recession as orphaned ground (§6.9.3), but even while its
node lives. It never fades **inside a living node's own circle**
(`nodeAuraRadius`), so a node in or beside held ground still holds its core,
and its creep keeps fighting the fade at the edge. Runai do not shed the
curse: they make their peace with it instead (Age_1_Runai.md). A faction in
Age 0 has chosen no culture, so nothing fades for it yet.

#### 6.9.9 Buildings on cursed ground decay (2026-10-22)

Developer: "buildings on top of curse start to decay (they suffer from
damage over time, they take more damage from enemies and work slower)."

A **finished** player building whose position is on cursed ground:

- **loses HP every second** — `dotPercentPerSecond` of its max HP a tick,
  credited to nobody (a building the curse rots down is nobody's kill);
- **takes more from every hit** — each hit is multiplied by
  `damageTakenMultiplier`;
- **works slower** — its training, its research and what it extracts run at
  `workSpeedMultiplier` of their speed.

Sites and plans are not finished and do not decay (the money is in the
ground, not in a building). The **Cleansing Ward** (§6.9.7) and the **Runai
Sanctuary** (it stands on cursed outcrops with Consecrated Ground) are exempt;
so is everything the curse itself owns. The numbers are on
`CursedGroundDecaySystem.asset` (`Border/CurseGround/`, read by
`CursedGroundDecaySystem`; the hooks are `CursedGroundDecay.WorkSpeed` and
`CursedGroundDecay.IncomingMultiplier`). Cleanse the ground and the decay
stops the same second; the HP already lost stays lost until repaired.

### 6.10 The curse takes an army (2026-10-18)

Developer: "Every 10 minutes the curse can convert an army for itself and
uses it immediately to attack a random player. The converted army becomes
visible to all players and they retain any upgrades they had when converted."

- **When:** every `armyConversionSeconds` of match time (the first at that
  second too), on `BorderSettingsSO`.
- **Whose army:** a random player (seeded, lockstep) that has at least
  `armyConversionMinUnits` soldiers — workers, scouts, caravans, heroes, the
  Shardbound King and units under Friendly Fire never count. The curse takes
  that player's **largest body of soldiers** (soldiers within
  `armyConversionLinkRadius` of each other), at most `armyConversionMaxUnits`,
  nearest its middle first. A player at peace with the curse is never chosen.
- **The curse must SEE the army, and only near its nodes (2026-10-19,**
  developer: "MUST have LOS over the army it takes!", then "The curse can only
  trigger the army conversion close to its nodes"**).** Only soldiers within
  `armyConversionNodeRadius` (on `BorderSettingsSO`) of a living curse node
  count — for the minimum, for the body and for the take; curse units do not
  extend it. A player whose army stands away from every curse node is passed
  over; if no player has an army near a node, nothing is taken that time.
- **What happens to it:** the units become the curse's, keep every upgrade
  they had (research is written into a unit's own stats), and leave their old
  owner's control and population. They are **visible to every player**
  wherever they go (fog and minimap).
- **At once:** they march as a curse attack wave (§ 6.8 shepherding) on a
  random **other** player's nearest building — or on their old master if no
  other player has buildings. Every player is told, and both ends are pinged.
- This is the curse's own power. Friendly Fire (Sects.md) never changes an
  owner.

## 7. Winning

**Elimination is the only victory.** Last player — or last team (Teams.md) —
standing wins. The curse cannot win; if the last players fall together, the
match is a draw.

**Out stays out (2026-12-12).** When a faction is eliminated everything it owns
dies, units garrisoned in a Farm, a tower or a wall included, and whatever of
it is still alive on a later check dies then. An eliminated faction places
nothing, and a computer player stops thinking (`EliminationSystem`).

**One exception (2026-10-09): ascension** — a faction whose enshrining
Temple survives the Shardroot's 10-minute countdown wins
([Curse_And_Shardroot.md §3.1c](Curse_And_Shardroot.md)).

**Second exception (2026-10-18): Sanctum dominion** — a faction (or team)
that holds **every Sanctum on the map at once** starts a **10-minute
countdown**; if it still holds them all when it ends, it wins.
**2026-11-17 (decision 70): on a map with three or more Sanctums, all but one
is enough** (`SanctumSystem.DominionNeeds`); "every Sanctum" below reads that
way. A map with one or two still needs all of them. Losing any
Sanctum — to a player or the curse — cancels the countdown, and taking them
all again starts a fresh 10 minutes. Rules in § 11.4.

**Both timed victories are public (2026-10-19).** Developer: "Both timed
victories (shardroot and sanctum) should present a timer to all players so
that they know how long until they win/lose the game. Issue a warning message
every 2.5 minutes." While either countdown runs, every player and spectator
sees it beside the match clock (who, which victory, mm:ss left), and everyone
gets a warning notice when it starts, every `countdownWarningSeconds` of time
left and at the final marks (`countdownFinalWarnings`) — config values on
`SanctumSystem.asset` and `ShardrootEmpowerment.asset` — plus one when it is
cancelled. Details in § 11.4 and
[Curse_And_Shardroot.md §3.1c](Curse_And_Shardroot.md).

**2026-11-23 (decision 120): the fall is instant.** `fortressRebuildGraceSeconds` is 0: a
faction that has had its Fortress is eliminated the moment its last keystone falls. There
is no rebuild window and no clock; rubble still lets a fallen keystone be rebuilt while
another keystone stands. Where the paragraph below speaks of the grace, read it as zero.

**2026-11-17 (decision 69): a player falls with its keystones.** The
keystones are the Fortress, the Temple of Ridan, the culture's landmark
(the Vault of Almierra for Alanthor) and every sect building: one of each, ever. A faction that has
had its Fortress is eliminated once all three have been down — fallen, or
never built — for `fortressRebuildGraceSeconds` (`EliminationSystem.asset`)
without one FINISHED again on its rubble; any one standing stops the clock.
While a keystone stands, or the grace runs, nothing else can eliminate it;
once it is out, its other buildings, Workers, army and ground do not keep it
in. The Fortress takes real damage only from siege, which scales with the
engines brought (`FortressFallSystem.asset`). A fallen keystone leaves
rubble — the only place it can be built again, whoever holds the ground
(`KeystoneRubble`). It is rebuilt from the button that appears over the rubble
when Workers are selected (as on a resource node), never from the build
palette. A player left with no way to rebuild (no Workers — they train only at
the Fortress) is not eliminated early: it is out when the grace runs out, like
anyone else (developer, 2026-11-17). The rebuild costs nothing but the Workers' time: the
challenge is keeping the Workers and the site alive until the grace runs out —
and a share of its price (`rubbleRebuildCostShare`, `FortressFallSystem.asset`). The three rules below now apply only to a faction that
never had a Fortress.

A faction is eliminated by **any** of three rules (`EliminationSystem`, all
checked on the lockstep clock, so every peer drops the same faction on the
same tick):

1. **No lifeline** — no Fortress, no military building and no Worker (the
   original rule, with Fortress in place of Hall).
2. **No territory** (2026-10-08, developer: "Players die when they have no
   territories.") — the faction has held **no territory at all** for a
   continuous grace period (`noTerritoryGraceSeconds` on
   `EliminationSystem.asset`, beside `EliminationSystem.cs`). Holding one
   territory again at any moment inside the grace cancels it; the clock starts
   over the next time the last territory is lost. The rule arms only once the
   faction has held ground at least once, so a start that has not been claimed
   yet is never a death sentence. Ground is the economy (§1) and the only
   place a faction may build (§5); a faction with none can never recover it
   (claims need ground bordering Fortress-linked territory, §10), so it is
   already out of the game — the rule ends the match for it instead of
   letting a landless remnant linger for an hour.

3. **No buildings** (2026-10-09). Developer approved: "OK". The v8 batch ended
   two of three matches at the 90-minute cap because of **zombie factions** —
   Blue (match 2) held one territory from minute 60 to 90 with **0 buildings
   and 3 units**; Red (match 3) held two territories with 0 buildings and 3
   units. Standing units keep a territory's ownership meter, so rule 2 never
   fired, and no AI sends an army after three stragglers. As in StarCraft, a
   faction with **no buildings left** (finished or under construction; plans
   do not count, Planned_Buildings.md) is eliminated after the same
   `noTerritoryGraceSeconds` grace; placing any building inside the grace
   cancels it.

**What happens to an eliminated faction's leftovers** (all rules alike): every
unit and building it still owns is destroyed on the tick of elimination
(Health 0 — DeathSystem does the destruction, as for any death). Nothing of an
eliminated faction stays on the map, so a remnant army can never stand on a
territory and claim or hold it, and a surviving building can never lock one.
This is the convention the lifeline rule already had; the territory rule keeps
it.

**Superseded in timing (2026-10-09):** developer: "I need deaths to start occurring from minute 15 or even earlier", with ~45-minute 8-player matches. The late game now comes earlier (the minute is `allInAfterSeconds` on `SimpleAISystem.asset` and `nodeLifetimeMinutes` on `TerritoryIncomeSystem.asset`), and stalled factions are hunted before it ([Game_AI.md § 6o](Game_AI.md)). Read "minute 30" below as "the late game".

**Late game.** Late game starts around minute 30, and from there players are
expected to start falling (developer, 2026-10-08). The AI's side of that is the
all-in doctrine ([Game_AI.md § 6n](Game_AI.md)).

### 7.4 Field Intelligence — the end of the hunt (2026-10-20)

Developer: "Endgame is a chase for the missing enemy assets. When an army is in
a territory, create pointers to any remaining units/structures that impede
victory, so that human players know where they are." Elimination needs every
lifeline gone (§ 7) and a claim needs the hostile army outweighed (§ 2.2), and
the last of either — a worker behind a hill, a wall stub, a squad in a large
territory — turned the late game into a search.

**Field Intelligence** is a Fortress research, **every culture**, gated to
**Fortress L3** so it is an endgame tool (cost and time on its SO,
`Age0/Buildings/Fortress/Research/FieldIntelligence`). Once researched, every
territory in which at least one of your **soldiers** (a unit that weighs on the
meter, § 2.1) stands shows a marker on everything hostile there that stands
in your way:

- **every hostile soldier** — what weighs against you on the meter;
- **every hostile building and construction site** (walls included, plans
  never — they are invisible to enemies) and **every hostile worker** — what
  keeps a faction alive (§ 7).

Markers appear **only on ground you have explored** (revealed at least once);
the tech shows what you have mapped, it is no map hack. A marker sits over its
target in the owner's colour (soldiers ▼, structures and workers ◆); a target
off screen is an arrow on the screen edge pointing at it. The curse is never
marked — it keeps no faction alive and weighs on no meter. Presentation only
(`UI/World/EndgameMarkers.cs`); the AI has its own intel and does not need it.

## 8. Knobs

All in `TerritoryOwnership.asset` / `BorderSettings.asset`:
`claimRate` 1, `claimExponent` 1.0, `decayRate` 3, `curseClaimMultiplier` 2,
`nodeBuildSeconds`, `nodeAuraRadius`, `initialNodes`, `reseedSeconds` 180,
`shardrootGuaranteeSeconds` 720, `shardrootCurseBonus` 0.5, plus the existing
`armySpawnSeconds` (120 since 2026-10-03, was 180), `armyGrowth`,
`garrisonCap` (now **per node**), `expansionSeconds`, `mergePartySize`,
`shardrootChance`, and (2026-10-03) `guardRadius` 30, `guardLeashRadius` 45,
and (2026-10-04, §6.8) `firstWaveSeconds`, `waveIntervalSeconds`,
`waveDraftFraction`, `waveMinSize`, `garrisonMinPerNode`, `waveDurationSeconds`,
`waveRetreatFraction`, `maxCurseUnits`, and (2026-10-05, §6.5, §6.8)
`claimGraceSeconds`, `waveShareTerritoryWeight`, `waveShareFloor`,
`wavePlayerCooldownSeconds`, `waveSizeVsPower`, `waveSizeByDifficulty`, and
(2026-10-07, §6.5, §6.6, §6.8) `curseUnitsBase`, `curseUnitsPerTerritory`
(`maxCurseUnits` is now the ceiling), `maxConcurrentClaims`, `conquestWaves`,
`shardrootHuntSeconds`, `shardrootHuntPartySize`, `shardrootMaxHunts`,
`shardrootGuardPartySize`, `shardrootGuardRadius`, `shardrootGuardLeashRadius`,
`shardrootHolderAggroRadius`, `shardrootHolderWaveIntervalMult`.
`waveTargetDistanceSlack` is retired with the nearest-player rule.
(2026-10-16, §6.9) `groundCreepSeconds`, `groundCreepChance`,
`groundFillBias` (2026-12-26),
`groundCreepMaxDistance`, `groundStainRadius`, `groundStainChance`,
`groundRecedeChance`, `sacrificeShare`, `sacrificeIntervalSeconds`;
`curseClaimMultiplier` is retired (the curse claims nothing).
`raidSeconds` is retired with the raids.

## 9. Known risks (to watch in playtest, not to fix in advance)

- **Curse snowball.** Any-node building + double weight + compounding garrisons
  is positive feedback with no ceiling. First knobs if it runs away:
  `expansionSeconds`, `armyGrowth`, a cap on concurrent curse nodes.
- **Wide empires are cheap again.** The escalating Hall price is gone; the only
  cost of a territory is holding it. The user's call (2026-09-29): see what
  happens.
- **Collapse is brutal.** Losing ownership deletes every building in the
  territory. That is intended; it is also what makes a lone unguarded extractor
  the most important building on the map.

## 10. Fortresses anchor the empire (2026-10-01, cap removed 2026-10-04)

> **2026-10-04 (developer: "Remove the limit. It should be granted by how much
> you can defend, not a hard cap."):** the territory limit (Fortress levels +2
> once aged up) is **deleted**. Fortress levels and extra Fortresses no longer
> buy room. Superseded text is not kept.

**There is no cap on how many territories you hold. You hold what you can
defend.** Ground is kept by the meter (§2-§3) and nothing else: standing
military fills it, a stronger hostile army drains it (the tug of war, § 2.2), empty unbuilt
ground decays, and losing ownership collapses everything you built there.
Spread an army too thin and its ground decays or is drained out from under it;
a building holds a territory against decay, and an extractor or a Fortress
locks it.

**Claims open at age-up.** In Age 0 you hold your start territory only (the
age gate of [Regions.md](Regions.md) — not a cap): an army standing on other
ground claims nothing (frozen, with a notice). From age-up you may take any
number of territories, subject to the connection rule below.

**Connection.** You may only take ground that **borders** territory linked to
one of your Fortresses through ground you hold. Held ground that **loses** that
link ~~wears down~~ (removed 2026-11-09, decision 42 — cut-off ground is kept until conquered): every one of your buildings there loses its full health over
**240 s**, so the lot is gone in about four minutes unless the link is restored.
The curse is bound by neither rule.

Implemented in `TerritoryClaimSystem` (`ComputeReach`, `MayTake`,
`WearDisconnected`; the refusal notice is `NoticeRefusedClaim`).

## 11. Territory types (2026-10-01)

Every territory has up to five nodes, set by its TYPE — the scene's node
markers no longer decide anything; nodes are generated from the type.

| Type | Nodes |
|---|---|
| **Start** (holds a player start) | 3 supply, **3 iron** (2 until 2026-10-02 — Veilstone_Economy.md §6), 1 veilstone |
| Normal | 3 supply |
| Normal + iron | 2 supply, 1 iron |
| Normal + veilstone | 2 supply, **1-2 veilstone** (a seeded draw per territory; 1 until 2026-10-03) |
| **Empty** | none — position and build space only |
| **Veilstone rich** | 4 veilstone, **starts cursed** (a curse node on every outcrop) |
| **Iron rich** | 3 iron |
| **Sanctum** | none — its holder earns **1 Religion Point a minute**, sect powers recharge faster and a veilsteel trickle (§ 11.4, 2026-10-18); holding every Sanctum starts the dominion countdown (§ 7) |

**Placement is random inside the territory** (2026-10-01): each node lands on
a random legal spot, 9 m from the territory's other nodes and outside every
**start clearing** (below) — from a per-territory seeded stream, so every peer
lays the same map. **Never in the restriction zone (2026-10-02):** a node's
whole 4 m footprint keeps **10 m** clear of any OTHER territory — covering
the band inside every border where the border wall runs and no AI building
stands (5 m, Age_1_Alanthor.md § The AI's wall) — and its centre stays 8 m from impassable
ground (lake, mountain, map edge). A territory too thin to fit a node under
those rules comes up short, and the generator logs it.

**Every map has at least one of each special type** (Empty, Veilstone rich,
Iron rich, Sanctum); the rest are the three Normal kinds. The type is authored
on `RegionSeedMarker.Resources`; `Auto` (the default) is resolved from the
match seed, filling the missing special types first. A map with too few
non-start territories logs a warning.

**The Normal kinds are dealt 1 : 2 : 4 (2026-10-03)** — of every seven filler
territories, one is Normal, two are Normal + iron and four are Normal +
veilstone (~57 % carry veilstone, was an even third each). Veilstone is what an
aged-up army runs out of (Alanthor mine it with Veilstone Mines since decision 42;
the Trading Outposts of the time are retired, decision 55): a 0.0.33 batch on
Veilmarch dealt 23 outcrops to 8 players and every faction held 1-3 of them.
With the new deal and the 1-2 draw, Veilmarch's 33 fillers carry ~19
veilstone territories and ~28 of their outcrops (was 11), ~40 on the map in
all. The kinds are interleaved by a smooth weighted round-robin over the
seed-shuffled territories, so small maps get their share too. The weights and
the outcrop range are `TerritoryResources.asset` (beside `TerritoryResources.cs`).

Implemented in `TerritoryResources` (resolve + generation), the
`SpawnDelayHelper` resource step, `CurseNodeSeeding.CurseVeilstoneRich` and
`SanctumSystem`. The territory hover overlay shows a Sanctum's +1 RP/min.

**The curse starts somewhere new each match (2026-10-07).** The authored
curse territories (Veilstone rich) swap types with territories drawn from
the match seed (`randomizeCurseTerritories`, TerritoryResources.asset). On a
mirrored map the draw is one territory and its three mirror images, so every
seat faces the same curse; it is never a home or a territory bordering one.
The log names them: `the curse starts in … this match`.

**A map may pin its curse (2026-10-17).** A Veilstone rich territory whose
`RegionSeedMarker.CurseStaysHere` is set is never swapped away: the curse
always starts there, and only the map's other curse territories are dealt.
Yiel Lymwérra's island uses it ([Maps/Yiel_Lymwerra.md](Maps/Yiel_Lymwerra.md)).

**Small territories keep proportionate node margins (2026-10-17).** A node
keeps 10 m clear of any other territory and 8 m from impassable ground; in a
territory too narrow for that, both are capped at 35 % of its shorter
bounding-box half-width (`TerritoryResources.ComputeMargins`), so a small
island or pocket still gets its nodes. Territories wide enough are unchanged.

**Home nodes line the edge (2026-10-07).** In a home territory every node
stands at least `homeNodeMinOffset` (TerritoryResources.asset) from the start
on one axis or the other — a square band along the territory's edge — so
the AI's main camp and its wall ring (Game_AI.md § 6g) are never built round
a node. Applies to every map; a home too small for the band comes up short
and says so in the log.

**The start clearing (2026-10-06).** Every player start opens on clear,
walkable ground. Within `StartClearing.asset` → `radiusCells` build cells of
each start position (where the Fortress was placed), in whatever territory
that ground lies:

- **no resource node stands** — supply, iron, veilstone or veilsteel, and so
  no curse node either (the curse rises only on resource nodes). It is a
  node-site legality rule (`ResourceNodeSite`), so generated nodes, mirrored
  copies, marker-path nodes and the curse's later precipitation all obey it;
- **no impassable paint survives** — the `NoWalk` terrain layer is removed
  from the circle and its weight handed to the dominant walkable layer
  around the start, so the ground looks walkable as well as being walkable,
  and the passability grid and nav cost field are re-derived for it;
- **no trees, and no forest stand blocks a cell.**

The heightmap is not touched: ground blocked by the incline budget or the
water line (a cliff, a lake) stays blocked — that is a map-authoring matter.
The clearing is applied once at match load, from the map's terrain data and
the sorted start positions, so every lockstep peer clears the same cells. A
home too small to fit its nodes outside the clearing comes up short and the
generator logs it, as for any thin territory. Implemented in `StartClearing`
(`GameSystems/World/Terrain/`), called from `SpawnDelayHelper` before the nature
regions, reachability and node generation.

**An authored Start territory stays a Start (2026-10-05)** whether or not a
player is seated there. It used to be re-dealt as an ordinary type when no
start stood in it, so a two-player match on a four-seat map changed the empty
corners, the quadrants of a mirrored map stopped matching, and the node layout
fell back to random (one home's outcrop landed where nothing could reach it).
The map author's seats keep their layout for any player count.

### 11.1 Map review (2026-10-01)

| Map | Territories | Homes | Free for types | Verdict |
|---|---|---|---|---|
| Hollow Table | 5 | 2 | 3 | **Redraw** — needs at least 4 non-start territories for the four special types (Empty is missing) and has no room for any Normal filler |
| Sundered Crown | 17 | 4 | 13 | OK |
| Sundered Reach | 13 | 3 | 10 | OK |
| Twin Spans | 25 | 6 | 19 | OK |
| Veilmarch | 45 | 8 | 37 | OK |

With node generation, no map needs its node markers moved: the old authored
layouts (homes with 6-8 nodes, territories with no ore, 4-veilstone centres)
are simply ignored. The supply/iron/veilstone/veilsteel/well/blight-pocket
markers in the scenes are now inert and can be stripped on the next re-bake.
None of the five maps authors a region `Kind` other than Normal.

### 11.2 Node purity (2026-10-07)

Developer: "Add 3 levels of purity to resource nodes. 1 - Pure produces 150%
of resources, 2 - Normal produces 100%, 3 - Poor produces 50%. Starting node
resources are all pure. The rest is a mixture: 2 pure nodes for every 3
normal and for every 10 poor."

- Every generated node — supply, iron and veilstone alike — has a **purity**:
  Pure, Normal or Poor. It scales everything the node's slot pays, empty or
  built, at every extractor level and through every research multiplier; a
  node pays at its purity's rate. (The Fortress
  level no longer scales slots at all since 2026-10-08, § 11.3.)
- **Start territories are all Pure**, seated or not, so the opening is the
  same as before purity existed.
- **Every other node is dealt from a shuffled bag** of 2 Pure : 3 Normal :
  10 Poor, refilled when empty, in territory order from the match seed, so
  every peer deals the same grades and the mix is exact over each 15 nodes
  rather than likely. On a mirrored map a node's mirror images take ITS
  purity, so every seat still opens on the same ground.
- A node made any other way (scenario fixtures, curse refills of an emptied
  outcrop keep the node they refill) is Normal unless it was dealt a grade.
- The purity is shown with the node's name (Pure / Poor; Normal is unmarked).
- The three multipliers and the bag's mix are on `TerritoryResources.asset`.

### 11.3 Finite nodes, twice as long (2026-11-11, decision 56)

> **[Decision 56](Unification_Decisions_2026-10-03.md) (2026-11-11) restored finite nodes,
> after the first decision-55 test.** Decision 55 (a) — "nodes never run out" — lasted one
> test and is withdrawn.
>
> - **Every node holds a finite reserve again** — supply, iron and veilstone — and every unit
>   its slot pays (empty or built) is drawn from it, as before decision 55. **Each reserve is
>   double what it was** (`TerritoryIncomeSystem.asset`: `supplyNodeReserve`,
>   `ironNodeReserve`, `veilstoneNodeReserve`; purity scales it by the
>   `pure/normal/poorReserveMultiplier` fields). Each node shows its remaining bar.
> - **A spent node collapses with its extractor** (Veilstone Mine, Runai Sanctuary).
>   **The Gatherer's Hut line (Guild / Work Camp / Trading Post) stays standing as Depleted**
>   (`DepletedHutTag`): it works no node, pays nothing, no longer locks its territory and
>   takes no Feraldis crew, but keeps its level.
> - **A spent iron Mine stays standing as Depleted too** ([decision 59](Unification_Decisions_2026-10-03.md),
>   2026-11-15, `DepletedMine`): it works no node and no longer locks its territory, but it
>   still pays `depletedMineShare` (`TerritoryIncomeSystem.asset`) of the rate it earned on
>   the node — its level, the node's purity, the Mine research and its crew — drawn from no
>   reserve. A Mine that still reaches another live iron node works that one instead. The
>   holder is told when an iron node in their ground runs low (`lowIronNodeWarnShare`) and,
>   when one runs dry, how many are left.
> - **No grace window and no node held by trade**: the Trading Outpost stays retired
>   (decision 55 b), with Trade Charters, Trade Ledgers and Merchant Houses. Node placement
>   keeps no side room for posts.
> - **Purity (§ 11.2) scales both what a node pays and how much it holds.**
>
> *Everything below in this section is history. Where it disagrees with this block, this
> block wins — in particular every Trading Outpost, grace window and "held by trade" rule.*

> **Revised again 2026-11-10 — the five-minute window (decision 50).** A node that runs dry
> with **no** Trading Outpost beside it no longer collapses at once: its extractor collapses and
> the node stays alive for `depletedGraceSeconds`, accepting posts (never an extractor). A post
> finished in that window holds it like any node held by trade; when the window ends it
> collapses, unless a post is still rising beside it, which it waits for. Every post costs
> the same (the per-node price ramp is gone).

**Revised 2026-11-10 — trade holds the last unit (decision 45).** Developer: "if a node
depletes with no trader posts next to it, it disappears. if it has trade posts near it, it
stops at 1 resource left (this makes sure that there is never waste)."

- **A node with a Trading Outpost beside it is never spent.** Extraction stops when one
  unit is left. The node stays on the map and every post beside it keeps paying its trickle
  (the trickle never draws from the node). The extractor that worked it **collapses** at
  that moment, because it can never pay again.
- **A node with no post beside it** collapses at zero, with the extractor on it, as below.
- **A held node whose last post falls collapses at once.**
- **Posts may still be built beside a held node.** That is what keeps it worth holding.
- **The Gatherer's Hut exception below is withdrawn.** The Guild surveys it protected are
  gone (decision 43), so a hut on a spent supply node pays nothing; it collapses like every
  other extractor. `DepletedHutTag` is retired.
- **There is no Stop Extracting toggle** (Veilstone_Economy.md § 3.5 is withdrawn): the
  rule above saves the node for trade on its own.

**Revised 2026-10-18 — finite nodes, no lifetime, collapse.** Developer:
"remove the time constraint. Nodes collapse after fully extracted. Each has a
finite amount of resources."

- **There is no node lifetime any more.** The line that capped every
  reserve to nothing at `nodeLifetimeMinutes` is removed (the field goes
  from `TerritoryIncomeSystem.asset`), and so is everything below that
  refers to it — "spent by minute 30/60", the lifetime cap on veilstone, the
  cap on the curse's refill. A node empties **only by what is drawn from
  it**.
- **Every node holds a finite amount** — supply, iron and veilstone alike —
  set by its kind and purity (the reserve sizes and purity multipliers on
  `TerritoryIncomeSystem.asset`, as before). Every unit a slot pays, empty or
  built, at its purity, is drawn from it; better extraction draws faster.
  What does **not** draw from a node: the Alanthor **Trading Outpost** (trade
  is not mining, Veilstone_Economy.md § 3.1) and the Runai **Sanctuary**.
- **A fully extracted node collapses.** On the tick its reserve reaches
  zero the node is removed from the map, and **every building working it
  collapses with it**: the extractor on it (Gatherer's Hut, Mine, Veilstone
  Mine, Sanctuary) and, for a veilstone outcrop, the Trading Outposts on its
  side slots. Collapse is destruction (Health 0), with no refund. The
  territory loses the lock those buildings gave (§ 3) and keeps any other.
  There is no Depleted state left to refill, trade at or build on.
- **Except the Gatherer's Hut (2026-10-19).** Developer: "depleted guilds
  should not get destroyed - it renders late game armies practically
  impossible." The Guild surveys (Veilstone_Economy.md § 5.1) pay every
  Guild iron / veilstone / veilsteel drawn from no node — the late-game
  Alanthor income that pays for veilstone and veilsteel armies — so a Guild
  destroyed with its supply node took that income with it. When a **supply**
  node collapses, the Gatherer's Hut on it (Guild / Work Camp / Trading Post
  — one entity, every culture) **stays standing, Depleted**: it pays no
  supplies (its slot is gone with the node, empty-slot trickle included),
  keeps its level, its surveys and its research, still HOLDS the ground like
  any building but no longer LOCKS it (it is not on a node), takes no
  Feraldis crew, and is shown as "(Depleted)". No node ever reappears under
  it (nodes are dealt once, at match start). **Mines, Veilstone Mines,
  Sanctuaries and Trading Outposts still collapse** with their node: none of
  them earns anything that is not drawn from it. (`DepletedHutTag`,
  `NodeCollapse`.)
- **Every node shows what is left**: a bar and a number over the node, in
  the node's own resource, wherever the player can see the node (fog of war
  applies). Presentation only; the reserve is the simulation's.
- **A node pays its full rate until it is empty** (supply and iron as
  veilstone always did). The old "yield falls with the reserve" curve is
  removed with the yield floor: a rate proportional to what is left decays
  geometrically and never reaches zero, so nothing could ever collapse. A
  node's life is therefore its reserve over what is drawn from it.
- The curse taking an outcrop no longer refills it.

*The text below is the 2026-10-07/09 history; where it disagrees with the
block above, the block above wins.*

Developer: "Why does the economy stop mattering? Add decay to the nodes."
In the 8-player batch every faction reached the population cap by about
minute 40 and the resource cap soon after: income kept rising on research,
Fortress levels and breadth while there was nothing left to buy, so losing
an army cost nothing. Iron nodes only thinned to a permanent floor, and
supply nodes never thinned at all.

- **Every supply and iron node has a reserve**, and every unit a slot pays
  (empty or built, at its purity) is drawn from it. Veilstone keeps its own
  rule (fast and finite, Veilstone_Economy.md).
- **Yield falls with the reserve and stops when it is gone** -- a worked node
  runs dry. The late game is then paid for by taking fresh ground, not by
  sitting on old ground.
- **Purity sets the reserve as well as the yield** (developer: "Pure supply
  must have higher yield and last longer than poor ones"). A Pure node holds
  much more than a Normal one -- more than its higher yield draws -- and a Poor
  node holds less, so Pure pays more AND lasts longer, Poor pays less and
  runs out first.
- **Better extraction drains faster** (developer: "higher tech buildings
  means you drain the nodes faster"). Everything that raises what a slot
  pulls out of the ground is taken from the reserve: the extractor's level
  and the Mine research.
- The reserve sizes, the per-purity reserve multipliers and the yield floor
  are on `TerritoryIncomeSystem.asset` (a floor above zero brings back a
  permanent trickle).

**Revised 2026-10-09: nodes are spent by minute 60.** Developer: "increase the resource timers to exhaust at 60 minutes instead of 30" (`nodeLifetimeMinutes` on `TerritoryIncomeSystem.asset`). The text below keeps its original wording; read its "minute 30" as the node lifetime.

**Every node is spent by minute 30 (2026-10-08).** Developer: "Late game
comes at 30 minutes; from there onward players are expected to start
falling. Adjust all nodes to be spent by minute 30."

- **A node has a lifetime as well as a reserve.** Besides what extraction
  draws, a node's reserve is capped by a line that falls from its full
  reserve at the start of the match to nothing at `nodeLifetimeMinutes`
  (`TerritoryIncomeSystem.asset`) of **simulated match time** — the
  lockstep clock, so every peer caps the same nodes on the same tick. Its
  yield follows what is left as before, so every node's pay — supply, iron
  and veilstone, empty or built — falls to nothing by then. Heavy
  extraction empties a node sooner; a Poor node, with the smallest reserve,
  first; an untouched node simply fades out on the line.
- **An empty slot on a spent node pays nothing** either; with the yield
  floor at zero there is no permanent trickle.
- **Veilstone keeps its own shape**: an outcrop pays its full rate while
  anything is left, so under the line it pays at the rate the line falls,
  and it is Depleted when the line reaches zero. **The curse's refill of an
  outcrop is capped by the same line** (Veilstone_Economy.md §2), so after
  minute 30 the curse taking an outcrop cannot resurrect its income. A
  Depleted outcrop still hosts its Trading Outposts — late veilstone is
  trade.
- **What pays after minute 30** is what draws on no node: the Fortress's
  own income (raised by its level), the Vault, trade, **territory claims**
  (a flat rate per held territory once its holder has aged up) and the
  Alanthor **Guild surveys** (Veilstone_Economy.md §5).
- **The Fortress level no longer scales slots.** It used to multiply
  everything its territory paid — Mines included — which made iron soar in
  the middle of the match (developer: "reduce the upgrade power"). It now
  multiplies only that Fortress's own supplies income, and the surveys no
  longer multiply the Mines (they pay the Guilds instead).


### 11.4 Sanctums (2026-10-18)

Developer: "Holding one grants religion points and -10% sect power cooldown +
some veilsteel trickle. Holding all starts a 10 minute countdown to victory."

**What a held Sanctum pays its holder** (each one, so they stack):

- **1 Religion Point a minute**, straight to the balance (unchanged).
- **Sect powers recharge 10 % faster** — every sect power's cooldown
  ([Sects.md](Sects.md), [Religion.md](Religion.md)) is cut by 10 % per
  Sanctum held, multiplicatively on what is left of the cooldown when the
  power is cast. The total cut is capped (`maxCooldownCut`). A power already
  cooling keeps the cooldown it started with.
- **A veilsteel trickle** to the bank. This is a deliberate source of
  veilsteel that nobody forges, like the Guild surveys
  (Veilstone_Economy.md § 1, § 5).

The RP interval, the cooldown cut per Sanctum, its cap and the veilsteel rate
are config values on `SanctumSystem.asset` beside `SanctumSystem.cs`; none of
those numbers belong in this doc.

**Dominion — the Sanctum victory** (the second exception to elimination,
§ 7):

- When one faction, or one team (allies' Sanctums count together,
  [Teams.md](Teams.md)), holds **every** Sanctum territory on the map at
  the same moment, a **10-minute countdown** starts on the lockstep clock
  (`dominionSeconds` on `SanctumSystem.asset`).
- **Every player sees it (2026-10-19).** While the countdown runs, a timer
  beside the match clock (top centre) shows who will win and the time left —
  "Your dominion: 07:32" in the allied tint for the holder's side, "Blue —
  Sanctum dominion 07:32" in the hostile tint for everyone it would eliminate,
  neutral for spectators and replays. It disappears when the countdown is
  cancelled. The Shardroot ascension's timer shares the clock row (the two
  sit either side of the clock when both run).
- **Warnings (2026-10-19):** every player gets a notice when the countdown
  starts, then each time the time left crosses a multiple of
  `countdownWarningSeconds` (every 2.5 minutes: 7:30, 5:00, 2:30 of a
  10-minute countdown), and at the final marks in `countdownFinalWarnings`
  (1:00, 0:30). The holder's side reads "Hold every Sanctum for 7:30 more to
  win"; the others "Blue's Sanctum dominion: 7:30 remaining — take a Sanctum
  to stop it". Each warning pings the Sanctums on the minimap. A cancel tells
  everyone the dominion is broken.
- The timer and the schedule run on sim time from the countdown's ECS state,
  so spectators, replays and loaded saves show exactly what the sim holds.
- If the holder loses **any** Sanctum before it ends (to a player or to the
  curse, which can hold Sanctums but never wins), the countdown is
  **cancelled**. Taking them all again starts a fresh 10 minutes.
- When it ends with every Sanctum still held, that faction or team wins.
- A map with a single Sanctum is allowed: holding it starts the countdown
  (developer, 2026-10-18 — "keep as is"). Every map still has at least one
  (§ 11).
- "Held" means **claimed** (§ 2): a claim in progress is not held.

**Sanctums follow their own claim rule (2026-10-18, rewritten 2026-10-19).**
Developer: "Sanctum territories can be claimed without being connected to the
other territories and don't need to be built upon to stay claimed." Then: "A
sanctum can be claimed by standing at least 30 units on it (without contest)
for 20 seconds."

- **Standing claim, not the meter.** A Sanctum is claimed — or taken from
  its holder — by one side standing at least `sanctumClaimUnits` **military
  units** (a head count, not population; workers, scouts, caravans, escorts,
  summons and units under Friendly Fire never count) in it, **uncontested**
  (no hostile unit in it), for `sanctumClaimSeconds` **without a break**.
  Both values are on `TerritoryOwnership.asset`. Falling under the count, a
  hostile arriving, or cursed ground in it resets the clock to zero. The
  territory meter shows the progress (filling for free ground, emptying on a
  held one); when it completes, the Sanctum is the claimant's at once, the
  old holder's buildings in it collapse (§ 3), and both are told.
- A holder that has LOCKED the Sanctum (§ 3, a node building or Fortress in
  it) cannot have it taken until the lock is gone.

- **No connection needed.** A Sanctum can be claimed wherever it lies; it
  does not have to border Fortress-connected ground (the § 10 rule). The
  age-up gate still applies — claims open at age-up for Sanctums too.
- **It holds itself.** A claimed Sanctum never decays while it stands empty
  (§ 2.2's decay needs "no finished building"; a Sanctum counts as held
  without one), and being cut off from every Fortress does not wear down
  anything in it. It is lost only to another side's standing claim (above).
- It is not a stepping stone: a Sanctum that is not itself connected passes
  no connection on to its neighbours.
