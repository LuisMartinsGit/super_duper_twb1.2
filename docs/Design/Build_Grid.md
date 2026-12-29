# The Build Grid

**Status:** canonical for the grid and the footprint RULES. Supersedes every
earlier per-building footprint number in [Age_0.md](Age_0.md),
[Age_1_Alanthor.md](Age_1_Alanthor.md), [Age_1_Runai.md](Age_1_Runai.md) and
[Age_1_Feraldis.md](Age_1_Feraldis.md). The footprint VALUES are the SO field
`footprintCells` (2026-10-03).

The map is covered by a single **2 metre square grid**. Everything that
occupies ground — buildings, resource nodes, curse structures, trees and
scatter props — sits on a whole number of grid cells and is snapped to them.

---

## 1. The grid itself

| Property | Value |
|---|---|
| Cell size | **2.0 m** |
| Anchor | world origin. Cell `(i, j)` spans `[2i, 2i+2) x [2j, 2j+2)` |
| Cell centre | `(2i + 1, 2j + 1)` |
| Relationship to the nav grid | the nav cost field and `PassabilityGrid` stay at **1 m**; one build cell is exactly **2x2** nav cells |

The build grid is anchored at the world origin and **not** at either
pathing grid's origin. That keeps it map-independent and identical on every
client — snapping is pure integer arithmetic on world coordinates, with no
terrain sample and no dependence on bootstrap order. Sub-cell offset between
the build grid and a pathing grid's own origin is harmless: footprint stamps
are computed from the world rect, so a 2 m footprint always covers a whole
number of 1 m cells in count, wherever the finer grid starts.

**Height is not snapped.** Only X and Z quantise; Y continues to follow the
terrain.

### Snap rule

A footprint `W x H` **cells** centred at `c` must cover exactly `W x H` whole
cells. That fixes the centre per axis by the parity of the cell count:

- **odd** cell count -> centre lands on a **cell centre** (an odd metre)
- **even** cell count -> centre lands on a **cell boundary** (an even metre)

This is the same odd/even rule the unused `PassabilityGrid.SnapToGridRect`
already implemented, restated in 2 m units.

### Where snapping happens

Snapping is applied at the **entity factory**, not only in the placement UI.
`BuildingFactory.Create` is the single choke point every spawn path routes
through — player placement, AI, scenario seeding, bootstraps and lockstep
replay — so snapping there makes every source grid-aligned by construction
and leaves no path that can author an off-grid building. The placement ghost
snaps too, so the player *sees* the cell the building will take.

---

## 2. Footprints

Footprints are authored in **cells**, on each building's SO: the
`footprintCells` field (decision 34, 2026-10-03 — it replaced the
`BuildingSizeConfig` code table, which no longer holds sizes). **The SO is the
truth source; this doc does not restate cell counts.** Read them in the
generated calculator (`tools/calculator/TechTree.html`). A building SO with no
footprint is a data bug, caught like any other missing stat.

> **Doubled 2026-08-13.** Every footprint is twice what it originally was —
> buildings read far too small against the units and the terrain. The grid
> itself is unchanged at 2 m, so placement keeps its fine granularity. The
> earlier rule that *a Hut is exactly one grid cell* is **superseded**: the Hut
> is still the smallest standing building.

What the footprints must satisfy — the rules, which the SO values follow:

| Rule | Buildings |
|---|---|
| **Smallest** — statues, not buildings | every Chapel — the statues docked in the Temple ring |
| **A resource building's footprint IS its node's** (2026-09-29), so the extractor lands exactly on its node | Gatherer's Hut (on a supply spot), Mine (on an iron deposit), Veilstone Mine (on a veilstone outcrop) |
| **The wall hub's footprint is its drum's bounding square**, derived from `AlanthorWall.HubWidth` — the SO must stay in step with it | Wall Hub (`Alanthor_Wall`), Palisade hub (`Palisade`) |
| **One footprint for the capital in both ages** — the Shelter becomes the Fortress in place (2026-10-03, decision 11) | the capital, id `Fortress` |
| **Each building its own** — no building borrows another's size. The **Archery Range** used to fall back on a shared default; it now reads its own `footprintCells` (2026-10-03) | everything else: House, Barracks, Archery Range, Temple, the landmarks, Royal Stable, Siege Yard, Watch Tower, and the Runai / Feraldis / sect buildings |

