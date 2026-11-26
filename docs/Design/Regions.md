# Regions

> **Doc version: 2026-08-27 — THIRD PASS. This supersedes the whole of the
> second pass.** The map model is now Nature ring + Territories, and a territory
> is claimed by BUILDING something in it rather than by dominating it on the
> influence map. Sections marked **(INCOMPLETE)** are waiting on the rest of the
> user's direction and must not be implemented from guesswork.
>
> Marked **(new — not yet in code)** throughout. §7 is the exception:
> it describes shipped rendering that survives the redesign.
>
> **Numbers (2026-10-03).** Entity values — prices, income rates, footprints,
> train times — were stripped from this doc; they live on the SOs under
> `Assets/GameData/TechTree/` (readable in the generated calculator
> `tools/calculator/TechTree.html`). What stays are map-structure numbers,
> node quotas, the resource-domain exchange rates (§4, the pricing RULE the SO
> prices were built from) and historical measurements quoted as reasons.

---

## 1. Map structure

A map is **512 x 512 m** and has exactly two kinds of ground.
The authored reference map is **6 players, ~25 territories** (§5).

### Region kinds (2026-09-01 — SUPERSEDES the Nature ring and round nature stands)

**Every feature of the map is a region.** Forests, water, mountains and blocking
scenery are not things placed *inside* regions — they ARE regions, seeded the
same way and drawn the same way, distinguished only by a **kind** tag:

| Kind | Claimable | Passable | The environment is generated to match |
|---|---|---|---|
| **Normal** | yes | yes | randomized resource nodes |
| **PlayerStart** | yes | yes | a richer node set — the opening economy |
| ~~**Forest**~~ | **no** | **no** | ~~trees planted solid to the region SHAPE — an obstacle territory that is wooded (2026-10-06; was claimable and passable)~~ **Superseded 2026-10-16, see below** — kept only so older maps load |
| **Water** | no | no | terrain excavated to the region shape |
| **Mountain** | no | no | terrain raised, then a noise / erosion pass; trees scattered sparsely on its lower slopes (2026-10-06) |
| **Obstacle** | no | no | nothing generated; it simply blocks |

**Forests are not territories (2026-10-16).** A forest is a patch of trees on
walkable ground, sitting *inside* a territory or *across* the border between
two. It is impassable and unclaimable (nothing walks or builds there), but it
is never a region: it has no outline in the region list, does not change any
territory's outline, and is not counted, owned or named. On the map it is
terrain trees plus NoWalk paint (MapGenKit). New maps do not use the Forest
region kind; the first is [Fiendstone Pass](Maps/Fiendstone_Pass.md).

**The authoring direction is inverted.** Claimability and passability used to be
INFERRED from terrain height — `RegionMap.IsClaimable` read the heightmap and
called anything below `WaterHeight` water and anything above `MountainHeight`
mountain. Now the author states the intent by tagging a region, and the terrain
is generated from it. Height stays the fallback for a region with no kind set,
so existing maps keep working.

This replaces two earlier models:

- the **Nature ring** — a band around the map edge, described below as the way a
  map got a soft border. A ring is now just regions tagged Water or Mountain
  along the edge, with no special case in the code.
- **round nature stands** — `NatureRegionMarker` with a `Radius`, which
  [Territory_And_Nature.md §8](Territory_And_Nature.md) called the first pass
  with non-circular regions explicitly out of scope. Region shapes are authored
  polygons now, so a forest can be the shape of the forest instead of a pile of
  overlapping discs.

### The Nature ring (superseded — kept for the fog rule)

A band of **Nature** around the whole map edge. It exists to give the map a
smooth, natural-looking border instead of a hard rectangular cut.

| Property | Value |
|---|---|
| Walkable | **No** |
| Claimable | **No** |
| Takes culture look | **No** |
| Takes curse look | **No** |
| Fog | **Unexplored at match start, like all water and mountains (2026-11-05)**; a unit's sight explores it as it would any ground |

**Water and mountains never start explored, anywhere (2026-11-05).** Only the
walkable and forested ground of your own home territory does. Starting them explored
left detached patches of explored ground and graphical artifacts, and on a narrow map
it gave away most of its water and mountains.

### Territories

Everything inside the ring is divided into **Territories** — the claimable
regions, each with a border.

Inside and between territories there are two kinds of impassable terrain, and
they are NOT the same thing:

| | Impassable | Claimable | Takes culture look | Produces |
|---|---|---|---|---|
| **Mountains / cliffs** | Yes | **No** | **No** | nothing |
| **Forests** | Yes | **Yes** (with their territory) | **Yes** | **Supplies** |

Mountains and cliffs are pure structure — scenery that divides territories and
belongs to nobody, ever. Forests are the opposite: impassable, but they are part
of their territory. Claim the territory and its forests take on your culture's
decorations and start producing supplies.

### Where a border IS (2026-09-11)

A RegionSeedMarker authors a territory two ways, and the two must not be mixed
up when reading a map:

- **An authored outline** (the marker's `Shape` polygon, drawn in the scene
  view and snapped to the 2 m build grid) **is the border.** Nothing displaces
  it.
- **A marker with no outline** is a Voronoi cell around its seed, with a Perlin
  warp so the edge reads as ground rather than as geometry.

