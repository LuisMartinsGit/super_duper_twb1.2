# Moatwatch (2026-10-18; fords and mountains revised 2026-10-19)

Four players, 512 × 512 m. Each player starts in a corner keep behind a moat; two fords lead out to one big open middle.

Source: `tools/maps/moatwatch/layout.py` (the plan; every shape, territory,
ramp and type in it), built into the scene by `Waning Border > Maps > Build +
Bake Moatwatch` (`Assets/GameSystems/Editor/MapBuilderMoatwatch.cs`, over
`MapBuilderFromLayout` with `LayoutMapStandardSpec`). The plan images are
`tools/maps/moatwatch/preview.png` (annotated: types tinted, areas, homes,
walking distances, checks) and `natural.png`.

## Layout

**Mirrored across both axes**: the south-west quadrant is authored and the
other three are its mirror images, so `TerritoryResources.MirrorPartners`
lays the same nodes for every seat. Nothing straddles an axis (the centre is
a rock tor).

| Per quadrant | What | Type |
|---|---|---|
| Keep | the home, inside the moat | Start |
| Two garths | small territories inside the moat, against the map edges | Normal, Normal + iron |
| Two fords | waded water across the moat, facing the middle. **No territory of their own** (2026-10-19): each ford is split down the middle, the inner half part of the Keep and the outer half part of the expanse territory across it, so the keep BORDERS the expanse and claims cross where armies wade | — |
| Barrow | a raised mound (one level up), two ramps | Sanctum |
| The expanse | 11 small territories outside the moat: poor by the moats and along the edges, rich toward the centre | Normal / Normal + iron near the moat; Normal + veilstone and Iron rich in the middle ring; Veilstone rich round the tor |

The moat is deep water (unclaimable, impassable) except at the fords, which
sit just under the surface (`WaterPlane.wadeDepth`) — armies wade them,
nothing is built in them. Holding the keep is easy: two 20 m crossings.
Everything worth having is outside.

**Why the fords are not territories (2026-10-19).** A ford is water, so
nothing can be built in it; a territory nobody can build in cannot be held
(its meter only fills while an army stands on it), and the fords are the
only way out of the keep — a neutral strip there made conquering the rest of
the map hang on two unholdable slivers. Now the keep and the field beyond
each own half of every crossing and border each other directly. The kit's
`Plan.wade_paint` draws a ford like this (`ford_paint`, a territory of its
own, is only for wide shallows meant to be held and built on — Yiel
Lymwérra's bay).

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
  + iron; the rich ground is Normal + veilstone, Iron rich, Veilstone
  rich (the curse — re-dealt each match by `randomizeCurseTerritories` as one territory and its three mirror images, so every seat faces the same curse)
  and the Sanctums. Territories are kept small (homes about 9-11k m², the
  rest mostly 2-6k m²; exact areas are on the preview).
- **Sanctums** carry the Sanctum crystal landmark (Art_Direction.md § 6.5)
  and count toward dominion (Territory_Claims.md § 7, § 11.4).

## Verified

See the end of this file once the headless runs are in.

## The look: water-meadows (2026-12-27)

Green and wet, with two kinds of ground:

- **Inside the moats** the garths are deep green turf with moss and willow litter:
  quiet ground.
- **The expanse** is brighter meadow with buttercups and sedge, and trodden ways
  from ford to ford. Its grass stands thick enough to be seen from the farthest
  zoom, and **flowers stand in it** (2026-12-28): buttercups in drifts on the expanse, daisies in the
  short turf of the garths. Loose stones lie at the fords and under the crags.
- **The moats are painted water**, alive in a match and running from one side of the map to the
  other ([Sky_And_Weather.md § 6](../Sky_And_Weather.md)), with reeds, lily pads and muddy banks. **A ford
  is pale and stony, deep water is dark blue**, so the crossings show from afar.
- **"Forest" (`forest.png`) is willows near the water and alders away from it.**
- **What people left**: a round watchtower or its stump on the outcrops, turned
  to the moat it watched; the shell of a keep and its curtain wall on the central
  tor; piers of the old bridges in the deep water beside the fords.
- **The Sanctum barrows are old flags**, broken by turf.

It was a plain green pasture until then.

### How it is dressed

One editor pass, `TerrainFenPass` (`Waning Border > Maps > Moatwatch: Dress Terrain (water meadows)`,
or `… + Bake Lobby`), which every rebuild of the map runs. Its design is data:

| What | Where |
|---|---|
| The kit: textures, meshes, materials, tree prefabs, `Fen Works.prefab`, `Fen Ground.asset` | `Fen/` in the map folder |
| The plan: every tree, rock and ruin, the undergrowth per cell | `tools/maps/moatwatch/fen/` |
| What makes both from the layout, and checks them | `tools/maps/painted/` (its README) |
| The shaders | `Assets/Shaders/Citadel/`, and `Savannah/` for the water |
| The tools it shares with the other painted maps | `Assets/GameSystems/Editor/PaintedMapKit.cs` |

- **It never writes the NoWalk layer** and refuses to save if a single NoWalk
  texel would change. Nothing it places carries a collider, so everything solid
  stands on ground that was blocked already (`tools/maps/painted/check.py`).
- **Everything is placed for this layout.** After a change to the terrain in
  `layout.py` the plan has to be made again.