> **Temple halved back (2026-08-17).** The 2026-08-13 doubling had given the
> Temple of Ridan its own oversized class; in play the cathedral dwarfed
> everything around it. It went back down a class, its chapel statues halved
> with it, and `TempleChapelRing.SlotRadius` returned to the pre-doubling
> value the docking was originally tuned for.

### ~~The Trading Outpost's side slots (2026-10-04, decision 40)~~

**RETIRED 2026-11-11 ([decision 55](Unification_Decisions_2026-10-03.md))** with the Trading Outpost. Map generation no
longer keeps a node's four sides open or reserves them. The text below is history.

*Supersedes decision 28's on-outcrop placement.* Every veilstone outcrop has
**four side slots — north, east, south, west** — and an Alanthor Trading
Outpost stands on one of them:

- **Flush and centred.** A slot's centre is the outcrop's centre moved along
  one axis by half the node's footprint plus half the Outpost's
  (`footprintCells` on its SO), so the post's edge meets the node's edge with
  no gap and no overlap, centred on the outcrop's axis. With the node's even
  parity the slot always lands on the Outpost's own grid parity — the
  ordinary snap never moves it.
- **One post per slot**, so at most four per outcrop. **The outcrop's own
  square stays an impassable node** that nothing is built on — the Outpost
  gets no "own node" exemption from the node rule (§3), and two outcrops'
  slots that fall on one spot are one slot.
- **A slot is legal only when the ordinary placement rules pass there** —
  terrain, slope, water, passability, no other node, no building, no wall —
  so a side against a cliff or another node is simply not offered.
- **Map generation keeps all four sides open** (2026-10-18). The territory
  generator (`TerritoryResources`) lays an outcrop only where all four slots
  pass that same test inside the outcrop's own territory, then reserves the
  four footprints so no later node lands on them. A territory too tight for
  that first gives up its AI-wall border band and a home's edge band, then is
  scanned cell by cell; only if no site exists at all is the outcrop laid
  without room, with a warning naming the territory (a map to widen).
- **The ghost snaps to the nearest free, legal side** of any uncursed outcrop
  near the cursor (`TradingOutpostSystem.asset` `nodeReach`), and reads red
  with the node rule when no side is left.
- **At age-up** an Alanthor Veilstone Mine (which stood on the outcrop) moves
  to the free, legal side nearest its capital, ties broken north, east,
  south, west — preferring a side inside the outcrop's own territory; with
  none it stays on the outcrop.

The Outpost's art no longer has to fake standing beside the crystal: it does.

Consequences worth stating plainly, because they change how a base packs:

- Non-square footprints are retired: at 2 m resolution a 3 m and a 4 m
  building are not distinguishable, so the distinction is dropped rather than
  faked.
- **Anything tuned against the sizes has to move with them.** Concretely:
  `AlanthorWall.HubWidth`, `TempleChapelRing.SlotRadius` (the chapel ring docks
  against the Temple wall — at a stale radius the whole ring would sit
  *inside* the cathedral), the AI's `BuildRingDistanceMin/Max`,
  `MinBuildingSpacing` and `MinResourceNodeClearance`, and the starting-base
  worker/army offsets in `PlayerSpawnSystem`. When the footprints doubled, two
  large buildings overlapped at the old spacing, every AI candidate failed
  validation, and the starting army spawned inside its own capital's blocked
  cells.

