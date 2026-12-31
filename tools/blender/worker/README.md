# The two Workers: how they are made

The Worker of Age 0 and the Alanthor's Worker are one man in two dresses. What they are and why they
look so: [Art_Direction.md § 6.14](../../../docs/Design/Art_Direction.md).

He is **modelled on a real human figure**, not drawn freehand: the base mesh of MakeHuman (hm08), shaped
by its own targets into a strong working man of about forty. **His build is the Spearman's** (developer:
"make it match the spearman"; a Worker of true proportions was built first and looked thin and small-headed
among the soldiers): see "His build" below. His head, forearms and hands (and the Age 0 man's shins) are
that mesh. Everything he wears is modelled on that body: each garment starts as his own surface, pushed out
as far as its cloth is thick and loose, smoothed as far as that cloth bridges his hollows, cut to its
pattern, and given its folds, seams and stitches. His skeleton and his movements are the review page's
Worker's (`../riders_and_workers/worker_bones.py`).

Each Worker comes out as the Ledger does: a full mesh of about 16,400 triangles and a second of about
6,830 under one LODGroup, a painted sheet of 2048 and a sheet of the player's cloth of 1024, both with
normal maps baked from the sculpture.

## The base human

MakeHuman's base mesh, its targets, rigs, weights and mesh tables are **CC0** (public domain): see
`LICENSE.md` and `LICENSE.ASSETS.md` in <https://github.com/makehumancommunity/mpfb2>, and the notice at
the head of its `base.obj`. Nothing of it is kept in this repository; it is read from a copy of MPFB2
(made with commit `33c2ef9a`):

```
git clone --depth 1 https://github.com/makehumancommunity/mpfb2 <somewhere>
python -I mh_extract.py <somewhere> human        # writes human/raw.pkl and human/masks.npz (100 MB, not committed)
```

## His build

`python measure_both.py` reads `Spearman.fbx` out of the project and prints the Spearman's measures beside
both Workers': the thickness of arms, thighs and shins, the size of head, fists and feet, the trunk's
width and depth height by height. What `pose.py` and `man.py` hold was set by those numbers:

| | Spearman (level 1) | Worker (Alanthor / Age 0) |
|---|---|---|
| top of him | 1.846 m | 1.840 / 1.819 |
| upper arm, half its thickness | 0.082 | 0.078 / 0.080 |
| thigh | 0.099 | 0.107 / 0.099 |
| shin | 0.069 (cuff 0.088) | 0.076 (cuff 0.111) / 0.054 (bare, wrapped) |
| foot, long and wide | 0.292, 0.140 | 0.278, 0.137 / 0.274, 0.133 |
| head with what is on it, wide | 0.284 (helmet) | 0.270 (cap) / 0.272 (hair) |

- `pose.MAN`, `pose.DETAILS`: MakeHuman's sliders and targets (a deep chest carried over his hips, thick
  arms, large hands, a thick neck, a broad jaw, a strong nose, a low brow). `python try_build.py` prints
  what each target does to the measures; `python look_head.py` draws faces to choose from.
- `pose.HEAD` (1.22): his head against a real man's, about the joint it turns on. `man.hd()` brings
  whatever is measured on a real head (hairline, cap, brows) onto his.
- `pose.R_SHAFT`: the hammer's shaft; the hammer is as much heavier as his hands are larger (`man.HK`).
- Every garment says in `man.py` how far it stands off him; `Strokes.bold` how broad its folds and seams are.

`python look_man.py <look>` draws him dressed, in clay and in seconds, beside the Spearman at one scale;
`python beside.py ragged alanthor <png>` the finished Workers beside him under one light (his sheets shown
as a match shows them, `seen.py`); `python check_touch.py <look>` says where hammer or fists go into
head, back or clothes in any clip.

## Making him

Code only, Blender 5.1 as a Python module, no window. Two cores make both Workers in about a quarter of an
hour; the largest stage needs 5 GB of memory.

```
pip install bpy==5.1.2 numpy scipy scikit-image numba xatlas pillow
python body.py                         # the man in the Worker's rest pose, his distance field, his weights (1 minute)
python build.py alanthor dense         # mesh, thin, bake, paint, pictures (5 minutes); work/out/alanthor.png
python build.py ragged dense           # the Worker of Age 0
python export.py alanthor .            # FBX and sheets into Assets/ ("." is this project; or name another folder)
python export.py ragged .
python export.py alanthor . check      # reads the FBX back in and lays every clip over its source
```

A later stage starts from what an earlier one kept (`work/`): after a change to the paint alone,
`python build.py <look> paint` is enough. `python show.py <look> <png> [rrggbb]` renders him in a player's
colour, `python lodview.py <look> <png>` both meshes as the match's camera sees them.

Then in Unity: `Waning Border > Art > Units > Author Riders, Litharch and Workers`, `Check Riders,
Litharch and Workers` (pictures in `Temp/riders/`, the Workers also from near), `Render Rider, Litharch
and Worker Icons`.

| File | What it does |
|---|---|
| `mh_extract.py` | MakeHuman's base human out of MPFB2, as plain arrays |
| `human.py` | that mesh shaped by its targets (gender, age, muscle, weight...) into one man |
| `pose.py` | the man brought into the Worker's rest pose, his fists shut round the hammer's shaft |
| `body.py` | his surface, coarse and fine; a field of distances to it; which game bone moves each place |
| `sdf.py` | solids as distance fields, what is drawn on them (folds, seams), and meshing |
| `man.py` | **the two Workers**: every garment, the hammer, the hair, and what each look is made of |
| `paint.py` | the colours of skin, cloth, leather, wool, steel, and the light painted into them |
| `lowpoly.py`, `bake.py`, `rig.py` | thinning (Blender's Decimate), unwrapping (xatlas) and baking, weights |
| `build.py` | the stages: dense, thin, bake, paint |
| `lod.py`, `export.py`, `check_one.py` | the second mesh, the game's files, the check of the FBX |
| `cyc.py`, `raster.py`, `show.py`, `lodview.py`, `shot_any.py` | pictures: Cycles for the finished man, a plain rasteriser for clay |
| `spearman.py`, `measure_both.py`, `try_build.py` | the Spearman read out of the project; his measures beside the Worker's; what a target does to them |
| `compare.py`, `look_man.py`, `look_head.py` | clay beside the Spearman: the bare man, the man dressed, faces |
| `seen.py`, `beside.py`, `check_touch.py` | a game sheet as a match shows it; the finished Workers beside the Spearman; parts that go into each other |
| `skeleton.py`, `wpaths.py` | his bones and clips from the riders' tool; where things are |

**To change his looks**, change `man.py` (shapes) and `paint.py` (colours), never the meshes. To change the
man himself, change `pose.MAN` (MakeHuman's sliders), `pose.DETAILS` (its targets) or `pose.HEAD`, then run
`body.py` again and hold him against the Spearman. **His face stays the base mesh's own**: one modelled
freehand was rejected as cartoonish.

**Painted by the Dota 2 character art guide**: darkest at his boots, lightest and strongest in colour high on
him; the player's colour on his upper body; detail where it matters, quiet elsewhere. **And with the
Spearman's hand** (measured on `Spearman_L1_Albedo.png`): broad strokes in place of fine thread, a light
from above and ahead painted into every surface, deep shade where one piece lies on another, edges rubbed
pale; weathered skin, mid-brown leather, steel that leans to blue.

**The colour of the player** is the red of a look's `cloth` sheet mask, written as `_Cloth.png`; the dyed
copy every player gets is 512 at most (`UnitPlayerColor`), so the cloth has a sheet of its own.
