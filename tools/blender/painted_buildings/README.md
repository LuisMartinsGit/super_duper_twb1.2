# The painted buildings: how their art is made

The Fortress in eleven states (the bare ruin, the Shelter, three levels a culture) and
of Age 0 the House, the Barracks, the Watch Tower, the Temple of Ridan, the Vault of
Almiérra and the palisade. What they are and why:
[Art_Direction.md § 6.8](../../../docs/Design/Art_Direction.md).

**The look is approved. Do not retune it.** These scripts are here so that a building
can be changed when somebody asks for it, and so that the next ones are made alike.

```
python3 make.py al1 house          # these: standing, breaking, going up
python3 make.py all                # all nineteen
python3 make.py sheets             # brushwork, grounds and pictures, and the table of the lands
python3 make.py put al1 house      # copy what was made into the project
python3 check.py                   # plots, heights, depth of the base, the stones of the ruin
```

`make.py` writes to a folder of work and touches the project only when told to `put`.
For every file it says whether it is the same as the one in the project. With nothing
changed, a building comes out as it lies there, byte for byte (tried on 2026-12-25 with the
ruin, Alanthor 1, Feraldis 3, Runai 3, the Temple, the gate and the sheets). Only the House,
the Barracks and the Shelter's two clips come out one or two per cent larger, by triangles
that nobody sees: they were exported before the last change to `shapes/seez.c`.

Runs on Linux (or WSL) with gcc and Python 3.13: `pip install bpy==5.1.2 numpy scipy
opencv-python pillow`. The first run takes five minutes more: it cuts the pictures out of the
project's own packs (`Assets/Synty`, not in git) and paints the brushwork. After that a
building of Age 0 takes two or three minutes and a Fortress five to ten, on two cores.
Work lies in the system's temp folder (`TWB_WORK` puts it elsewhere, `TWB_PROJECT` names
another project).

**Names:** `site1` is the ruin, `age01` the Shelter, `al` `fe` `ru` with 1 to 3 the
cultures' Fortresses; `house barracks lookout temple vault palsection palhub palgate`.

## From a shape to the game

| Step | Script |
|---|---|
| The shape: every stone, beam and strip of cloth is a piece with a name and a material | `shapes/scene9.py` |
| Cut into stones, beams and splinters | `shapes/frac6.py` |
| Dropped in three goes, with Blender's rigid bodies | `shapes/sim6.py` |
| Cut once more, for going up | `shapes/geo8.py` |
| What can be seen of it, its shade, lamps, fires and dust: standing, breaking, going up | `stand.py`; `shapes/export9.py`, `export9b.py` |
| The files Unity reads | `pack.py`, `wear.c`; the gate's two leaves `doors.py` |

For Age 0 the middle steps are the same scripts with other plots, stones, fires and
times put in: `set/run9.py`, `env9.py`, `export_set.py`.

`put` copies `<name>.twbbuilding`, `<name>_fall.bytes` and `<name>_build.bytes` to where
they belong; Unity imports them by itself. A building it does not know yet needs a row
in `States` of `PaintedBuildingPass.cs` and the menu `Waning Border > Art > Painted
Buildings`: § 6.8, "A new one".

## Where to change what

| To change | Look in |
|---|---|
| The ruin and the Shelter | `shapes/old5.py`, parts in `kit_ol.py`; how the ruin stands inside every Fortress `old6.py` |
| Alanthor, Feraldis, Runai | `shapes/al5.py`, `fe5.py`, `ru5.py`, parts in `kit5.py`, `kit_fe.py`, `kit_ru.py` |
| The buildings of Age 0 | `age0/b_*.py`, parts in `kit0.py` |
| How few and how heavy the parts are, so that a building matches the maps | `heavy/heavy5.py` (the cultures), `heavy.py` (all others) |
| Which material is painted how | `FAM` in `paint/mapreal.py`; the brushwork itself `paint/paints.py` |
| What a land lays on a building | `MAPS` in `paint/mapreal.py`, `LAND` in `shapes/export9.py`; then `make.py sheets` |
| What breaks when | `plan` and `ORDER` in `shapes/sim6.py` |
| Where it burns, what lies about, soot | `shapes/dress6.py` |
| How it goes up | `shapes/al8.py`, `fe8.py`, `ru8.py`, the Shelter `ag8.py` |
| All of these for Age 0 | `age0/cfg0.py`, `set/cfg9.py`, `set/plan9.py` |

- A piece that looks hollow has its faces the wrong way round: `data/flips.json` lists
  the ones that get turned, by name and box.
- A fall that throws a great wheel off the plot: `shapes/seeds.py` tries other tumbles, and
  the one to keep goes into `TUMBLE` in `make.py`.
- `b_store`, `b_mine`, `b_veilmine` and `nodes0` were drawn and then dropped: the huts
  and mines at the nodes are not made here.
- `<work>/` and `<project>/` in the scripts are filled in by `make.py`, so they run from
  the folder of work, not from here.

**What every one of them has to keep** (all of it asked for by the developer, or
measured in the game):

- It stays inside its plot. A level is height and machinery, never width.
- The stones of the ruin stand where they stand, whole or damaged or in rubble.
- The base goes as deep as the steepest slope needs: 4 m for a Fortress, 3.3 m on a
  plot of 8 m, 1.75 m on one of 4 m.
- Alanthor's red columns are thick and stand on the ground. Runai's balloons are long,
  never balls. Feraldis has wheels and bellows, not a chimney in every corner.
- The player's colour is on cloth, shields, bands and a few painted panels.

`before_2026-12-25.zip` holds what was there before these buildings: the pictures of the
build menu, which are not in git, and the scripts and documents that were changed.
