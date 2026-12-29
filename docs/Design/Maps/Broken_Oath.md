# Broken Oath (2026-10-18; mountains lowered 2026-10-19)

Five players, 768 × 448 m (rectangular, `TerrainSpec.SizeZ`), built for **3 v 2**.

Source: `tools/maps/broken_oath/layout.py` (the plan; every shape, territory,
ramp and type in it), built into the scene by `Waning Border > Maps > Build +
Bake Broken Oath` (`Assets/GameSystems/Editor/MapBuilderBrokenOath.cs`, over
`MapBuilderFromLayout` with `LayoutMapStandardSpec`). The plan images are
`tools/maps/broken_oath/preview.png` (annotated: types tinted, areas, homes,
walking distances, checks) and `natural.png`.

## Layout

**Mirrored north/south only**; the two teams are not mirrors of each other.
The balance is numbers against ground (a design call, 2026-10-18):

| Side | Seats | What | Types |
|---|---|---|---|
| The three (west) | 1-3 | open low ground, homes close together; two one-ramp cliff pockets each half | Start; Crook (Normal), Scar (Normal + iron); the Lowmarch mostly Normal / Normal + iron, one Normal + veilstone |
| The two (east) | 4-5 | the **Highmarch**, a plateau above an escarpment with **four ramps up**; a private Tarn pocket each; more safe ground per player | Start; Tarn (Normal); the Highmarch Normal / Normal + iron / Empty, one Normal + veilstone at the back |
| The middle | — | low, open and rich, with the **Oathstone** on the axis (a raised Sanctum, four ramps) | Veilstone rich, Iron rich, Normal + veilstone |

Walking distance from every home to the middle is the same for both teams.
Node layouts are not mirrored by the engine on this map (it mirrors only maps
symmetric on both axes), so node spots are random within each territory;
the types are as above for every seat of a team. The lobby's team
assignment is the players' (Teams.md): the map intends seats 1-3 against
4-5.

**The curse is pinned** to the two Veilstone rich territories in the middle
(`RegionSeedMarker.CurseStaysHere`, `pinCurse` in layout.json). This map is
mirrored on one axis only, so `randomizeCurseTerritories` would deal the
curse to two RANDOM territories — in testing it landed on the Oathstone and on
one north-side territory, favouring the south seats. Pinned, both curse
territories sit on the axis between the teams, mirrored north/south.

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
  rich (the curse — pinned on this map, see above)
  and the Sanctums. Territories are kept small (homes about 9-11k m², the
  rest mostly 2-6k m²; exact areas are on the preview).
- **Sanctums** carry the Sanctum crystal landmark (Art_Direction.md § 6.5)
  and count toward dominion (Territory_Claims.md § 7, § 11.4).

## Verified

See the end of this file once the headless runs are in.

## The look: pine under heavy snow (2026-12-25)

One winter over the whole map, and still two kinds of ground, so that a glance
says which side of the escarpment one is on. The rules:

- **The low moor lies in wind-carved drifts.** Dead heath sticks out of the
  thin places, frozen earth shows where the wind has swept. Homes, ramps and
  the ways between them are trodden.
- **The Highmarch is deep, crusted snow**, paler than the moor. Its two tarns
  are frozen: dark green-grey ice, which is walked on like any ground. The ice
  is never cyan, because cyan means veilstone.
- **The Oathstone is swept down to its flags**, so the Sanctum's crystal stands
  on the one dark floor of the map. The flags are Fiendstone Pass's old paving in
  slate, with snow in the joints and wind-blown drifts over nearly half of them
  (2026-12-28, `tools/maps/broken_oath/old_paving.py`).
- **"Forest" (`forest.png`) is pines bowed under snow**, on bare needle litter;
  the mountains carry them too. They stand only on ground nobody can walk on.
- **Cliffs are split slate**, dark, with snow on every ledge. Along their brinks
  hang cornices with icicles, and frozen falls under the tarns and on the
  escarpment. **A cornice ends where a ramp begins**, so the ways up show from
  afar.
- **No bare or dead trees**: those mean Blighted ground
  ([Art_Direction.md](../Art_Direction.md) §6.3).

### How it is dressed

One editor pass, `TerrainWinterPass` (`Waning Border > Maps > Broken Oath:
Dress Terrain (pine and snow)`, or `… + Bake Lobby`), which every rebuild of
the map runs. Its design is data, exported from a Blender scene:

| What | Where |
|---|---|
| The kit: textures, meshes, materials, tree prefabs, `Winter Brinks.prefab`, `Winter Ground.asset` | `Winter/` in the map folder |
| The plan: every pine and piece of slate, the snow and ice along the brinks, the heath per cell | `tools/maps/broken_oath/winter/` |
| The shaders (pine; slate, lying snow and ice) | `Assets/Shaders/Winter/` |
| The tools it shares with Fiendstone Pass and Forgefall | `Assets/GameSystems/Editor/PaintedMapKit.cs` |

- **It never writes the NoWalk layer** and refuses to save if a single NoWalk
  texel would change, so walkability is what the layout says. Nothing it places
  carries a collider.
- **Everything is placed for this layout.** After a change to the terrain in
  `layout.py` the plan has to be made again.
- **The ground is a `PaintedGround`** ([Fiendstone_Pass.md](Fiendstone_Pass.md)
  § How it is dressed): the moor is its first land, the Highmarch its second.
  This map uses the **eighth cover** (`Land.extra`), which mask B's alpha lays
  over all others: the flags below, the ice above. A map that uses it has no
  snow depth and no lava in that channel.
- **4,032 pines and 2,439 pieces of slate are terrain trees**, so the curse's
  crystal closes over them. Pines have three levels of detail and slate two:
  a kit mesh named `<kind> far` or `<kind> farthest` is used from afar, on any
  painted map.
- **The brinks are placed meshes** in blocks of 64 m (`Winter Brinks.prefab`,
  133,000 triangles); the curse climbs them in the shader (keyword `_BRINKS`).
- **The snow is kept under the glare.** The game blooms what is brighter than
  about 0.8 and warms its highlights, so the grounds are baked a little darker
  and bluer than snow is. Raising a cover's `brightness` on `Winter Ground`
  brings the glare back, and it washes out the units.
- **What faces away from the sun is lit by the snow**: `Light From The Snow…`
  on the materials and `bounce` on `Winter Ground`.
- **Materials are hand-tuned**: the pass writes a material's numbers only when
  it makes it.
- **The minimap** is the painted `Broken Oath Minimap.png` (north up,
  Read/Write on), darker than the snow so that every player's dots show.
  **The lobby's pictures** (`Broken Oath: Bake Lobby`) are taken with a little
  over half a match's light, or the territory lines would be lost on the snow
  (`PaintedMapKit.LobbyLight`).

### Verified (2026-12-25)

- The saved terrain read outside Unity: no height sample changed, the NoWalk
  layer is the committed one texel for texel, all 272,256 walkable cells are
  the same.
- Squads walked up and down all 14 ramps; no step of theirs was on a blocked
  cell.
- In a match: the curse closes over pines, slate and cornices; roads, borders
  and buildings lie on the painted ground; all five player colours read on the
  snow; the fog of war covers it; no error in the log.
- The map rebuilt from its layout comes out the same. Fiendstone Pass and
  Forgefall, dressed again with the shared tools, are unchanged.

*Before (2026-11-14 to 2026-12-25): an autumn heath of rust grass and red
sandstone, dressed by `TerrainBiomeDress`. Redmarch, the compact map drawn after it, is the canyon.*
