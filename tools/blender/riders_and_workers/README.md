# The riders, the Litharch and both Workers: how they are made

The Outrider, the Cataphract, the Alanthor's Litharch, the Alanthor's Worker and the Worker of Age 0,
with their painted sheets and their movements. What they are and why they look so:
[Art_Direction.md § 6.14](../../../docs/Design/Art_Direction.md).

The riders and the Litharch are the developer's own, from the page "Model review" (`page/`: a skeleton, a
mesh, two sheets and the clips of each). The Workers keep that page's Worker's movements, tool and belt; the
rest of them is the game's own Scouts, taken from bone to bone.

Made in code, with Blender 5.1 as a Python module and no window:

```
pip install bpy==5.1.2 scipy pillow
python make.py <out folder>          # all five: FBX and sheets, laid out as under Assets/, 1.5 minutes
python check_fbx.py <out folder>     # reads the files back in and lays every clip over its source
```

Copy the out folder over the project, then in Unity:

1. `Waning Border > Art > Units > Author Riders, Litharch and Workers` puts them into the prefabs,
2. `Check Riders, Litharch and Workers` takes pictures of every look and movement (`Temp/riders/`),
3. `Render Rider, Litharch and Worker Icons` draws the icons again.

| File | What it does |
|---|---|
| `unit.py` | a unit of the page as plain arrays: skeleton, mesh, clips, turns |
| `worker.py` | the page's Worker with a man's proportions, a hammer, his clips set to them |
| `dress.py` | the Scouts' clothes on his bones; fists whose wrists follow the shaft |
| `ragged.py`, `hair.py` | the Worker of Age 0: rags, tears, patches, dishevelled hair |
| `tailor.py` | the Alanthor's Worker: jacket, collar, half apron, hat |
| `face.py`, `soldier_heads.py` | the Scout's head, shaved; the game's bodies read back out of their FBX |
| `looks.py`, `riders.py`, `gear.py`, `mailtex.py` | what the riders gain: plates, mail, lances |
| `fall.py`, `w_fall.py`, `l_fall.py`, `r_fall.py` | how they die: the soldiers' fall on their bones (`page/fall.json`), the horses' own |
| `cloth.py`, `grade.py`, `to_sheets.py`, `sheet.py` | the page's colours as the game wears them, and the packing |
| `to_fbx.py`, `make.py` | the files |

**Where the colour of the player is** is the red of a page's `_m` picture, and `_Cloth.png` in the game. The
riders' cloth has a sheet of its own (512): every player gets a copy of it, and copies are never larger.

**A clip is a take of its name** (`Idle`, `Run`, `Build`...). The front is +Z, up is +Y, metres, no bone is
turned at rest; Unity must not turn anything itself (`bakeAxisConversion` off).