**On a map where every region has an outline, the outlines are the whole
partition.** Ground inside no outline is no region: a sliver a few metres wide
between two neighbours whose polylines do not quite meet heals to the nearer
outline, and anything wider — a map corner the author left out on purpose — is
unclaimable and draws no border. The warped Voronoi is used only on maps that
are partly or wholly unauthored, and then only for the unauthored regions.

Every view of the borders — the ribbon on the ground, the terrain overlay, the
minimap lattice and the lobby thumbnail — draws this one partition and nothing
else. (Before this date the raster views also painted the seeds' Voronoi
bisectors *over* the outlines, so the three disagreed on Hollow Table; and the
partition survived from one match into the next, so a second map could show the
first map's borders.) The thumbnail is a bake; the editor re-bakes it on scene
save whenever the markers have changed since the last bake.

### Mountains are a third as high (2026-10-19)

On **every** map a mountain rises a third as high over the ground around it as
it did, with the same ruggedness: the old profile (base, dome, ridge noise) is
kept whole and its relief scaled, `ground + (old - ground) / 3`. Low mountains
no longer wall a map by height or slope, so **NoWalk paint is what makes a
mountain impassable** on every map, and claimability stays what it already
was at runtime — the region's kind / authored outline, never the height. The
4 m / 24 m height test below is only the fallback for a map with no region
kinds.

- Layout maps (Fiendstone Pass, Yiel Lymwérra, Moatwatch, Highfold, Broken
  Oath, Trine Hollow): the model is in `tools/maps/layoutkit.py` (and the two
  older `layout.py`); mountains are in `nowalk.png` and in no outline.
- Veilmarch (`MapBuilderVeilmarchGrand`) and the builder
  `MapBuilderRiverlands`: they build the scaled height and paint NoWalk on the
  ground the ORIGINAL profile made impassable (above 24 m or steeper than the
  walk limit), after any NoWalk clean. Their placement checks still read the
  original profile, so no marker moved.
- Hand-sculpted scenes (Sundered Crown, Hollow Table, Twin Spans, and the
  shipped 704 m Sundered Reach — the Riverlands builder makes a different,
  older 512 m map and must not be run over it): `Waning Border > Maps >
  Flatten Mountains To Third (Open Scene)` (`MapMountainFlattener`) finds the
  originally impassable masses that reach 24 m, lowers them the same way and
  paints them NoWalk. Run once per map.
- Do **not** run `Clear NoWalk Patches: Veilmarch` after the rebuild — it
  strips every NoWalk texel, mountains included.

---

## 2. Claiming a territory

> **SUPERSEDED 2026-09-29 by [Territory_Claims.md](Territory_Claims.md).**
> Territory is now claimed by standing military units on it (an ownership
> meter), not by building a Hall; the Hall is removed. Kept for history.
>
> **The Hall is deleted (2026-10-03):** the capital is the Shelter, which
> becomes the Fortress at age-up ([Territory_Claims.md](Territory_Claims.md) §4).

**Claiming is an ACTION, not a threshold.** This reverses the second pass, which
had a territory flip to whoever dominated it on the influence map.

**You claim a territory by building a HALL in it. One rule, every culture**
(2026-08-28). The per-culture claim structures — an Alanthor fortification, a
Runai trade post, a Feraldis totem — are retired: they were three names for one
mechanic, they arrived only at age-up, and they made "can I build here" a
question with a different answer per culture.

A Hall is the ONLY building that may be raised on ground you do not hold.
Everything else, towers included, goes inside territory that is already yours.

**A Hall was expensive on purpose** (its price was on the Hall SO, split
across supplies and iron from 2026-08-31, see §3). Taking ground was the
largest single purchase in the game, because it was the only purchase that grew
the economy.

**One Hall per territory.** A second claims nothing, so there is no reason to
build it. This replaces the old flat six-per-faction cap: the limit on how wide
you spread is how much ground you can hold, not a number.

**Claiming starts in Age 0.** The Hall is an Age 0 building, so expansion is
open from the first minute — this supersedes the earlier "no claiming before
age-up", which existed only because every claim structure was Age 1. (Confirmed
2026-09-26: "Age 0 holds only the start region" means you START with only it
and every non-Hall building stays inside held ground; it does not forbid an
Age 0 Hall. The adjacency rule below is what keeps that first claim local.)

### No territory hopping (2026-09-26, extended 2026-09-27)

Expansion grows outward from the ground you hold; it does not hop across the
map. Three rules, all enforced by the placement ghost AND re-checked by the
command executor at the tick the order runs (so the AI, multiplayer peers and
a stale click all obey them):

- **Adjacency.** A Hall may be placed only in a Natural territory that **shares
  a border** with a territory the faction already **holds** (a finished claim —
  a Hall still under construction holds nothing, so it cannot be the stepping
  stone for the next one). "Shares a border" is the one adjacency the whole
  game uses, `RegionMap.AreAdjacent`: the partition itself, rasterised once per
  map, so an authored outline neighbours exactly the outlines it touches, and
  two territories separated by a Mountain or Water region are NOT neighbours.
  The curse's conquest (§3) uses the same graph.
