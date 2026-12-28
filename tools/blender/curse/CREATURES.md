# The curse's creatures: how they are made

Three of them, after the concept sheet of 2026-12-27
([concept/creatures_2026-12-27.png](concept/creatures_2026-12-27.png)). The sheet decides
how they look; the game keeps its own names.

| On the sheet | In the game | What it does |
|---|---|---|
| Prismatic Skitterer | Crystalling | small and fast, two scythes, deadly in numbers |
| Chrystalline Lancer | Veilstinger | one lance of crystal, shoots from very far, breaks easily |
| Scarab Juggernaut | Godsplinter | for buildings: a ball of light from afar, a horn from near; five prisms that shoot like the Veilstinger; wings under its shell for its one flight |

## The rules they are drawn by

Valve's character art guide for Dota 2, in short, and what it comes to here:

- **Seen from the game's camera first.** From above, small, among others. A close-up is
  only right if this is right.
- **Outline before everything.** Each is told apart, and shows which way it faces, as a
  black shape. Two scythes and a cone behind; a long lance on thin legs; a dome with a horn.
- **Light on top, dark below.** The feet are the darkest, the head and the weapon the
  lightest, and there the contrast is strongest. Every piece has a value of its own. Check
  it in grey before looking at colours.
- **Few colours.** One leads, one or two others support it, the strongest stands only in
  the smallest places. Nothing is pure black, pure white or a full red, green or blue.
- **Rest beside detail.** Large quiet faces against small busy ones; the busy ones go where
  the eye should go.
- **Painted light is soft and comes from above.** No hard shadow is painted on.
- **Look at it on every ground, by day and by night.**

## The scripts

Space is Unity's: x right, y up, z ahead, metres. `SIZE` in each creature's file brings it
to the size the game has for it.

| File | What it does |
|---|---|
| `facets.py` | the kit: crystals with flat faces (leaf, spike, blade, bone, shell, tile), parts that move, one bone each |
| `crystalling.py`, `veilstinger.py`, `godsplinter.py` | the shapes, each point read off the sheet by turning its camera round |
| `shots.py` | what they shoot and what flies when it lands: dart, great, burst, chip |
| `opal.py`, `opal.c` | the painter: unwraps, traces the light, paints colour and mask |
| `motion.py` | the motions; feet that stand stay where they are; `bake()` samples them at 30 a second for the page, for Blender and for the game |
| `to_blender.py` | a creature as a Blender file: paint, ink, a bone for each part, an action for each motion, marks where a blow lands |
| `to_unity.py` | everything the game needs, all of them at once: a model for each creature (one mesh; each corner knows its part), its pictures, its motions in one file, and `creatures.csv`, the box each has to fill |
| `web_creatures.py`, `review/` | the review page |
| `peek.py`, `peek.c` | a quick picture without a browser |

`opal.py` runs in Linux, the way
[painted_buildings/README.md](../painted_buildings/README.md) sets it up; the rest runs
anywhere Python has numpy.

```
python opal.py crystalling <folder> 2048                 # <kind>_model.npz, _colour.png, _mask.png
python web_creatures.py crystalling <folder> <page>      # and: motion.py crystalling <page>
blender -b --factory-startup --python to_blender.py -- crystalling <folder> Crystalling.blend picture.png
python to_unity.py <folder>                              # half a minute; then the menu below
```

Then, in Unity: `Waning Border > Art > Curse Creatures: Import Art`. It checks every mesh
against `creatures.csv` and every motion file, makes the materials and the three prefabs,
and leaves numbers alone that are there. Its report: `Temp/curse-creatures.txt`. How the
game draws them: [Art_Direction.md § 6.13](../../../docs/Design/Art_Direction.md).

The mask: red is what glows, green how much it shines, blue how much its colours turn as it
is looked at from another side, alpha how open it lies to the sky.

**What the light does to them is written twice and has to stay the same**: `peek.py` and
`review/opal.js`. The game's shader takes its numbers from the page, but for the light between
the Godsplinter's plates: the page lays a film curve over its picture and the game does not, so
that light has a ramp of its own there (`TWBCurseCreature.shader`), or it turns pink.
