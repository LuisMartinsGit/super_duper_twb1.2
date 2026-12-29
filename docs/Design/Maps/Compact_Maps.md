# The compact maps (2026-11-14; named and painted 2026-12-28)

Five maps on half the ground of an older one, the players closer together. Each
keeps the **concept** of the map it was drawn after and nothing else: its own
layout, its own land and, since 2026-12-28, its own name. Until then they were
called "<Original> v2"; no map is a "v2" any more.

A building does not shrink, so a compact map cannot keep its model's territory
count: it is a **redesign, not the old map scaled**. Every territory is drawn
big enough for what it must hold, and the layout tool proves it (below).

| Map | Players | Size | Drawn after |
|---|---|---|---|
| [Sallowmere](#sallowmere) | 4 | 256 × 256 m | [Moatwatch.md](Moatwatch.md), 512 m |
| [Palecap](#palecap) | 8 | 384 × 384 m | [Highfold.md](Highfold.md), 768 m |
| [Redmarch](#redmarch) | 5 (3v2) | 384 × 224 m | [Broken_Oath.md](Broken_Oath.md), 768 × 448 m |
| [Forgefall](#forgefall) | 3 | 320 × 320 m | [Trine_Hollow.md](Trine_Hollow.md), 640 m |
| [Petalford](#petalford) | 6 | 512 × 512 m | [Fiendstone_Pass.md](Fiendstone_Pass.md), 1024 m |

Source: `tools/maps/<map>/layout.py` over the shared kit
`tools/maps/layoutkit.py`. `layout.py --export` writes the data; `Waning Border
> Maps > Build + Bake <Map>` (`Assets/GameSystems/Editor/MapBuilderCompact.cs`)
builds the scene in `Assets/GameData/Scenes/Maps/<Map>/`.

**Old names still work where a player may have kept one.** Replays, saved
settings and command lines that name a scene by its old name are read through
`MapRegistry.CurrentName`. The scenes, terrains and map infos kept their GUIDs.

## The look: a land of its own

Each is painted as a whole, as Fiendstone Pass and Yiel Lymwérra are, in a land
no other map has:

| Map | Land | Ground | What stands there |
|---|---|---|---|
| Sallowmere | a swamp | bog turf, peat, black pools with rafts of duckweed | bald cypresses on flared feet, in the moats too; swamp gums, reeds, sedge, ferns |
| Palecap | giant mushrooms | leaf mould, moss, pale mycelium; grey lichen on the heights, chalk cliffs | toadstools taller than houses, pale, russet and grey; small ones out of the cliffs and in the grass |
| Redmarch | a red canyon | red earth, blown sand, sage flats, bare slickrock; pale shelves on the plateau | cliffs in coloured bands, hoodoos, saguaros, sage, dry grass |
| Forgefall | a volcanic hollow ([its own pass](#the-look-a-volcanic-hollow-2026-12-24)) | black lava below, ash and first green above | basalt columns, lava rock, lava aqueducts, forge ruins |
| Petalford | a valley in blossom | spring meadow, may flowers, drifts of petals, limestone | cherry and white blossom trees, beeches, firs on the heights, broken bridges at the fords |

Rules of these lands (the reserved signs are in
[Art_Direction.md §6.3](../Art_Direction.md)):

- **No mushroom glows.** Glowing fungi mean Wild ground; Palecap's are matte.
- No dead or burnt trees, no bones, no ember cracks (Forgefall's lava is the
  one exception, on ground nobody can walk on).
- **Whatever is solid stands on ground that was already closed.** The pass
  never writes the NoWalk layer and refuses to save if a texel of it would
  change; `check.py` proves the plan before it gets that far.
- **No open ground lies bare**: it is grown over or littered with pebbles, thickly
  enough to be seen from the farthest zoom, and low enough to be walked through.
- **A Sanctum's hill carries an old floor** (Sallowmere, Palecap, Redmarch):
  paving, nearly whole round the crystal, in pieces towards the rim. Forgefall has
  its forges there, Petalford its meadow.
- **Water has a torn shore**, never a drawn shape: Palecap's pond is three
  pools run together, Petalford's fords are shoals.

**How it is made.** `tools/maps/painted` (its README has the commands) draws
the grounds, models the kit in Blender, plans where everything goes and writes
the look's numbers to `look.json`; `preview.py` shows the result at the game's
camera, in Blender. In Unity one pass, `TerrainWildsPass`, dresses four of
these maps and Trine Hollow from that data (`Waning Border > Maps > <Map>:
Dress Terrain (…)`, `… + Bake Lobby`); the builder runs it after every rebuild.

| What | Where |
|---|---|
| The kit: textures, meshes, materials, tree prefabs, works, the ground | `Swamp/`, `Mushrooms/`, `Redrock/`, `Blossom/` in the map's folder |
| The plan | `tools/maps/sallowmere/swamp`, `palecap/mushrooms`, `redmarch/redrock`, `petalford/blossom` |

Materials and the painted ground are hand-tuned after they are first made: a
re-run leaves their numbers alone. To start again from `look.json`, delete the
material.

**Where the trees and rocks stand.** A tree or rock takes a build cell and is
impassable, so on half-size ground it is placed where it costs no room the
rule below needs:

- **Hedgerows**: broken copses in the outer 2 m of a territory, along its
  borders (`Plan.hedgerows`), off ramps, fords and home camps, and never in a
  home, a Sanctum or a four-node territory (veilstone, curse) — those have no
  room to spare. Sallowmere's hedges are thinner still: its arms are all the
  open ground the map has.
- **Mountains**: a deeper rock-and-tree fringe (12 m in, `fringe_depth`), 45 %
  of it planted.
- The builder closes that ground; the map's own pass then plants its trees and
  rocks on closed ground only. The room rule is checked **with the trees in
  place**.

## The building-room rule

Every claimable territory on a compact map must hold, **beside its own nodes**:

- **the home**: the Fortress at the start, two Farms **with their whole crop
  fields**, four trainers, a Temple, a Market and eight Houses;
- **every other territory**: one Farm with its whole field and two Houses.

The layout kit replays it (`layoutkit.py`, the building-room probe): it lays
the territory's nodes the way `TerritoryResources` does (random spots, the
border margins, node spacing, the home's offset band), then packs the
footprints on buildable ground — walkable, no steeper than the build rule's
slope, inside the territory, a grid cell of gap round each, a Farm's field
whole inside the territory. A territory passes only if it fits against **six
independent node draws**; the plan image draws the fitted fields and
buildings. Footprints and the field radius mirror the building SOs and
`Farm.asset`; the kit says which.

What the rule taught, so a new layout starts right:

- A territory that holds three or four nodes needs compact ground — a blob,
  not a strip. The nodes land in its fat interior, exactly where a Farm field
  would go, so a long thin territory fails however large it is.
- Forest eats Farm room. On a compact map the claimable territories carry none.
- A territory with no nodes (a Sanctum, an Empty one) needs only room for one
  field.

## Rules the compact maps changed

- **Node spacing round the home** (`TerritoryResources.asset`
  `homeNodeMinOffset`) and **the start clearing** (`StartClearing.asset`
  `radiusCells`) were cut, so a home on half the ground keeps a camp clear of
  nodes and still has room for its seven. They apply to every map.
- **A territory with no nodes may sit across a mirror axis.**
  `TerritoryResources.MirrorPartners` lays one quadrant's nodes and mirrors
  them to every seat only when nothing straddles an axis; a Sanctum or Empty
  territory lays nothing, so it no longer counts. Sallowmere's central
  Sanctum relies on it.
- **A mirrored map finds a territory's twin from a point inside it**, not its
  bounding box's centre (`MirrorPartners`): Sallowmere's arms curve round
  the moat, their box centres fell in the water, and the map silently lost its
  mirrored node layout.
- **Open: no Empty territory on four of the five.** [Territory_Claims.md](../Territory_Claims.md)
  §11 asks every map for at least one of each special type (Empty, Veilstone
  rich, Iron rich, Sanctum); Sallowmere, Palecap, Redmarch and Forgefall
  have no Empty, because half the ground had no territory to spare
  (`TerritoryResources` logs a warning; nothing else changes). Fiendstone Pass
  keeps its Empty pass.
- **The outcrop's Trading Outpost room is no longer checked** by the kit; the
  runtime stopped keeping it when the posts were retired (decision 55).

## Sallowmere

Four players, 256 × 256 m, mirrored on both axes. Homes are 178 m apart on
foot to a neighbour and 251 m across (the original: 407 and 595 m).

The concept is unchanged: each corner keep behind a moat, two waded fords
toward the middle split between the keep and the ground across, rich ground
toward the centre. What changed, and why:

| | Original | This map |
|---|---|---|
| Keep | home + two garths inside a round moat | the home alone, inside an **elliptical** moat along the diagonal |
| Outside the moat | eleven small territories a quadrant | **two arms** along the map edges, each meeting the neighbour's arm at the axis: **iron-rich** toward one neighbour, **cursed** toward the other |
| Sanctum | a raised barrow in each quadrant | **one raised barrow in the centre**, where the tor was, a ramp up from each quadrant: the hill all four keeps fight for |
| Curse | four cursed fields, re-dealt per match | the four cursed arms, **pinned** (they never move) |
| Forest | clumps in the expanse | none on claimable ground |

- A round moat reaches as far along the map edges as along the diagonal, so on
  half the ground it left the arms a thin strip with no room for a Farm field;
  the ellipse holds the same home area and stops well short of the edges.
- Garths beside the home, quadrant barrows and a cursed heart quarter all
  failed the room rule; merging the ground into two arms and one shared
  Sanctum is what passes.
- Each seat faces iron on one side and a curse to cleanse on the other; its
  two neighbours mirror that, so the contested arm between two keeps is the
  same kind for both.

13 territories: 4 homes, 4 iron-rich arms, 4 cursed arms, 1 Sanctum. The plan
is `tools/maps/sallowmere/preview.png`.

## Forgefall

Three players, 320 × 320 m, three-fold rotation (nodes are laid at random per
territory, as on the original; the curse is pinned). Homes are about 233 m
apart on foot (the original: about 440 m).

The concept is unchanged: a bowl stepping down to a rich basin with a cursed
mesa in the centre, rim homes, Sanctum saddles on the spurs as the back way
between neighbours. A 120° wedge of the half-size bowl is about 25,000 m², and
the original's bands, halved, were 30-40 m deep — too thin for a Farm field
beside random nodes — so every band became ONE deeper territory per seat:

| Per seat | Original | This map |
|---|---|---|
| Home | the rim | reaches from the rim down to the basin's edge on its own axis (a home that holds the full base needs ~7,600 m² of compact ground) |
| High pockets | two (Aerie, Spire) | one, the Aerie, on the home's west flank |
| Terraces | a ring cut by the spurs, four territories | one, the Shelf (veilstone), on the home's east flank |
| Basin | four territories | one iron-rich Floor |
| Saddle | a Sanctum on the spur joining two terraces | the same Sanctum, now joining one seat's Shelf to the neighbour's Aerie — the pocket's back door, through contested ground |
| Mesa | 30 m, cursed | 36 m, cursed, pinned (four nodes and a Farm field need it) |

Cut for room: the second pocket, the Empty terrace, the other basin
territories and the two basin tors. 16 territories (the original: 37). The
layout is tight: it passes every draw the kit makes, and a wider stress test
failed about one territory-draw in seventy, so a further cut (the Aerie into
the home) is the lever if the room ever proves short in play.

### The look: a volcanic hollow (2026-12-24)

Two volcanoes stand in the northern corners of the map, dead cones and a lake
of lava in the southern ones. Lava runs down to **three monumental aqueducts**,
one over each Sanctum saddle, and falls from their ends into **the ruins of
three forges** at the edge of the basin. The basin is young black lava; the
terraces and homes above it are old ash with the first green. The cliffs are
basalt columns. The rules:

- **Units walk under the aqueducts.** The great arch of each stands over the
  Sanctum's crystal, 17 m wide and 9 m high; its piers and the walls of the
  forges are the only solid parts.
- **The aqueduct opens up where it would hide someone.** The stretch between
  the camera and a unit you can see, or the building you are placing, turns
  see-through; its piers' feet and its shadow stay (`SeeThroughWorks.cs`).
- **Lava is scenery, never a hazard.** It glows only on ground nobody can walk
  on, dimmer than an owned border line and a curse crystal, and it is the one
  exception to "ember cracks mean burning ground"
  ([Art_Direction.md](../Art_Direction.md) §6.3). It never runs level with a
  path: it lies in the mountains, 11 m over the saddles or behind the walls of
  a forge.
- **Steam is white, low and in the mountains only.** Dark smoke over a roof
  still means a damaged building.
- **The volcanoes are terrain, not props**: 6 to 23 m on the mountains in the
  corners, so the camera, the curse, the shadows and the minimap know them. No
  height under a walkable cell changed, and no cell changed sides.

What it costs in room: the piers and forges block 98 m² per seat. Every
territory still holds what the building-room rule asks, with one exception:
**in a Sanctum the piers stand in the Farm's field**, so the best Farm there
has 99 % of it free instead of all.

#### How it is dressed

One editor pass, `TerrainVolcanoPass` (`Waning Border > Maps > Forgefall: Dress Terrain (volcano)`, or `… + Bake Lobby`), which every rebuild
of the map runs. Its tools are `PaintedMapKit`, shared with Fiendstone Pass
([Fiendstone_Pass.md](Fiendstone_Pass.md) § The look). The design is data,
exported from a Blender scene:

| What | Where |
|---|---|
| The kit: textures, meshes, materials, tree prefabs, `Volcano Works.prefab`, `Volcano Ground.asset` | `Volcano/` in the map folder |
| The plan: the volcanoes' heights, the blocked ground, every rock, column and vent, the first plants per square metre | `tools/maps/forgefall/volcano/` |
| The shaders (rock and columns, masonry, lava, steam) | `Assets/Shaders/Volcano/` |
| The lava's light on whatever stands near it | `Assets/Shaders/Terrain/TWBLavaLight.hlsl` and `Lava Light.png` |

- **It checks itself against the walk rule** and refuses to save if a cell
  changes sides, a height under a walkable cell moves, or NoWalk grows anywhere
  but where `blocked.png` says.
- **Everything is placed for this layout.** After a change to the terrain in
  `layout.py` the plan has to be made again.
- **The works are drawn once**, for the southern saddle; the other two are the
  same meshes turned by 120°.
- **The lava lights its surroundings** through one picture of the whole map:
  direction in red and green, strength in blue. No lights are added.
- **Rock and columns are lit from below by the ground**, as on Fiendstone Pass.
- **Materials are hand-tuned**: the pass writes a material's numbers only when
  it makes it.
- **The minimap** is the painted `Forgefall Minimap.png` (north up,
  Read/Write on). **The lobby's pictures** come from `… : Bake Lobby`, under
  the match's own sun.

**Verified (2026-12-24):**

- The saved terrain read outside Unity: no height under a walkable cell
  changed; NoWalk grew by the 749 texels under the piers and forges and
  nowhere else; all 16 territories hang together for every unit size.
- Squads walked under the three arches, round the piers and round the forges;
  no step of theirs was inside a stone.
- In a match: the curse closes over columns, rocks, aqueducts and lava; roads,
  borders, selection circles, fields and buildings lie on the painted ground;
  unexplored fog hides the lava with its glow; no error in the log.
- The map rebuilt from its layout comes out the same.
- Fiendstone Pass, dressed again with the shared tools, is unchanged.

*Before (2026-11-14 to 2026-12-24): mossy boulder woods, dressed by
`TerrainBiomeDress`.*

## Petalford

Six players, 512 × 512 m, the north bank drawn and the south bank its exact
180° turn — now on the shared kit (`group_rotation(2)`), no longer
Fiendstone's own generator. Every home-to-home walk is about 0.4 of the
original's (nearest pairs ~315-330 m, the original's ~750-790 m; the longest
~670 m, the original's ~1,660 m).

**Seat order changed:** seats alternate banks — 1 / 2, 3 / 4 and 5 / 6 face
each other across the river (the original numbered the north bank 1-3). A
two-player game on seats 1 and 2 is a fair cross-river match.

The concept is unchanged: cliff shelves stepping down to a river crossed by
three waded fords, each split between the banks' low ground; ramps are the
chokes, archers above. What changed, and why:

- **15 territories a bank, not 21.** The two rim pockets (iron-rich) are cut —
  the plateaus need their width for a Farm field and four nodes, and every
  start pocket is iron-rich already. **The pass is one territory** (a centre
  and two saddle lanes joining the plateaus, Empty as before): a lane narrow
  enough to read as a pass cannot hold a Farm field alone.
- **Start pockets are full-height beside each start** (the corners' on the map
  edge), big enough for three iron nodes and a Farm field; the originals were
  slivers.
- **The rows touch**: start on shelf, shelf on plateau or pass, plateau on low
  ground, cliffs between, no mountain bands. The low ground's top dips in the
  middle to give the Sanctum crypt its own ledge under the pass.
- **No mountain spurs between the low grounds**: the cursed vein stands in the
  bank between the west and centre low ground instead, so those two meet only
  along the river.
- **Territory types are the original's** for every surviving territory; the
  curse is **pinned** (a rotation map would re-deal it unfairly). Forest stays
  only on the west and east low ground and the plateaus.
- River 24 m wide on a gentle curve that maps onto itself under the turn;
  fords at x = −170, 0, +170, ~18 m wide; 10 m ramps.

34 territories (the original: 42).

## Redmarch

Five players (3v2), 384 × 224 m, mirrored north/south (nodes at random per
territory, as on the original; the curse is pinned). The teams' own homes are
about half as far apart as before (Hold to Hold 144 m, Bastion to Bastion
124 m); the two teams are closer still (Hold to the near Bastion 210 m, the
original's 647 m), because the middle went from eleven territories to four.
**Every home is the same walk from the Oathstone** (~110 m), as the concept
requires.

The constraint is size: five homes of ~7,400 m² and their pockets leave room
for only about ten more territories on half the ground, so:

| | Original | This map |
|---|---|---|
| Shape | blobs and Voronoi splits | three bands (west / middle / plateau) of near-rectangular territories with rough edges — irregular cells left too little compact ground for a Farm field |
| The trio (west) | homes, two cliff pockets per half, the six-territory Lowmarch | homes and ONE cliff pocket per half (the Scar, iron, one ramp); the Lowmarch is gone |
| The pair (east) | Bastions on the Highmarch, seven plateau territories per half, a tarn each | Bastions reaching the escarpment edge, ONE shared Highmarch (veilstone) on the axis between them, a tarn each |
| Escarpment | four ramps | three: one into each Bastion, one into the Highmarch |
| Middle | eleven territories and three tors | per half: the curse (pinned) beside the Oathstone and an iron-rich territory toward the edge; the Oathstone (raised Sanctum, four ramps) unchanged |
| Rim and forest | 14 m mountain rim, forest | 4 m rim, no forest — both ate Farm room |

15 territories (the original: 45). It passes every draw the kit makes, with
little to spare: there is no room left to add a territory.

## Palecap

Eight players, 384 × 384 m, mirrored on both axes (nodes mirrored to every
seat). Seats 1-4 are the mountain seats, 5-8 the field seats, as before. A
mountain seat is about as far from its own field seat as on the original
(225 m, was 230 m — the one way out is still the long way); everything else is
about half to two-thirds as far (field seats 146-258 m apart, the original's
276-429 m; mountain seats 311-519 m, the original's 697-882 m).

A quadrant is 192 × 192 m. Every version that kept the original's round
massif, the Meadow on the diagonal and Voronoi fields left the fields as 40 m
strips along the axes, which no Farm field survives, so the quadrant is laid
out in BLOCKS:

| | Original | This map |
|---|---|---|
| Mountain seat | the Crag in a round corner massif with two high pockets (Eyrie, Cairn) and a Ledge, one ramp down | the Crag in the corner, the Ledge (iron) above it up the map edge, ONE ramp from the Ledge to the West Field; a mountain shoulder seals it from the fields; the pockets are cut |
| Field seat | the Meadow on the diagonal in open fields | the Meadow beside the axis, an iron-rich edge hollow below it (one ramp), the curse above it |
| Fields | eighteen territories a quadrant | two: the West Field (veilstone) under the Ledge and the East Field (the curse, pinned) round the Barrow |
| Edge hollows | two a quadrant (iron, veilstone) | one, iron-rich, on the north and south edges; the veilstone moved to the West Field |
| Between neighbours | open fields, tors | a mountain spur along the x axis between the two Meadows; they meet round its north end, through the curse |
| Centre | a pond, Sanctum barrows | a pond, a raised Sanctum barrow in each quadrant (two ramps from the curse) |
| Forest | yes | none on claimable ground |

28 territories (the original: about 100). The territories read as rectangles
softened only by the edge noise: rounder ones cost Farm room the homes do not
have. Rounding them is the first thing to revisit if the look matters more
than the room.