- **The worker has to be there — inside the territory.** A Hall can be placed
  only while one of the faction's workers stands within **30 m** of the site
  (`hallWorkerRange` in `GameSystems/World/Regions/TerritoryOwnership.asset`)
  **and inside the territory the Hall would claim** (the region the site is
  in, `RegionMap.RegionAt` — 2026-09-27). A worker across the border on the
  faction's own ground is in range but is not on the ground it is claiming, so
  it does not count. For the player the order names the nearest selected
  worker that meets both conditions (else the nearest selected worker, so the
  refusal names the rule); the executor refuses the claim if that worker is
  missing, dead, not yours, not a worker, out of range, or outside the
  territory at execution. The AI walks a worker to a stand point beside the
  footprint that lies inside the territory (trying bearings around the site,
  the site itself as the last resort) and places once it has arrived. A claim
  is made on the ground, not dropped from the home base or reached over the
  border.
- **Each Hall costs more than the last.** The Hall's price escalates with the
  Halls the faction already has:

  `price = base Hall cost × (1 + step × N)`

  where **N** is the faction's live **and under-construction** Halls, **not
  counting the starting Fortress**, and **step** is `hallCostStep` in
  `TerritoryOwnership.asset`. Each resource is rounded to the nearest
  whole unit. An under-construction Hall counts, so queuing several claims at
  once does not dodge the step; a Hall that is destroyed stops counting, so
  losing ground makes re-claiming it cheaper again. The price is computed from
  simulation state at the tick the order executes (every lockstep peer counts
  the same N), and the Hall **remembers what it was charged**: any refund
  (self-destruct, an AI rolling back an orphan foundation) pays back from that
  price, never from what the next Hall would cost. The build button's tooltip,
  the placement click's affordability check and the AI's savings target all
  show the same escalated number (`BuildCosts.For`).
  *Why:* adjacency alone let a faction chain cheap claims across every free
  region in reach; the step makes each further territory a bigger decision
  than the last, so a wide empire is something paid for, not a default.

A refused placement always says which rule it broke — not your territory,
held by another player or the curse, one Hall per territory, not adjacent,
worker too far / worker outside the territory / no worker selected, terrain,
overlap — instead of a generic "invalid placement". (Not enough resources is
the ordinary affordability notice, at the escalated price.)

**What this still does not cover:** a faction that has lost every territory
holds nothing to be adjacent to, so it cannot claim again. **Decided
2026-10-08: a landless faction is eliminated** after a short grace —
[Territory_Claims.md § 7](Territory_Claims.md). There is no re-founding.

### Losing and taking

- **A claim decays back to Natural when its structure dies.** Not instantly
  transferred, not held forever: the territory returns to unowned and is open to
  anyone. Killing the structure does not hand the ground to the killer, it
  un-paints it.
- **You cannot claim over a live claim.** The existing structure must be
  destroyed first. So taking ground is always two acts — break, then build — and
  there is a window in between where the territory belongs to nobody and either
  side can take it.

Together these make territory a *maintained* thing rather than a scoreboard: a
front line is a row of structures somebody has to keep alive.

---

## 3. The curse is a PLAYER (2026-08-31 — THIRD MODEL, supersedes the wave-claim model below)

> **SUPERSEDED 2026-09-29 by [Territory_Claims.md](Territory_Claims.md) §6.**
> No pure nodes: the curse claims by the same meter (double weight), builds
> destructible nodes on any resource node, and those nodes lock its ground.
> The "not a full player" scope rule still stands.
>
> **The Hall is deleted (2026-10-03):** the capital is the Shelter, which
> becomes the Fortress at age-up ([Territory_Claims.md](Territory_Claims.md) §4).

**The curse expands exactly the way a player does: it takes whole territories,
instantly, by the same ownership rules.** No influence, no gradient, no
creep-front — a territory is curse-held or it is not.

**The curse is NOT a full player.** It has no economy, no tech, no build
orders, no AI brain. It does exactly two things: it takes territory (the
expansion rule below) and it spawns armies that attack players. Do not give
it any other player system.

**The capital (2026-08-31, renamed 2026-10-03, see Age_0.md):** every
player's STARTING building is the capital, id `Fortress` — shown as the
**Shelter** in Age 0, it becomes the **Fortress** automatically at age-up. It
claims its home territory (mechanically it carries `HallTag`, the old Hall's
claim). The buildable Hall this section describes is deleted.

**Hall price split across supplies and iron (2026-08-31, batch 8):**
supplies were both the army's fuel and the claim's price, so the two
engines fought over one resource while iron sat idle. Splitting
the price across both let a faction save a claim pot and rebuild its army
at the same time — expansion pace and army size stop trading off
one-for-one.

- **The curse starts from PURE NODES.** A pure node is authored map data,
  INDESTRUCTIBLE, and is the curse's version of a Hall: the territory holding
  it is curse-owned from the first tick. Pure nodes are the verb-victory
  objectives (purify / pacify / destroy per culture) and the Shardroot host —
  they are interacted with, never razed. ~~Veilmarch carries exactly ONE pure
  node, in the centre territory.~~ **Superseded (2026-09-24,
  Curse_And_Shardroot.md §2.1 "N = 1 is a bug"):** a map authors N ≥ 2 pure
  nodes — every well is one, Veilmarch has five (The Scar + the four far
  corners) — and the Shardroot host is ONE of the N, picked from the seed.
