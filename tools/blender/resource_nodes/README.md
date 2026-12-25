# The resource nodes: how their art is made

48 nodes (four lands, three resources, four versions), their ground and four
weathers, for `Assets/GameData/TechTree/ResourceNodes/Art/`. What they are and why:
[Art_Direction.md § 6.7](../../../docs/Design/Art_Direction.md).

They are painted with the maps' own grounds and rocks, so a map whose paintings
change can have its nodes painted again:

```
python3 unity_export.py models                     # 12 FBX and nodes.csv (sizes, for the check at import)
python3 unity_export.py paint                      # the paintings and their weathers; one land: paint forest
python3 unity_export.py beds                       # the ground under them
```

then in Unity `Waning Border > Art > Resource Nodes: Import Art And Build Sets`.

Runs on Linux (or WSL) with gcc and Python 3.13: `pip install bpy numpy scipy numba
opencv-python`. About half a minute a set for the light, once; it is kept in the
system's temp folder (4.5 GB for all, `TWB_WORK` puts it elsewhere).

The lands go by their maps in here: `yiel` = Savannah, `forest` = Forest,
`citadel` = Citadel, `hollow` = Volcano.

| File | What it does |
|---|---|
| `kits.py` | the shapes: every node, a few lines each; `geo.py` the stones, crystals, leaves, jars and logs they are put together from |
| `atlas.py` | cuts away what the ground hides and lays the four versions of a set out on one picture |
| `skin.py`, `bake.c`, `more.c` | what lies at each spot of the picture, how much light and sky gets there, the maps' rock, stone and leaf rules |
| `paint.py` | the colours of each land |
| `weather.py` | rain, snow, dust and ash over a painted node, and when each spot is reached |
| `ground.py`, `bed.py` | the maps' grounds, and the bed a node lies on |
| `light.py` | the game's light and colour table |
| `unity_export.py` | all of it as the game takes it |

A new land: its name in `LANDS`, three functions in `kits.py`, its rules in
`paint.py` and `ground.py`, its name in `unity_export.py`; in Unity the end of
`NodeLand` and the lists in `ResourceNodeArtPass.cs`.
