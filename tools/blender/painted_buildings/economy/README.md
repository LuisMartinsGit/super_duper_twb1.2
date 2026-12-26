# Alanthor's Guild, Mine, Veilstone Mine, Farm and Market: how they are made

Three levels each, the Market one. What they are and why:
[Art_Direction.md § 6.8](../../../../docs/Design/Art_Direction.md). They are broken and built by
the Fortress's own tools (the folder above); their shapes and their paint are made here.

```
python3 make.py guild1 mine3       # these: standing, breaking, going up
python3 make.py all                # all thirteen, a good minute each
python3 make.py stand farm2        # only as it stands, when nothing but the shape is being tried
python3 make.py check              # plots, heights, bases, and every version of every node
python3 make.py put all            # copy what was made into the project
```

Needs what `../make.py` needs, but none of the texture packs: how these buildings are painted
stands in `look.py`, in the numbers of the finished Fortress. The first run takes three minutes
more. With nothing changed a building comes out as it lies in the project, byte for byte.
Work lies in `twb-economy` in the system's temp folder (`TWB_ECONOMY` puts it elsewhere).

## Where to change what

| To change | Look in |
|---|---|
| A building | `guild.py`, `mine.py`, `veilmine.py`, `farm.py`, `market.py`; what they share `goods.py`; Alanthor's parts `kit.py` |
| Which material is painted how | `look.py` |
| What stays, what falls in one piece, where it burns | `clip/cfg_eco.py` |
| What comes down when, and that nothing hangs in the air | `plan_` in `clip/breakit.py` |
| When each part of it goes up | `TIMES` in `clip/rise.py`: a group without a time there stops the run |
| The files Unity reads | `bake.py`, `clip/packit.py`, `clip/risepack.py` |

## What they have to keep

- **The Guild and the two mines fit every node.** A node has four versions in each of four lands;
  supplies stand at any quarter turn, iron and veilstone at any angle. For supplies only the
  middle is free in all of them, for iron the four corners and everything above two metres. For
  veilstone it is the four corners, what lies farther out than 1.5 m from 2.5 m up, and everything
  above three and a half metres: that is why it has a mine of its own. `check` puts each
  one into the building at every turn: nothing may reach into it by more than 20 cm.
- **They open to the front left**, where a match is looked at from: the Guild's garden, the
  Farm's sails, the Market's stalls. Their pictures in the build menu are taken from there too
  (`Open` in `PaintedBuildingIcons.cs`).
- **Nothing looks like raw timber.** Brass does, in the shade: pipes are iron, wheels and rods
  are gold, and only the coils are copper.
- What the README above asks of every building: inside its plot, height and machinery instead
  of width, never taller than the Fortress of the same level, a base 1.75 m deep on 4 m (the
  Market's 2.5 m), thick red columns that stand on the ground.