- **Expansion rule: the curse conquers a RANDOM ADJACENT territory when that
  territory (a) contains no Hall and (b) contains at least one veilstone
  node.** Adjacent means sharing a border — the same `RegionMap.AreAdjacent`
  graph the Hall adjacency rule (§2) uses (until 2026-09-26 the curse walked
  the seed-to-seed segment instead, which disagreed with authored outlines). The
  conquest is instant, like a player's claim. Ground without veilstone does
  not interest it; ground a player holds (a live Hall) is safe from
  conquest — the curse fights players with waves, not paperwork.
- **A conquered territory gets a destroyable curse anchor** (a well). Killing
  the anchor reverts the territory to Natural instantly — the same
  claim-decays-on-structure-death rule players live by. Only pure nodes are
  beyond destruction.
- **Curse-held veilstone territories PRODUCE WAVES that attack players** —
  the more ground it holds, the more fronts it opens. Waves target the
  nearest player holdings; killing a wave does not free ground, killing the
  anchor does.

This keeps the map an active opponent with completely legible rules: you can
read on the territory map exactly what the curse holds, what it can take next
(hall-less veilstone ground adjacent to it), and what to kill to push it back.

### Veilstone placement rules (2026-08-31)

- **Every starter territory MUST have a veilstone outcropping.** Supersedes
  Veilmarch's centre-ring exclusivity and the older "homes have no veilstone"
  authoring.
