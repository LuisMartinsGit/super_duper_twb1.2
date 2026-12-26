# The Farm's field: how its art is made

What grows round an Alanthor Farm, a tall crop and a low one for each of the four
lands, three versions of each; the earth in ridges they stand in, the snow on all of
it, and the stone channels that lead the mill's water through it. What they are and
why: [Age_1_Alanthor.md § The field's look](../../../docs/Design/Age_1_Alanthor.md).

They are made with the tools of the resource nodes (`../resource_nodes`: the parts,
the unwrapping, the light, the maps' own colours), so a field, a node and the ground
round both go together:

```
python3 export.py models              # 4 FBX and fields.csv (sizes, for the check at import)
python3 export.py paint               # the crops' paintings, ripe, green and under snow; one land: paint forest
python3 export.py ground              # the soil, its snow, the channels
```

then in Unity `Waning Border > Art > Farm Fields: Import Art And Build Sets`.

Needs what the resource nodes need (their README); a run takes a minute. The lands go
by their maps in here: `yiel` = Savannah, `forest` = Forest, `citadel` = Citadel,
`hollow` = Volcano.

| File | What it does |
|---|---|
| `crops.py` | the shapes: every plant, a few lines each, near and far; `FIELD`: which land grows what. With every part goes where it hangs on its plant and when it begins to come: the game lets it grow by that |
| `ready.py` | lays a land's crops out on one picture, with the light on them |
| `colour.py` | their colours, ripe and green, and the snow |
| `soil.py` | eight ridges a metre apart, as a picture that repeats, and four metres of a channel |
| `export.py` | all of it as the game takes it |

WHERE a plant stands is the game's business: `FarmFieldLayout.cs` lays the rows, and
`FarmSoil.shader` the ridges and channels, by the same numbers (`FarmCropField.asset`).
Where the channels begin is where the mill has its sluices
(`../painted_buildings/economy/farm.py`, `SLUICE`).
