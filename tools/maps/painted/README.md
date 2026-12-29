# Painted maps: how Highfold, Moatwatch and the wild lands are made

What they look like and why: [Highfold.md](../../../docs/Design/Maps/Highfold.md),
[Moatwatch.md](../../../docs/Design/Maps/Moatwatch.md),
[Trine_Hollow.md](../../../docs/Design/Maps/Trine_Hollow.md) and
[Compact_Maps.md](../../../docs/Design/Maps/Compact_Maps.md), § The look. The folder makes each
map's **kit** (textures and meshes, beside the scene) and its **plan** (where everything goes,
under `tools/maps/<map>/`) from the layout that is already there; it never changes the layout.

`<map>` is `highfold` or `moatwatch`, or one of the wild lands: `sallowmere`, `palecap`,
`redmarch`, `petalford`, `trine_hollow`. In this order, from the project's root:

```
python tools/maps/painted/grounds.py <map>      # the sixteen grounds, their relief, the roads' dirt
python tools/maps/painted/leaves.py <map>       # the leaves' sheet
blender -b --factory-startup --python tools/maps/painted/models.py -- <map>   # rocks, trees, undergrowth, ruins (FBX) and kit.csv
python tools/maps/painted/plan.py <map>         # masks, paint, water, minimap, trees.csv, works.csv, overview.png
python tools/maps/painted/check.py <map>        # is everything solid on blocked ground, and does it meet the ground
python tools/maps/painted/preview.py <map> <picture.png> x z [distance] [pitch] [yaw]    # wild lands: a view as the game's camera has it
```

Python needs numpy, scipy and Pillow; Blender is 5.1. Then, in Unity,
`Waning Border > Maps > <Map>: Dress Terrain (…) + Bake Lobby`.

- **The wild lands' own files** are `wild_grounds.py`, `wild_leaves.py`, `wild_models.py` and
  `wild_plans.py`; the scripts above call them. `wild_plans.py` also holds each land's look (its
  grounds, materials, colours, what wears what) and writes it to `look.json` in the plan's folder.
  `TerrainWildsPass` in Unity and `preview.py` both read that file.
- **A ground's tile must hold nothing wide and nothing bare** (`wild_grounds.py`): whatever is as wide as
  a part of the tile, and every brown spot on green, is seen again in the next tile, and the land shows
  its squares. `clumps()` is noise without its wide swells, `grown()` lets grass grow over a turf's bare
  spots.
- **What a wild land can ask for besides trees and rocks** (`wild_plans.py`): `old_floor()` lays old
  paving round the middle of a Sanctum's hill, broken up towards the rim; `crystal()` is the material one
  looks into (`TWBCitadelCrystal.shader`; its light inside stays off: only the Sanctum's crystal has one);
  the `Pebbles` model lies on open ground, too low to stop anyone, and wears a rock on which nothing grows
  (`BARE`: under the turf that creeps over other rocks a loose stone looked like green glass). `flowers()`
  makes tufts with flowers on stalks. A ground with `water` is a pool lying on the land: still, and it
  mirrors the sky (`Water/TWBWetGround.hlsl`).
- **Where two grounds meet, a cover both have goes through** (a track, the mud of a ford: the same picture
  in the same place of both lists of covers); any other gives way along the seam.
- **A river needs its current** after its bed has changed: `python tools/maps/water_flow.py <map>`.
- Broken Oath's old paving is made on its own: `python tools/maps/broken_oath/old_paving.py`.
- **`preview.py` shows both sides of a face.** A mesh with its faces turned inside out looks right there
  and black in the game.
- `shapes.py` is what the models share: meshes, export, trees, masonry.
- `PAINTED_OUT=<folder>` puts the kit there instead of beside the scene, for trying things out.
- `maps.py` is the table of maps: size, folders, water level.
- Some meshes and leaf cards come from Fiendstone Pass's kit, in this map's colours.
- `overview.png` in the plan is the quickest look at a change. The game does not read it.
- After a change to a map's `layout.py`, run `plan.py` and `check.py` again and dress the map.
- **Look at the lobby picture after a bake.** Baked right after a script reload it has come out
  washed out, with black trees. Bake it again.
- To see a map in a match: play mode, `Waning Border > Debug > Screenshot Probe: Launch (…)`, then
  `Shoot List` with the views in `Temp/shots.txt`.
