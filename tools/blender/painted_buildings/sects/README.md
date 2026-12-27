# The sects' buildings and the Litharchs' wards: how they are made

One building for each of Alanthor's sects, on a plot of 8 m, and the five wards a Litharch
plants, on one build cell of 2 m. What they are and why:
[Art_Direction.md § 6.8](../../../../docs/Design/Art_Direction.md). They are broken and built by
the Fortress's own tools, by way of the [economy's](../economy/README.md); their shapes, their
paint and the order of their work are made here.

| Name | What it is | Sect, crystal |
|---|---|---|
| `stonehold` | Stonehold: four locked slabs round a charge, held by an iron clamp | Fortitude, steel |
| `reliquary` | Reliquary: a pile of plates like the leaves of one book, a slab of runes at every corner | Antiquity, blue |
| `mendinghall` | Mending Hall: blades that grow back in a spiral round a crystal mended with gold; beds for the hurt | Renewal, green |
| `treasury` | Treasury: a cluster of cubes grown out of one another, over a strongroom with a round door | Prosperity, gold |
| `wardrepair` | Repair Ward: the Stonehold's locked slabs, small | Fortitude |
| `wardlookout` | Celestar Lookout: the Reliquary's plates, with a lens on top | Antiquity |
| `wardheal` | Healing Ward: the Mending Hall's blades and mended crystal | Renewal |
| `wardbounty` | Bounty Ward: the Treasury's cubes | Prosperity |
| `warddrum`, `wardember`, `wardrust`, `wardgrudge` | War Drum, Ember Ward, Rust Ward, Grudge Ward: crystal on black stone, held in rusted iron (`wards_feraldis.py`) | War, Ash, Ruin, Wrath |
| `wardcleanse` | Cleansing Ward: a drop that hangs over a bowl of clear water, four points round it | no sect, clear |

```
python3 make.py stonehold wardheal # these: standing, breaking, going up
python3 make.py all                # all of them: two minutes for a building, most of one for a ward
python3 make.py stand reliquary    # only as it stands, when nothing but the shape is being tried
python3 make.py check              # plots, heights, bases, moving parts and lamps
python3 make.py put all            # copy what was made into the project
```

Needs what `../make.py` needs, but none of the texture packs. Work lies in `twb-sects` in the
system's temp folder (`TWB_SECTS` puts it elsewhere).

## Where to change what

| To change | Look in |
|---|---|
| A building | `stonehold.py`, `reliquary.py`, `mendinghall.py`, `treasury.py`; walls, roofs, courts and banners they share `halls.py` |
| A ward | `wards.py` |
| How crystal is cut: bodies, prisms, blades, plates, cubes, gold seams | `crystal.py` |
| The sign of light each sect lays round its slab or court | `signs.py` |
| The colours of the crystal, and the light in it | `SECT` in `look.py` |
| What moves when a ward pulses | `swing` and `push` round a part in `wards.py` |
| What stays, what falls in one piece, what splinters lie about | `cfg_sect.py` |
| Whether a ward breaks in stages (`_ward`) or at one blow (`_blow`) | `C` in `cfg_sect.py` |
| When each part of it goes up | `TIMES` in `rise_sect.py`: a group without a time there stops the run |
| The files Unity reads | the economy's `bake.py` and `clip/`, by way of `through.py` |

**The pulse itself is the game's**: `WardPulseVfx.cs` and its asset say when the light climbs, how far
the sculpture opens and how the wave looks (`Assets/Shaders/Wards/TWBWardLook.hlsl`). From here it
gets two things: the parts that move (the shader turns them by how far the ward is open, as it does
with the leaves of a gate), and the light in every painted crystal (`LIT` in `look.py`, row 6 of the
table), which nobody sees until the ward pulses. The sounds come from `tools/audio/gen_ward_sounds.py`.

## What they have to keep

- **Crystal and plain shapes in the colour of the sect. No animals, no figures** (the developer,
  2026-12-26). The colours are those of the Alanthor Sect Codex, but Renewal is green: red is
  Feraldis' blood. Its green is the green of leaves, not the yellow-green of the curse.
- **A sect's ward breaks at one blow** (`hp: 1` on its asset), so nothing of it comes down in the first two
  stretches of its fall, and they are over at once (`_blow`): it shatters when it is hit. The Cleansing
  Ward stands more and has all three. If a ward is ever given more than one blow's worth of health, make it
  a `_ward` with places that give way first (`d1`, `d2`), or it looks whole until it is gone.
- **A colour stands in two places**: `SECT` here, and `looks` in `WardPulseVfx.asset` for the wave and the
  crystals it throws up.
- **A ward fills its cell and stands square to the grid**: the slab is the whole 2 m, and nothing of it is
  wider. It is no taller than 3.6 m.
- **A ward is known by its outline** before its colour: a drop, a sheaf of blades, a lens, cubes, a clenched block.
- **No sign of a real faith**: no cross, no star of five, six or eight points, no wheel with eight spokes, no
  crescent, no hand. The Treasury's door has ten bolts and three spokes for that reason.
- **The owner's colour is on every side**: plates on a ward's plinth, shields, banners, bands and roof panels on
  a building. The crystal never takes it.
- What the README above asks of every building: inside its plot, nothing taller than the level 1
  Fortress, a base 3.3 m deep on 8 m, no raw timber, thick red columns that stand on the ground.