**Building visuals are NOT scaled (2026-11-12).** Every prefab is drawn at
1 : 1, the size it was authored; a prefab larger than its footprint overhangs
its cells. The measurement described below is still made, but only to CENTRE
the model on its cells and stand it on the ground
(`PresentationSpawnSystem.ComputeFootprintFitScoped` returns 1). Until that
date visuals were scaled to their footprint, and the paragraphs below
describe the fit as it was.

**What is measured is the plinth, not the whole model (2026-11-01).** A
building prefab marks the slab it stands on — a child named `Footprint`
carrying `FootprintBounds`, holding the castle floor stones — and the fit
scales and centres that slab onto the cells; towers, flag poles, targets and
anything else may overhang it without shrinking or shifting the building. A
prefab with no marker is measured whole, as before. The Garrison and the
Archery Range both stand on a 20 × 20 m plinth, so they draw at the same
scale on the same 4 × 4-cell footprint; the Archery Range's yard faces +z,
the way the Garrison's gate does.

**A marked level is the ladder's scale reference (2026-11-02).** A ladder
takes one scale from one prefab (its top level, Art_Direction.md § 13). When
a ladder is being re-authored level by level, the new levels carry the
`Footprint` marker and the old ones do not, so the HIGHEST MARKED level is
the reference, and the top level only when no level is marked — the House:
L1 redone on a 10 × 10 m plinth, L2-L3 still the old 4 m art, L1 fits its
2 × 2 cells at 0.4 instead of being drawn at the old top level's 1.0
(`PresentationSpawnSystem.ResolveFitReference`). `Waning Border > Art >
Footprint > Group Plinth` adds the marker to a hand-authored prefab by
grouping its ground-level castle floor stones.

### Buildings may touch (2026-10-04)

**Two footprints may sit flush — edge to edge, sharing a cell boundary — but
never overlap.** The game enforces no gap between buildings: the placement
test is a strict overlap test (touching edges pass), for the player's ghost,
the AI's site search and the command executor alike, and the passability
stamp covers exactly the footprint's cells (no padding ring). This was
already how the executor behaved; it is now the stated rule.

What keeps a base walkable is therefore a matter of LAYOUT, not of a gap
rule: a player who walls their own buildings in has done so on purpose. The
AI may build flush too, and is held to not sealing its own base instead (no
building's last free side, no production exit, no gate, no pocket of open
ground cut off; at most a few buildings in one flush row) — see
[Game_AI.md](Game_AI.md) §6b.

---

### Standing on the ground (2026-09-30)

Every prefab building's model is placed so its **lowest point sits on the
terrain**, whatever pivot it was exported with — the same measurement that
centres it on its footprint (`ComputeFootprintFit`) records the pivot → lowest
point drop, and the view and the placement ghost both apply it. A model
authored with its base at the pivot does not move. A model meant to sink part
of itself below ground (a foundation skirt for slopes) cannot do that any more
— it is lifted too.

## 3. Resource nodes, curse nodes, trees and props

Everything in this class occupies **exactly one cell (2 x 2 m)**, is snapped
to that cell's centre, is scaled to fill it, and is **impassable while it
exists**.

| Thing | Rule |
|---|---|
| **Every resource node (2026-09-29)** | **2 x 2 cells (4 x 4 m), even parity (snapped to a cell boundary), the same footprint as the resource building that stands on it — so the extractor lands exactly on its node.** `BuildGrid.ResourceNode*` holds the rule; the nav cost field stamps the full 4 m (`NodeFootprint`), PassabilityGrid blocks exactly that square |
| Veilstone outcropping | 2 x 2 cells, impassable, cleared when the node is exhausted |
| Iron deposit | 2 x 2 cells, impassable, cleared when exhausted |
| Veilsteel deposit | 2 x 2 cells, impassable, cleared when exhausted |
| **Supply spot** | **2 x 2 cells — the Gatherer's Hut's own footprint — and PASSABLE: it is ground you build the hut ON, not a prop beside it. Snaps with even parity (cell boundary) so the hut centres on it exactly. (2026-08-29; was 1 cell)** |
| Blight pocket / Small Node | 1 cell, impassable while alive |
| Border Main Node (well) | **6 x 6 cells** — it is a structure, not a node |
| Trees | **Decoration on ground that is already blocked (2026-10-06)** — inside Forest / Mountain regions or an impassable forest stand. Not snapped, and never block a cell by themselves. [Territory_And_Nature.md](Territory_And_Nature.md) header |
| Rocks, bushes | 1 cell, impassable, at most one per cell |

