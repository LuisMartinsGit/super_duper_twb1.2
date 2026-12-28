# The curse's nodes: how their art is made

A curse node is the resource node it grew on, taken. What that looks like and why:
[Art_Direction.md § 6.12](../../../docs/Design/Art_Direction.md). There are 48, one for
each resource node (four lands, three resources, four versions,
[tools/blender/resource_nodes](../resource_nodes/README.md)), and one heart that hangs
over all of them.

Blender 5.1, no window, no add-on, one land at a time, about three minutes each:

```
blender -b --factory-startup --python nodes.py -- <out folder> Savannah      # or Forest, Citadel, Volcano
```

It writes `Cursed <Land> <Kind>.fbx`, each with its four versions, and `Cursed Heart.fbx`.
They belong in `Assets/GameData/TechTree/Border/SmallNode/Art/`. Beside this file it
brings `cursed_nodes.csv` up to date: the box every model has to fill, where its heart
hangs, and from where the curse goes out over it. Then, in Unity, `Waning Border > Art >
Cursed Nodes: Import Art And Build Sets`. That checks every model against the list and
builds one set a land in `Assets/Resources/ResourceNodes/`. Materials that are there keep
their numbers. Its report: `Temp/cursed-nodes.txt`.

**The originals are read from the project** (`ResourceNodes/Art/`: the models and the
paintings of clear weather). Were they made again, make these again too, or the taken node
no longer fits the one it covers. A new land or a new version needs its taken one: a land
without a set is drawn with the purple gem of before, and a version without a model gets
the body of another. The lists to extend are in `nodes.py` (its head) and
`CursedNodeArtPass.cs`.

| File | What it does |
|---|---|
| `nodes.py` | a node becomes a taken one: its body cut again into flat facets that remember their colour, what breaks out of it by its kind, the claws, the heart |
| `crystal.py` | the crystal: how a spire, a druse or a claw is cut, how much sky and how much of the heart's light each corner gets, and the FBX. Its head lists what a corner of the mesh carries; `TWBCurseHewn.hlsl` reads it |
| `cursed_nodes.csv` | the list the import checks against |

With `web` behind the land it writes for a page in the browser instead (`web.py`): the look
was approved there, and `TWBCurseHewn.hlsl` holds that page's numbers.

The curse's three creatures and what they shoot are made by the other scripts here:
[CREATURES.md](CREATURES.md).

`build_layer.py` and `build_crystals.py` make cursed ground:
[Art_Direction.md § 6.6](../../../docs/Design/Art_Direction.md).
