# The riders and the Litharch: how they are made

The Outrider, the Cataphract and the Alanthor's Litharch, with their painted sheets and their movements;
and the skeleton and the movements of the two Workers. What they are and why they look so:
[Art_Direction.md § 6.14](../../../docs/Design/Art_Direction.md).

The riders and the Litharch are the developer's own, from the page "Model review" (`page/`: a skeleton, a
mesh, two sheets and the clips of each). **The Workers themselves are made by [`../worker`](../worker/README.md)**,
sculpted on a real human figure with the Spearman's build; from here they take only the page's Worker's bones and clips
(`worker_bones.py`), the FBX writer and the sheets' colours.

Made in code, with Blender 5.1 as a Python module and no window:

```
pip install bpy==5.1.2 scipy pillow
python make_riders.py <out folder>   # the three: FBX and sheets, laid out as under Assets/, a minute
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
| `worker_bones.py` | his skeleton and clips for `../worker`: `worker.py`'s, with wrists that follow the shaft |
| `dress.py`, `face.py`, `soldier_heads.py` | what the wrists are measured on: the Scouts' hands, read back out of their FBX |
| `looks.py`, `riders.py`, `gear.py`, `mailtex.py` | what the riders gain: plates, mail, lances |
| `fall.py`, `w_fall.py`, `l_fall.py`, `r_fall.py` | how they die: the soldiers' fall on their bones (`page/fall.json`), the horses' own |
| `cloth.py`, `grade.py`, `to_sheets.py`, `sheet.py` | the page's colours as the game wears them, and the packing |
| `to_fbx.py`, `make_riders.py` | the files |

**`make.py` is not this tool's any more.** It is the first version, which also put the first, rejected Workers together
from the Scouts' pieces; the scripts it needs for them are gone, so it stops at once. Delete it.

**Where the colour of the player is** is the red of a page's `_m` picture, and `_Cloth.png` in the game. The
riders' cloth has a sheet of its own (512): every player gets a copy of it, and copies are never larger.

**A clip is a take of its name** (`Idle`, `Run`, `Build`...). The front is +Z, up is +Y, metres, no bone is
turned at rest; Unity must not turn anything itself (`bakeAxisConversion` off).
