# The Siege Yard's engines: how they are made

The Battering Ram, the Catapult and the Cannon, with their painted sheets. What they are and
why they look so: [Art_Direction.md § 6.10](../../../docs/Design/Art_Direction.md).

Everything is made in code, with Blender 5.1 and nothing else (no window, no add-on):

```
blender -b --factory-startup --python make.py -- Cannon <out folder> shape    # a picture of the bare shape, seconds
blender -b --factory-startup --python make.py -- Cannon <out folder> draft    # small sheets and pictures
blender -b --factory-startup --python make.py -- Cannon <out folder> full     # what the game gets: sheets and FBX, 1.5 minutes
blender -b --factory-startup --python make.py -- Cannon <out folder> again    # the sheets once more from the last full bake, 10 to 30 seconds
```

(`Ram` and `Catapult` likewise.) Copy the FBX and the eight pictures into the `Art/` folder of
the engine under `Assets/GameData/TechTree/Civs/Alanthor/Buildings/SiegeYard/Units/` (the Cannon's
is `Trebuchet/Art/`), then in Unity:

1. `Waning Border > Art > Units > Author Alanthor Siege Engines` puts them into the prefabs,
2. `Check Alanthor Siege Engines` takes a picture of every level (`Temp/siege/`),
3. `Render Alanthor Siege Engine Icons` draws the icons again.

| File | What it does |
|---|---|
| `kit.py` | the pieces: turned, bent, sawn, cut, grown and written ones, the palette, the signs of the runes |
| `engines.py` | the three engines, put together from them |
| `engine.py` | one object a part, the two sheets, the bake, the FBX, the pictures |
| `make.py` | the command above |

**A part (`with P("Name", ...)`) is one object of the FBX.** Whatever moves by itself, or is shown by
itself, has to be one: wheels, `Barrel`, `Arm`, `Beam`, `Heart`; `Level_2`, `Plate_1`, `Shot_3` and so on.
The names are what `AlanthorSiegeAuthor.cs` looks for. The front of an engine is -Y in Blender and +Z in
Unity; the export turns the meshes itself, so Unity must not (`bakeAxisConversion` off).

**The FBX names no pictures.** If it did, Unity would find the normal maps through it before they are
marked as such, and would ask whether to mark them.