"Impassable until mined" means the block is tied to the node's lifetime. Nodes
never run out since [decision 55](Unification_Decisions_2026-10-03.md), so a node's cell stays blocked for the match
(removal, should a node ever be removed, releases the cell on both the nav cost
field and `PassabilityGrid`).

### Where a node may stand, and what may stand on one (2026-09-29)

- **A node site is legal only when its whole 4 x 4 m square is buildable
  ground** — inside the map, no water, no slope over 15°, every passability
  cell open (forests, cliffs, other obstacles), no building on it — **and it
  keeps one clear cell (2 m) from every other node's square.** Nodes never
  overlap.
- Every node factory resolves its position through `ResourceNodeSite.TryResolve`,
  so authored markers, fallback scatters, coverage passes and the curse's
  veilstone precipitation all obey it. An illegal spot moves to the **nearest
  legal grid site** (fixed nearest-first search, identical on every lockstep
  peer, up to 12 cells / 24 m); with none in range the node is **not spawned**
  and a warning is logged. A legal authored spot never moves.
- Start Fortresses and the nature-region blocking run before any node spawns,
  so nodes also keep off them.
- **Nothing is built on a node except the extractor made for it** (Gatherer's
  Hut on supply, Mine on iron, Veilstone Mine on veilstone). The whole node square is tested — the supply spot
  included, which is passable and no obstacle — by the placement ghost, the
  AI's site search and the command executor. Refusal: *"Cannot build on a
  resource node — only its own extractor may stand there"*.

Trees are baked as Unity terrain tree instances rather than entities.
**Superseded 2026-10-06:** they no longer scatter over open ground, so they no
longer need a cell each. The region kind (`NoWalk` paint) or the stand's disc
(`NatureRegionBootstrap`) blocks the ground, and the trees only decorate it.

---

## 4. Selection and placement outlines

A building's outline is drawn from its **cell footprint**, not from its
legacy `Radius` circle, so what the player sees is exactly the ground the
building takes. The placement ghost shows the same rect, snapped, in
valid/invalid colour.

### What a click hits (2026-12-28)

A click goes to what is **seen** under the cursor, not to a box round it. A
painted building is hit where its model stands, at the height it has there
(`PaintedBuildingShape`, taken from the model at import), so ground, units and
buildings behind a low corner of it can be clicked. A unit is hit by its own
outline: its body as it stands, rides or lies in that moment, with its weapon and
its mount (`UnitBodyShape`). Beside the body, only the ring round its feet still
finds it, and only where nothing else is meant. With an order to give, an enemy wins
over a friend that stands in front of it, and an order for the ground goes to the
ground that is seen under the cursor, never to a unit in the way. The little
tolerance there is lies on `ScreenPick.asset`. A building's cells decide only where
it may be built and walked round.

### Buildings raised by abilities (2026-11-11)

**Every ability or power that produces a building is placed like a normal
building.** Today that is the Litharch's **Cleanse** (Cleansing Ward,
[Territory_Claims.md §6.9.7](Territory_Claims.md)), the **four sects' wards**
(Healing Ward, Celestar Lookout, Bounty Ward, Repair Ward,
[Sects.md §1b](Sects.md)), **Fortify** (Fortitude ★: Tower / Fortification /
Fortress) and **Plenty** (Prosperity ★: Counting House) —
[Sects.md](Sects.md).

