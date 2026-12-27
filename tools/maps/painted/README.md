# Painted maps: how Highfold and Moatwatch are made

What they look like and why: [Highfold.md](../../../docs/Design/Maps/Highfold.md),
[Moatwatch.md](../../../docs/Design/Maps/Moatwatch.md), § The look. The folder makes each
map's **kit** (textures and meshes, beside the scene) and its **plan** (where everything goes,
under `tools/maps/<map>/`) from the layout that is already there; it never changes the layout.

`<map>` is `highfold` or `moatwatch`. In this order, from the project's root:

```
python tools/maps/painted/grounds.py <map>      # the sixteen grounds, their relief, the roads' dirt
python tools/maps/painted/leaves.py <map>       # the leaves' sheet
blender -b --factory-startup --python tools/maps/painted/models.py -- <map>   # rocks, trees, undergrowth, ruins (FBX) and kit.csv
python tools/maps/painted/plan.py <map>         # masks, paint, water, minimap, trees.csv, works.csv, overview.png
python tools/maps/painted/check.py <map>        # is everything solid on blocked ground, and does it meet the ground
```

Python needs numpy, scipy and Pillow; Blender is 5.1. Then, in Unity,
`Waning Border > Maps > <Map>: Dress Terrain (…) + Bake Lobby`.

- `maps.py` is the table of maps: size, folders, water level.
- Some meshes and leaf cards come from Fiendstone Pass's kit, in this map's colours.
- `overview.png` in the plan is the quickest look at a change. The game does not read it.
- After a change to a map's `layout.py`, run `plan.py` and `check.py` again and dress the map.
- **Look at the lobby picture after a bake.** Baked right after a script reload it has come out
  washed out, with black trees. Bake it again.
- To see a map in a match: play mode, `Waning Border > Debug > Screenshot Probe: Launch (…)`, then
  `Shoot List` with the views in `Temp/shots.txt`.