- **50% of ALL territories carry veilstone.** Veilstone is both the army
  economy and the curse's food: the same ground that makes a territory worth
  taking makes it conquerable by the curse if left hall-less. Authored
  markers are honoured first; the runtime coverage pass fills the shortfall
  deterministically (same contract as veilsteel's).

## 3b. Territory visuals (2026-08-31 — INFLUENCE MAPS ARE REMOVED)

**There are no influence maps.** Territories have fixed shapes; ownership is
the only variable. Border colours and ground textures follow OWNERSHIP, and
they change when ownership changes — an event, not a per-frame computation.
**NO per-frame territory/influence compute anywhere**: the border ribbon, the
minimap tint, and the culture ground mask are all rebuilt once per ownership
change and then static. (Measured motivation, 2026-08-31 session: the
per-frame influence border tracer alone logged 325 frame spikes in ten
minutes.) The per-frame influence simulation (PlayerInfluenceMap growth,
coverage sampling, hut "covered ground" preference) is retired with it.

---

## 4. Economy (Alanthor) — the territory turn

> **The Hall is deleted (2026-10-03):** the capital is the Shelter, which
> becomes the Fortress at age-up ([Territory_Claims.md](Territory_Claims.md) §4). Read "Hall"
> below as history. The Alanthor Smelter is removed and veilsteel deposits are
> gone ([Veilstone_Economy.md](Veilstone_Economy.md)).

Territory, not workers, is the engine.

### Resource domains (2026-08-28, rev. 2)

**Each resource owns a domain, not a tier.** Iron spans two of them, so the
domains are connected rather than separate games.

| Domain | Pays with | Covers |
|---|---|---|
| **Infrastructure** | Supplies + Iron | Buildings, building upgrades, early tech, the entry units |
| **The army** | Veilstone + Iron | Every soldier above the entry line, mid tech |
| **The end of the tree** | Veilsteel + Veilstone | Late tech only |

**Why.** Measured over a 29-minute four-AI match: supplies were consumed to
zero by every faction (banks of 2, 72, 140, 347) while veilstone climbed to
1,129-10,076 and veilsteel to 357-2,097. Soldiers were priced in supplies, so
armies died around minute 8 and never rebuilt, and 7,000 units of ore per
faction bought nothing. Three of four AIs finished with no army; the winner had
two soldiers and won by outliving the others rather than by fighting.

The domains match demand to supply: the resource that is always spent buys the
thing you always build, and the resource that piles up buys the thing you
continuously lose.

**Tiers come from the prerequisite graph, not from names.** Depth 0 is early,
depth 1 mid, depth 2+ late. The weapon ladder falls out
of it exactly: Stone -> Iron -> Veilstone -> ShardInfused.

**Entry units stay on supplies.** Spearman, Archer, Scout, Worker and Litharch
keep their supply price. Veilstone in the first two minutes ranges 55-165
across factions - a 3x spread on map draw alone - so gating every soldier on it
from minute zero would decide the opening by luck and make the early game
quieter, which is the opposite of the intent. From the second tier up, the army
runs on veilstone.

**Exchange rates come from observed abundance**: veilstone is plentiful so it
costs MORE per unit of value (1.5x supplies); veilsteel is scarce so it costs
LESS (a quarter). Resulting demand share: Supplies 36%, Veilstone 41%, Iron
20%, Veilsteel 3% - against 61/12/25/3 before.

These two rates — **1 veilsteel = 4 supply-value, 1 supply-value = 1.5
veilstone** — are kept on purpose: they are the pricing RULE the SO prices
were built from, not a price (Unification decision 37 converts Fervored
Masses' veilsteel to veilstone with them). The prices themselves are on the
SOs.

**Army prices are sized to the population ceiling** (2026-08-29). The cap
should be something every player reaches inside twenty minutes. Against
measured income over that span, and after paying for workers and housing,
that leaves a per-soldier budget — and military costs were cut to fit it.
The resulting prices are on the unit SOs.

Three things had to move together, because each alone is a hard ceiling:
the PRICE (above), the AI's `SustainArmyCap` (it was an order of magnitude
below the population cap, so the AI stopped wanting soldiers long before it
ran out of money), and `PopulationHeadroomFloor` (too low, housing trailed
production and stalled every trainer while a hut went up). Both are AI config
values in `Assets/GameSystems/AI/`.

**Watch**: supplies are now a pure infrastructure currency. Buildings are
bought once where soldiers are lost continuously, so if supplies start piling
up unspent, the answer is more continuous building demand (depletion already
pushes that way), not moving soldiers back onto them.

Everything below is authored **per minute**, because that is the unit the player
is shown (see *Reading a territory* at the end of this section).

> **Where the rates are (2026-10-03).** Each extractor pays its slot through
> the `slotIncomePerMinute` ladder on its SO (`GatherersHut.asset`,
> `Mine.asset`, `VeilstoneMine.asset` and the culture level SOs); the
> capital's income is on its own SO; the empty-slot rate, the node reserve and
> the depletion floor are constants in `TerritoryIncomeSystem`. The current
> model is [Territory_Claims.md](Territory_Claims.md) and
> [Veilstone_Economy.md](Veilstone_Economy.md); the bullets below are this
> pass's reasoning, with their numbers removed.

- **DEVELOPMENT IS THE ECONOMY, NOT AREA (2026-09-08 — supersedes the
  flat per-node base below it).** Ground pays for what you have BUILT on it:

  | | pays |
  |---|---|
  | Supply slot, empty | little or nothing |
  | Supply slot with a Gatherer's Hut | the hut's slot-income ladder, rising with each level |
  | Bare ground | a small base, raised by the level of the territory's *least developed* slot |
  | The territory's Hall level | multiplied everything the territory earned *(the Hall is deleted)* |

  Three rules, one intent: **one deeply developed territory should beat a wide
  shallow empire.** A slot pays nothing until something stands on it, so
  claiming ground you will not build on earns nothing; the base follows the
  WEAKEST slot, so a territory pays its floor until every slot is raised; and
  the Hall multiplies the whole territory, so the last thing you should do
  with a windfall is claim a fifth region instead of levelling the Hall you
  have.

  The old model paid **a flat rate per supply node whether or not anything stood on
  it**, which made the optimal opening "claim everything, develop nothing" and
  ended matches with everyone holding wide, shallow empires and no reason to
  invest in any of them.

  Freshly claimed ground is never worth literally nothing: the base keeps a
  floor.

  A Fortress carries `HallTag`, so a capital scales its home territory exactly
  as an expansion Hall scales its own.
- **A territory containing a resource node produces a trickle of that
  resource** whether or not anything is built on it (2026-08-30: the ore
  trickle was doubled — armies were being trained but not replaced fast
  enough to fight with, and the ore economy was the bottleneck). Holding the
  ground is what pays; the node is the reason the ground is worth holding.
  (Nodes never run out since decision 55; the reserve this used to drain is gone.)
- **Every resource has its OWN extraction building, and it stands ON the node.**
  One per node — the node count is what limits how many a territory supports,
  which is the whole reason nodes replaced area-based caps.

  | Resource | Building | Node |
  |---|---|---|
  | Supplies | Gatherer's Hut | Supply site |
  | Iron | Mine | Iron deposit |
  | Veilstone | **Veilstone Mine** | Veilstone outcropping |

  Before this, one generic Mine counted toward *any* node nearby, so a
  single building extracted all three ores and there was no decision about
  what to invest in. Veilsteel had no building at all.

- **An extraction building pays more with each level** (its SO's slot-income
  ladder). All of them are upgradeable; the level prices are on the level SOs.

- **Extractors are built from the node, not from the build menu**
  (2026-11-13; replaces the "one Mine button" of 2026-09-29). With a Worker
  selected, pointing at a free resource node the player has explored raises a
  button over it: the Gatherer's Hut line on a supply spot, the Mine on an iron
  deposit, the Veilstone Mine (the Runai Sanctuary) on a veilstone outcropping.
  One click places that building on the node and sends the selected Workers to
  it (Shift appends to their build queue) — there is no ghost to aim. The
  button is greyed, with the reason in its tooltip, when the placement would be
  refused (not your ground, cannot afford it, something in the way). The
  Gatherer's Hut and the Mine are **not in the build palette**, which is a
  square 4 x 4 again. The ids stay separate underneath; the AI and the command
  stream use them directly. Code: `ActionsPanelPrefabBinder.NodeButton.cs`,
  `WorkerCommandPanel.PlaceNow`.

- **Ore extractors were moved off a pure supply price** (2026-08-30). They were
  supply-priced, and the measured result — the moment on-node placement
  actually worked — was a straight duel with the Hall for the one currency
  everything needs: six of eight batch matches ended with ZERO expansions,
  every claim starving behind a queue of supply-priced mines. The current
  prices are on the `Mine` and `VeilstoneMine` SOs (both Age 0 buildings for
  everyone, Unification decision 15). The Gatherer's Hut stays supply-priced.

- ~~**NODES DEPLETE.**~~ *Superseded: nodes never run out ([decision 55](Unification_Decisions_2026-10-03.md)).* A fresh node holds a finite reserve; yield scales with
  what is left, down to a **floor** so a spent node still trickles rather than
  turning its territory into dead ground nobody contests (`NodeReserveUnits`
  and `DepletionFloor` in `TerritoryIncomeSystem`).

  A node is still paying at the end of a long match, but visibly poorer, and
  sooner where a building is drawing on it. Extraction draws faster than the
  bare trickle, so **upgrading is a decision to spend the seam sooner**: it
  raises income now and shortens the node's life.

  This is what stops the opening land grab from being the entire economy. A
  node that never runs down fixes income the moment the map is divided and
  removes any reason to take more ground or invest in what you hold; it also
  let banks run away (one logged AI reached 15,242 unspent veilstone).

- *(Superseded: there are no veilsteel nodes — veilsteel is made, never
  mined, [Veilstone_Economy.md](Veilstone_Economy.md).)*
  **Veilsteel is scarce: about one territory in three carries a deposit**, and
  no territory carries two. Authored markers are honoured first and only the
  shortfall is seeded, so a hand-built map keeps its composition; the seeding
  is deterministic (regions walked in index order, strided) so lockstep peers
  agree. Scarcity is what makes veilsteel ground worth taking — before this it
  was a single node on the whole map, which is an objective, not an economy.
- **A Gatherer's Hut pays its slot by its SO's income ladder, rising with each
  level** — and a hut may only be built **on a supply node**. An
  empty slot pays nothing; see the development table at the top of this
  section.

### Nodes, not patches (2026-08-28)

Iron and veilstone used to be *patches*: a scatter of thirty small deposits
around a marker. They are now **one large node per site**. A patch was a
mining-era shape — many small things so many workers had somewhere to stand —
and nothing stands on them any more. One node is also something a player can
point at, contest, and build a mine on top of.

**Supply nodes are a placement rule first** — they decide WHERE a Gatherer's
Hut can go (and since 2026-08-29 they also scale the territory's base supply
tick, above). The placement rule replaces the two crutches the hut needed
before it:

- the **per-territory hut cap** — the count is now however many supply nodes the
  territory has, which is map data rather than a magic number, and it can differ
  between a rich territory and a poor one;
- the **gather-area rule** — there is nothing to overlap, so no coverage
  percentage, no first-come-first-served split, and no reason to inspect the
  ground before placing.

### Node quotas (2026-08-29)

> Territory TYPES now generate the nodes ([Territory_Claims.md](Territory_Claims.md)
> §11). The counts below are the rule this pass set; they are map rules, not
> entity stats, so they stay.

Every territory is guaranteed a working economy, and a home is guaranteed a
bigger one:

- **Every territory carries 2 supply nodes. A home territory — one holding a
  player start — carries 4.** The count is the hut cap AND the base-tick
  multiplier, so this is the "small territory vs large start territory"
  difference made concrete: a home supports twice the huts and twice the
  base supply trickle of the ground around it.
- **Every territory carries at least one ore node** (iron, veilstone or
  veilsteel) **and never more than four.** No region is dead ground: whatever
  you take, something in it trickles. Veilsteel keeps its own scarcity rule
  (about one territory in three, never two in one).
- **Enforced twice.** The map generators author these counts and their
  validators fail the build when a region misses quota; at match load the
  node bootstraps then top up any shortfall the same way the veilsteel
  coverage pass always has — authored markers honoured first, only the
  shortfall seeded, walked deterministically so lockstep peers agree. The
  generic min-ore top-up is IRON; **veilstone has its own coverage pass**
  (§3, 2026-08-31: every home + 50% of all territories), which superseded
  Veilmarch's old "veilstone exists only in the centre ring" rule.
  Veilsteel exclusivity still survives the guarantee.
- **The AI values ground by the same numbers**: its claim scorer counts every
  node kind (supply included) when picking which region to take next, and its
  extractor pass then builds the matching building on each node it holds.


**Every marker has to be ON the terrain (2026-09-24).** Twin Spans placed
24 markers outside its own 352 m terrain, Sundered Crown 13 and Sundered
Reach 4 — almost all of them supply nodes, which are the ONLY ground a
Gatherer's Hut may stand on, so each one was an economy slot the player
could never build and a territory quietly short of its quota. A marker
pulled back in is walked toward its own region SEED, never toward the map
centre, so the correction cannot change which territory it belongs to.

**A home opens on FOUR ore nodes, and that is a ceiling as well as a
floor.** Hollow Table's two homes carried EIGHT each — double the intended
opening on the map every other map is balanced against — because the home
polygons wrapped round the centre and swallowed the neutral ground's nodes.
The shipping opening is **2 iron + 2 veilstone + 4 supply**, identical on
every map. Where a home needs more than that, it expands.

**The curse's own ground is exempt (2026-09-11).** A territory that holds an
authored well is the curse's ground (Curse_And_Shardroot.md §1); the author
decides what stands there, and the runtime top-up passes add nothing to it —
no iron, no supply nodes, no veilstone coverage. Hollow Table's single well
sits on its territory's seed at the map centre, and every quota pass seats
from the seed, so the passes were putting an iron node on the well and two
supply nodes in a ring around it. Nothing seats a node on a well's
footprint anywhere, either.

### Reading a territory

**Every Hall states what its territory yields, per minute, by resource.** A
player choosing where to expand is choosing between numbers, so the numbers have
to be visible without arithmetic: the Hall that claims the ground is where they
are shown. Nothing in the economy is allowed to be a figure the player can only
infer by watching their bank.

### One unit: the Worker

**There is one unit, the Worker, and it only
builds.** Workers are much more expensive than the units they replace.

This is the largest change in the document. Gathering as an activity no longer
exists: income comes from ground you hold and the buildings you put on it, and
the only thing a worker does is put them there. A player's economy is therefore
a map position, not a worker count.

### Implemented (2026-08-27)

| Piece | Where |
|---|---|
| Territory ownership (claim / decay / cannot-claim-over) | `World/Regions/TerritoryOwnership.cs` |
| Territory tick — supplies, hut boost, forests, iron/veilstone trickle | `Systems/World/TerritoryIncomeSystem.cs` |
| Curse escalation, re-triggered on territory tenure | `TechTree/Border/SmallNode/TerritoryCorruptionSystem.cs` |
| Worker gathering | **deleted** — 4 systems, 2 commands, the AI allocator, the input paths |

Rates were all `const` at the top of `TerritoryIncomeSystem` in this pass.
Since 2026-10-03 the extractor income ladders and the capital income are SO
fields (Unification decision 34) and only engine-side constants stay in the
system (the empty-slot rate, node reserve, depletion floor and research
multipliers). Node quotas are enforced by the generator validators and by the runtime
top-up passes (`SupplyNodeBootstrap`, `ResourceNodeCoverage`,
`VeilsteelDepositBootstrap`).

**The hut limit is a HARD placement cap, not an income ceiling** (2026-08-28).
`TerritoryOwnership.MaxGathererHutsPerTerritory` is the single number, read by
both the placement gate and the income pass, so the count that is refused and
the count that is paid for cannot drift apart. A hut also earns nothing on its
own any more: the BFME2-style area model — a gather circle, a coverage
percentage, first-come-first-served splitting of overlaps — is deleted, along
with the placement circle and the yield readout that displayed it. Where a hut
sits inside its territory no longer matters, only which territory it is in. The
Worker's price and train time rose with it (values on the Worker SO).

**The capital claims its own territory** (written for the Hall; the capital
is the Shelter / Fortress since 2026-10-03). Every culture claim structure is Age 1,
so ownership derived purely from them would pay NOTHING for the whole of Age 0 —
no territory bonus, no economy at all, in the exact age the Gatherer's Hut
belongs to. §2's "you begin holding the region your start sits in" is what fixes
it, and the Hall is what marks that ground.

**The curse escalation had to be rescued before the deletion.** The old
"drain the last bud of a patch, wake a blight pocket" trigger lived inside
`VeilstoneMiningSystem` and was the ONLY in-match producer of
`PendingCorruption`. Deleting worker gathering would have taken the entire
mid-game curse loop with it — pocket, purple telegraph ping and announcement —
and produced no compile error at all. It now triggers on TENURE instead of
depletion: holding a veilstone territory that is not your home ground wakes its
pocket after a tenure delay. That keeps the original intent intact — "a curse players
CHOOSE to create", home immune, the risk out on the contested ground you had to
leave home for.

**Lockstep ordinals 6 (Gather) and 23 (GatherVeil) are RETIRED, not reused** —
same convention as the retired `ScenarioType` indices. A future command taking
either would be silently mistaken for a gather order by a peer on an old build.

### (INCOMPLETE) — needs direction

- **Runai and Feraldis economies.** Deliberately deferred — the pass is Alanthor
  only.
- ~~The Sawyer and the mine do not exist.~~ **Both exist now (2026-08-28).**
  **The Sawyer was removed again (2026-10-01), and forests no longer pay any
  income** — see Veilstone_Economy.md §5.

  **Mine** — `Mine`, stands on its node (SO in `Age0/Buildings/Mine/`). It
  already existed as a Feraldis building doing exactly what §4 describes
  ("workerless ore extraction"), so it was made **universal** rather than
  duplicated per culture: §4's trickle-plus-mine rule is for everybody, not a
  Feraldis perk, and the Feraldis culture gate in
  `EntityExtractors.GetRequiredCulture` is removed. **The Mine and the
  Veilstone Mine are Age 0 buildings for everyone** (Unification decision 15);
  Alanthor keep their Veilstone Mines at age-up (decision 42; the Trading Outpost
  is retired, decision 55). It keeps its
  unprefixed id for the reasons CLAUDE.md gives.

  It does **not** double-count with the territory trickle: the trickle is the
  passive baseline, the Mine is the investment — which is the rule as written.
  Its income is its SO's slot-income ladder.

  **Sawyer** — `Alanthor_Sawyer` (removed 2026-10-01). It earned nothing
  itself: it **doubled the forest supply of the territory it stood in**, capped
  at one per territory (a second would stack a pure multiplier with no
  counterplay), and its placement was gated to a forest's edge.

- **Every home territory is guaranteed iron AND veilstone.** Under §2 an Age 0
  player is confined to their start, and under §4 income is the territory tick,
  so a home without iron is not a weak start — it is a player who can never
  build anything costing iron, for the whole first age, with no way to go and
  get some. The generator now **verifies** this rather than trusting polar
  arithmetic: territory boundaries are domain-warped by up to +/-42 m per axis,
  which is wider than the margin between a home deposit and its neighbour, so a
  deposit placed by angle alone can silently land next door. `PlaceInHome` walks
  each deposit toward the home seed until the partition itself agrees, and
  `ValidateHomeResources` fails the build loudly if any home lacks either.
- **`WorkerTag` and `WorkerState` survive on the Worker and must.** `WorkerTag` is
  the game's de-facto "this unit is a villager" discriminator — 20+ non-economy
  sites test it (combat auto-acquire exclusion, veil infection, auto-flee,
  wall-garrison ban, formation exclusion, Feraldis Berserker conversion, AI
  worker counting, unit naming). `WorkerState` is read by the animator, the info
  panel and the lockstep hash. They are vestigial names, not vestigial code.
- *(Superseded: nodes deplete again — see "NODES DEPLETE" above.)*
  **Resource nodes never deplete now.** Depletion bars will render permanently
  full, and the `gatherSpeedMult` tech effect plus
  `SectResearchEffects.VeilstoneYieldMultiplier` are dead levers that need
  re-pointing at the territory tick or removing from the design.

---

## 5. Map structure numbers

**512 x 512 m, 6 players, ~25 territories.**

Region count scales with **players**, not with area — it is the number of
territories *per player* that decides whether the claim game has enough moves in
it, and under §2 the starting territory is also the box an Age 0 player is
confined to.

    territories ~= players * 4 + 1

| Map | Size | Players | Territories |
|---|---|---|---|
| Hollow Table | 192 m | 2 | 9 |
| Sundered Crown | 256 m | 4 | 17 |
| **the 512 map** | **512 m** | **6** | **25** (authored reference) |

This replaces the second pass's constant-region-SIZE rule (~3,120 m²), which
was calibrated on Sundered Crown alone and gave 65 territories on a 512 m map —
past the readable limit and past the point where any single flip matters.

The Nature ring eats into this: a ring ~30 m thick leaves ~452 x 452 m of
playable ground, so 25 territories average ~8,200 m² (~90 m across) rather than
the whole 512² divided 25 ways.

---

## 6. What this supersedes

| Superseded | By |
|---|---|
| Regions.md 2nd pass — territory flips on influence dominance (0.6/0.4 + dwell) | §2: claim by structure |
| Regions.md 2nd pass — constant region SIZE (~3,120 m²) | §5: count scales with players |
| Regions.md 2nd pass — curse as an influence channel | §3: Nodes send waves |
| [Overview.md](Overview.md) — "Alanthor players cannot build outside their own influence" | superseded, now by territory rather than influence |
| [Overview.md](Overview.md) — mined resources credited per gather tick by workers | §4: workers no longer gather |
| [CLAUDE.md](../../CLAUDE.md) "Do Not Change" — direct-credit mining, worker auto-find | §4: units no longer mine |
| Map size conventions (352 / 704 m) | §5: 512 x 512 m |

The bottom three are the heavy ones. Worker gathering is wired through
`MiningSystem`, `VeilstoneMiningSystem`, the AI economy manager and the
Gatherer's Hut area income; unit mining has factories, SOs, AI
behaviour and UI. Removing it is a deletion pass across the codebase, not a
tuning change — and CLAUDE.md's "Key Design Decisions (Do Not Change)" list
needs rewriting to match, since it currently asserts the opposite.

---

## 7. Showing territories (SHIPPED — survives the redesign)

This part is implemented and is not affected by the model change above: it draws
whatever partition it is given.

| View | How |
|---|---|
| **In-world terrain** | A quiet darkening along the border, drawn last in `TWBTerrainOverlays.hlsl` so it survives cursed, bloodied and cultured ground |
| **Minimap** | A readable dark lattice over the territory tint, under the blips; rasterised once and cached |
| **Lobby thumbnail** | Parchment lattice burned into the baked PNG |

Those three draw the PARTITION — every region, in neutral grey. **Who holds
what** is a second, separate line drawn over them in the owner's banner colour:
a terrain-draped ribbon in-world (`InfluenceOverlayRenderer`) and a one-pixel
seam on the minimap (`MinimapPanelBinder.DrawTerritoryOutlines`). Both trace the
outline of the UNION of a faction's regions, so internal divisions between two
of your own territories stay grey and only the edge of your holding is coloured.
Unlike the partition, ownership is intel: both are fog-gated to ground the
viewing player has explored.

Implementation facts worth keeping:

- The partition lives in `RegionMap` and **every view goes through it**. A
  second copy of the nearest-seed maths anywhere would draw a different border
  from the other two.
- Boundaries are **domain-warped** (~150 m wavelength, ~14 m amplitude) so they
  wander instead of ruling straight. The warp is applied to the QUERY, not the
  seeds, which is what keeps the partition watertight. The amplitude was 42 m
  against a 110 m wavelength until 2026-08-28, where the displacement changed
  faster than the bends were wide and the result read as a zig-zag rather than
  a wander.
- Unclaimable ground (below 4 m / above 24 m — mountains, cliffs, water, the
  rim) returns `None` and draws no border, so lines hug the foot of a mountain
  and the shore of a lake rather than crossing them.
- The terrain line is baked into the spare **G channel of `_TWB_BloodMask`**
  (only R was used), so it costs no extra texture, sampler or per-frame work.
- Line width is always in **metres**, never pixels, so a border is the same
  thickness on the ground on any map size.
- Territory shape is **not fog-gated** — it is map structure, the same partition
  the lobby shows before the match starts.