**All five wards take exactly one cell and stand square to the grid**
(2026-12-26, developer: "these runes must be grid aligned", "take up one
tile"). What is seen of them keeps to that: the slab of a ward is the whole
cell and nothing of it is wider ([Art_Direction.md § 6.8](Art_Direction.md)).

- **Aiming is placement.** While the ability is aimed the player sees the
  structure's ghost, the build grid and its footprint outline, **snapped by the
  §1 snap rule** using the structure's own footprint (its SO's
  `footprintCells`; the Counting House's on `CountingHouse.asset`, the ward's
  on `CleanseWardSystem.asset`), white where it may stand and red where it may
  not. A refused click names the rule and keeps placing; Esc / right click
  cancels. A unit's ability also shows its reach as a second ring.
- **The cast carries the snapped site and the structure stands exactly
  there** — never moved to a nearby spot. The simulation snaps and re-runs the
  same test on every peer (and again when a sect power's wind-up lands), so a
  cast from the AI or a replay is on the grid too, and **a refused cast costs
  no cooldown** and tells its owner why. The AI aims only at sites the test
  passes.
- **Which rules apply is the ability's**, and each is the normal placement test
  minus what its design text exempts:

| Ability | Ground it may stand on |
|---|---|
| Cleanse (ward) | geometry only (map edge, terrain, overlap, nodes, obstacles, own plans) — no territory gate and **cursed ground allowed**; within the card's reach; team cap and spacing |
| Healing Ward | anywhere a building could stand (crust + geometry + own plans) — **no territory gate**, it goes where the fight is; within the card's reach; team cap and spacing; not while the faction's shared ward cooldown runs |
| Fortify | **legal build ground**: every rule a worker's building answers to, **own territory** included |
| Plenty | ground a building could stand on (crust + geometry + own plans) — no territory gate — and never on another Counting House |

Code: `Shared/Buildings/AbilityBuildingSite` (snap + the shared test + the AI's
nearest-legal search), `UI/World/GroundPlacement` + `AbilityBuildingGhost`
(the ghost), and per ability `CleanseWard.SiteRefusal`,
`HealingWard.SiteRefusal`, `SectActivePowerHelper.RaisedSiteRefusal`.

---

## 5. Walls

Walls are the one deliberate exception, and only half of one.

- **The wall hub snaps to the grid like every other building (2026-12-08).**
  It has a **2 x 2 cell** footprint — a round tower of radius
  `AlanthorWall.HubRadius` = 0.7 of a wall section (2.1 m), so the footprint
  is the tower's bounding square and the curtain meets the drum with no gap.
  From 2026-09-24 to 2026-12-08 it was exempt (see below).
- **Wall segments between hubs are freeform.** The curtain runs from hub
  centre to hub centre along the drawn curve, at whatever angle it has, and
  its instances are spaced to seal it. Segments are not quantised, not
  snapped, and not required to be axis-aligned.

Forcing segments onto the grid would restrict walls to 45-degree runs and
break the terrain-sealing scan, which follows arbitrary bearings.

**How a snapped hub and a drawn curve agree (2026-12-08).** A wall is DRAWN,
and the run cap inserts hubs along the stroke. Each new hub snaps (up to
~1.4 m from where it was drawn), and the samples of each run are shifted by
the offsets of its two end hubs **blended along the run's arc length**
(`CommandRouter.SnapWallPath`, shared by the executor and the draw tool's
preview). The bend is spread over the whole run, so the wall reads straight
through every hub. The 2026-09-24 exemption came from moving only the hub, or
only the curve's end point, which bent both runs within one sample of the
hub: a visible kink. Hubs already standing (and wall cells converted into
one) do not move; the curve ends on their centre.

### Walls on the grid (2026-10-02)

> **How a freeform wall and a square grid share ground** — the Age of Empires
> IV answer. The wall is DRAWN smooth, but on the grid it OCCUPIES the
> stair-stepped cells it actually crosses, and buildings and walls are both
> tested against those cells. Neither can be laid through the other.

- **One occupancy truth: the nav grid (1 m cells).** Every wall piece is
  stamped onto it turned to its own heading — a stone curtain blocks a 5 m
  band (its 4 m plus a margin), a palisade 3 m, a hub a 5 m square — the
  moment it is placed, under construction or not. Buildings and obstacles
  stamp their footprints there too.
- **A building may not cover a wall cell.** Its footprint is tested against
  those cells (`BuildCommandHelper.OverlapsWall`) in the placement check, the
  executor's last-line re-check, a plan breaking ground, and the AI's site
  search. A wall piece's own box was axis-aligned while the wall was not, so a
  diagonal or curved wall left notches that building corners slotted into.
- **A wall is clear along its WHOLE length** (`CommandRouter.WallLineClear`).
  Every metre of the curtain's cross-section must be free of buildings,
  obstacles, other walls and impassable ground, and every two metres free of
  resource nodes and the owner's own plans. Within one hub radius + 2.5 m of a
  standing hub or wall cell the new wall JOINS, it may touch that wall. The
  draw tool marks the blocked stretch red; the executor refuses the whole wall,
  before any spend, on every peer. It used to check the new hub spots only.

### The terrain seal (2026-09-24)

A new hub throws a short stub of curtain at the nearest **impassable
terrain** within 9 m, so nothing squeezes between the tower and the rock it
was put against (`AlanthorWall.SealToTerrain`). That is the whole feature,
and it must fire **only against a real obstacle**:

- The blocked ground has to be a **face, not a speck** — the bearing's first
  blocked cell must be backed by more blocked cells behind it and beside it.
  A single slope-blocked cell from a bump in the terrain is not shelter, and
  sealing to one puts a stub of wall at an angle the player never asked for.
  That, not the feature, was the "wall hubs sprout segments in random
  directions" bug.
- **The map edge is not terrain — but it IS a seal target (2026-10-02).**
  `PassabilityGrid.GetCell` answers `TerrainBlocked` for anything off the
  grid, so the terrain scan must never read off-grid samples (that sealed hubs
  to the void on every bearing). The edge is handled on its own: units walk to
  the last cell, so a hub within the seal range (9 m) of an edge throws a
  curtain straight to it, square to the edge, measured from the grid's bounds —
  one seal per edge in range, two in a corner.
- **The closest valid position always seals (2026-11-06).** Beyond the 9 m, a
  hub still seals against a face up to 30 m away when it stands at (within 3 m
  of) the **closest spot to that face a hub could legally stand** — the ground
  between is water's edge, a bank too steep to build on, or someone else's
  land, so the player had no way to put it nearer. "Could stand" is the terrain
  half of placement plus the owner's ground. Without that test a hub on the
  flat above a ramp would throw a long diagonal across the ramp; with it, it
  does not, because the top of the ramp's edge is nearer the face.
- **Drawing never comes up short.** A stroke dragged onto ground no hub can
  stand on (water, too steep, beyond the owner's ground) ends at its last legal
  point instead of being refused, and a press on such ground starts at the
  closest legal spot within 12 m. That hub then seals by the rule above.
- **A seal is tested for what stands in its way, not for the terrain it is
  closing.** Its curtain must be free of buildings, obstacles and walls (across
  its full thickness) from past the hub's joint to just short of the rock or
  edge it laps into, and may not cross ground another faction holds, or it is
  not laid. It used to refuse impassable ground as well, so a 4 m stone curtain
  meeting a shoreline at any angle was refused by the water it was reaching
  for: about a third of the valid spots beside Moatwatch's moat, and nearly half
  on a Keep's own ground. If the nearest face cannot be sealed, the next
  nearest is tried. A hub carries one terrain seal plus any edge seals, never
  two on the same bearing.
- **Nothing seals before the mask is baked.** Gate on
  `PassabilityGrid.IsMaskReady`, never on `Cells.IsCreated`.
