# Highfold (2026-10-18; mountains lowered 2026-10-19)

Eight players, 768 × 768 m. Four players start in the mountains, four in the open fields.

Source: `tools/maps/highfold/layout.py` (the plan; every shape, territory,
ramp and type in it), built into the scene by `Waning Border > Maps > Build +
Bake Highfold` (`Assets/GameSystems/Editor/MapBuilderHighfold.cs`, over
`MapBuilderFromLayout` with `LayoutMapStandardSpec`). The plan images are
`tools/maps/highfold/preview.png` (annotated: types tinted, areas, homes,
walking distances, checks) and `natural.png`.

## Layout

**Mirrored across both axes** (the south-west quadrant is authored, two
seats per quadrant), so node layouts match per kind of seat. The centre is a
pond, so nothing straddles an axis.

| Per quadrant | What | Type |
|---|---|---|
| Crag (seats 1-4) | a valley in the corner massif, two levels up | Start |
| Eyrie, Cairn | high pockets off the crag, one ramp each | Normal, Normal + iron |
| Ledge | below the crag; its **one ramp is the only way out** to the fields | Normal |
| Meadow (seats 5-8) | in the open fields: no cliffs, no chokes | Start |
| Two edge hollows | between the massifs, one ramp each | Iron rich, Normal + veilstone |
| Barrow | round the pond, two ramps | Sanctum |
| The fields | 18 small territories, richest toward the centre | Veilstone rich and Iron rich nearest the pond, Normal + veilstone around, Normal / Normal + iron / Empty toward the massifs |

The mountain seats are the safest ground on the map and the poorest; the
field seats start beside the rich centre and have to hold it in the open.

## Rules the map uses

- **Drawn with the shared kit** (`tools/maps/layoutkit.py`, 2026-10-18):
  `layout.py` only places shapes, territories, ramps and types; the kit
  folds the canonical part onto every seat, builds the heights (levels a
  cliff apart, ramps, rolling ground, mountains, water), and checks every
  territory is reachable on foot, borders another territory (or it could
  never be claimed), sits in the claim graph of every home, and has room
  for its nodes under the node rules (start clearing, home band, border
  band, inset, spacing — replayed from `TerritoryResources`). `layout.py`
  writes `natural.png` and `preview.png`; `--export` also writes the
  heights, masks and `layout.json` the builder reads.
- **Cliffs** are height steps steeper than the walk limit; **ramps** are
  16 m slopes. Mountains are covered by no territory outline (unclaimable)
  and carry NoWalk paint — that paint, not their height, is what makes them
  impassable.
- **Mountains are a third as high (2026-10-19)**: the original mountain
  profile — base, dome and ridge noise — kept whole, with its relief over
  the ground around it scaled by 1/3 (`ground + (old - ground) / 3`, noise
  included), so every peak and trough keeps its place and proportion: the
  same ruggedness, squashed vertically. Never less than a few metres over
  the ground at their foot; their NoWalk paint and the missing territory
  outline, not their height, keep them impassable and unclaimable. The
  model is in `layoutkit.py` (`MTN_BASE` / `MTN_DOME` = the original
  profile, `MTN_SCALE`, `MTN_MIN`); the run prints old and new relief.
- **Forest** is decoration (Regions.md § Region kinds): clumps at mountain
  and cliff feet and by water, never on a ramp's approach, a ford, a home,
  a pocket or a Sanctum; the kit thins it until nothing is cut off.
- **Territory types are authored**, the same for every seat
  (Territory_Claims.md § 11). The poor, defensible ground is Normal / Normal
  + iron / Empty; the rich ground is Normal + veilstone, Iron rich, Veilstone
  rich (the curse — re-dealt each match by `randomizeCurseTerritories` as one territory and its three mirror images, so every seat faces the same curse)
  and the Sanctums. Territories are kept small (homes about 9-11k m², the
  rest mostly 2-6k m²; exact areas are on the preview).
- **Sanctums** carry the Sanctum crystal landmark (Art_Direction.md § 6.5)
  and count toward dominion (Territory_Claims.md § 7, § 11.4).

## Verified

See the end of this file once the headless runs are in.

## The look: autumn in the highlands (2026-12-27)

Two kinds of ground, so that a glance says whose seat one is looking at:

- **The open fields are harvest land**: golden turf, stubble in broken strips,
  late meadow, trodden ways between the seats. The grass stands thick enough to
  be seen from the farthest zoom (2026-12-28). Stubble never fills a neat round
  field, which would read as a player's Farm.
- **The massifs are grey crag** with olive turf, bilberry, gold larch and dark
  fir. **Snow lies on the summits alone**, where nobody can walk.
- **"Forest" (`forest.png`) is copses of golden broadleaf trees and firs**, on
  fallen leaves. The gold stays in the crowns: orange on the ground means fire
  ([Art_Direction.md](../Art_Direction.md) §6.3).
- **What people left**: cairns on the outcrops in the fields, a steading's walls
  in some copses, a fallen beacon on each massif.
- **The Sanctum barrows are old flags**, broken by turf; the pond is painted water
  that comes alive in a match ([Sky_And_Weather.md § 6](../Sky_And_Weather.md)).
- **Resource nodes wear snow only where the ground has it** (`asOnTheGround` in
  `ResourceNodeVisual.asset`).

It was a snowfield until then.

### How it is dressed

One editor pass, `TerrainHarvestPass` (`Waning Border > Maps > Highfold: Dress Terrain (autumn highlands)`,
or `… + Bake Lobby`), which every rebuild of the map runs. Its design is data:

| What | Where |
|---|---|
| The kit: textures, meshes, materials, tree prefabs, `Harvest Works.prefab`, `Harvest Ground.asset` | `Harvest/` in the map folder |
| The plan: every tree, rock and ruin, the undergrowth per cell | `tools/maps/highfold/harvest/` |
| What makes both from the layout, and checks them | `tools/maps/painted/` (its README) |
| The shaders | `Assets/Shaders/Citadel/`, and `Savannah/` for the water |
| The tools it shares with the other painted maps | `Assets/GameSystems/Editor/PaintedMapKit.cs` |

- **It never writes the NoWalk layer** and refuses to save if a single NoWalk
  texel would change. Nothing it places carries a collider, so everything solid
  stands on ground that was blocked already (`tools/maps/painted/check.py`).
- **Everything is placed for this layout.** After a change to the terrain in
  `layout.py` the plan has to be made again.
