# Alanthor's production buildings: how their art is made

Garrison, Archery Range, Royal Stable and Siege Yard, three levels each. What they are
and why: [Art_Direction.md § 6.8](../../../../docs/Design/Art_Direction.md). They follow
the Alanthor Fortress in shape, colour and paint, and go through the same tools
([../README.md](../README.md)); only their shapes, plans and settings are here.

**The look is approved (2026-12-26). Do not retune it.** These scripts are here so that a
building can be changed when somebody asks for it.

```
python3 production.py garrison1 range2     # these: standing, breaking, going up
python3 production.py all                  # all twelve
python3 production.py check all            # plots, heights, depth of the base
python3 production.py put all              # copy what was made into the project
python3 hangs.py garrison3,range3          # does anything hang in the air after a fall?
python3 tumbles.py range3 "Great target" 3 4 5     # where a thing comes to rest in other falls
```

Same needs as `../make.py` (Linux or WSL, gcc, `pip install bpy==5.1.2 numpy scipy
opencv-python pillow`). A building takes three to four minutes, two at a time on two
cores. The project's texture packs are not needed: every colour comes from
`shapes/look.py`.

**Names:** `garrison`, `range`, `stable` and `siegeyard`, each with 1 to 3.

## Where to change what

| To change | Look in |
|---|---|
| A building's shape | `shapes/garrison.py`, `archery.py`, `stable.py`, `siege.py`: one function a part, `L` is the level |
| The parts all of them share: tiled roofs with toothed eaves, red posts, stone courses, gears, pipes, coils, banners | `shapes/kit.py` |
| Arches, bows, horses, the ram, the trebuchet, the hoist, chimneys | `shapes/parts.py` |
| How a material is painted | `shapes/look.py` |
| What breaks first, where it burns, what falls in one piece | `settings.py` |
| Which of its possible falls it takes | `TUMBLE` in `production.py` |
| In what order it goes up | `TIMES` in `plan.py` |
| How the Fortress tools are fitted to an 8 m plot | `env.py`, `gather.py` |
| Where the Garrison's shots leave from | its row in `States` of `PaintedBuildingPass.cs`: the axis of the gun turret |

Metres; x to the right as one looks at the front, y to the back, z up. A piece belongs
to a `group`, and the group's name is what `settings.py` and `plan.py` go by: a new
group needs a line in `TIMES`.

## What every one of them keeps

- **8 x 8 m**, never higher than 9 m, a base 3.3 m deep. `production.py check all` measures it.
- **A level is height and machinery**, never a wider plot.
- **The Garrison stands on the plan of the Age 0 Barracks**: the hall at the back, the
  three old stones as its door, the yard with its gate, and in it the sparring figures,
  the ring, the rack, the drum, the bench, the fire and the standard, each in its place.
- Asked for by the developer: **no parts of a palisade, no unfinished timber, no modern
  crane, no carousel, no factory roof.** Wood is lacquered, walls are dressed stone, a
  roof is black tile with a toothed gold eave. There is no raw timber in `look.py`.
- **Look at every change on the savannah too.** Its dust and warm light turn a brown pipe
  into a pole, a long kerb into a log, a tall smooth stone or a large gold face into
  planks. So pipes are iron, the lanes are parted by flat paving, the Garrison's old door
  stones are cracked, and no large face is gold.
- At most 32 moving parts and 24 lamps.
- Nothing hangs in the air when it is damaged: what loses its footing falls with it
  (`settings.py`).
