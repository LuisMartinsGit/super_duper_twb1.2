# The painted buildings: how their art is made

The Fortress in eleven states (the bare ruin, the Shelter, three levels a culture), of
Age 0 the House, the Gatherer's Hut, the Mine, the Veilstone Mine, the Barracks, the Watch
Tower, the Temple of Ridan, the Vault of
Almiérra and the palisade, and of Alanthor the House, the Temple of Ridan
and the Vault of Almiérra (House and Vault in three levels). What they are and why:
[Art_Direction.md § 6.8](../../../docs/Design/Art_Direction.md).

**The look is approved. Do not retune it.** These scripts are here so that a building
can be changed when somebody asks for it, and so that the next ones are made alike.

Alanthor's Garrison, Archery Range, Royal Stable and Siege Yard, three levels each, are made
by the same tools in a folder of their own: [production/README.md](production/README.md).
So are its Guild, Mine, Veilstone Mine, Farm and Market: [economy/README.md](economy/README.md).
So are the four buildings of its sects and the five wards of its Litharchs: [sects/README.md](sects/README.md).

Its stone wall is made here, out of the folder `walls/`: hub, section, tower and gatehouse
at three levels, the ballista's tower at two, the cannon's at one, and the two engines. The
Battle Tower, which stands by itself, is made with them, of the same parts.

```
python3 make.py al1 house          # these: standing, breaking, going up
python3 make.py all                # these twenty-two and the wall
python3 make.py walls              # Alanthor's stone wall: fifteen pieces and two engines
python3 make.py towers             # the Battle Tower, levels 1 to 3 (battletower1 to battletower3)
python3 homes.py                   # the Alanthor House, levels 1 to 3 (houseal1 to houseal3)
python3 temple_and_vault.py        # the Alanthor Temple (templeal) and Vault, levels 1 to 3 (vaultal1 to vaultal3)
python3 blood_hall.py              # Feraldis' Hut, Labor Camp and Mine (slavehut1 to 3, laborcamp1 to 3, bloodmine1 to 3) and its four Halls (bloodhall1 to 3, arrowhall1 to 3, wheelhall1 to 3, stonehall1 to 3; feraldis/), and the rest of it (bloodtemple1, crownkeep1, bloodpool1, greatforge1 to 3, shardmine1 to 3, stakeseg1, stakehub1, stakegate1, staketower1, musteryard1, ashpyre1, brokenarch1, chainaltar1); "shape" for a quick picture, "build" for only how it goes up
python3 runai_temple.py            # Runai's Temple of Ridan (templeru1; runai/) and the rest of its buildings (tradepost1 to 3, pithead1 to 3, sanctuary, waystation, routeguard, arrowyard, grazing, wagonworks, each 1 to 3, crossing1); "shape" and "build" as above
python3 make.py sheets             # brushwork, grounds and pictures, and the table of the lands
python3 make.py put al1 house      # copy what was made into the project (homes.py put houseal1)
python3 check.py                   # plots, heights, depth of the base, the stones of the ruin, the resource nodes
python3 blend.py House.blend house # what lies in the project, to open in Blender with its paint as image textures
python3 blend.py House.png house   # or a picture of it, in the game's light
```

`make.py` writes to a folder of work and touches the project only when told to `put`.
For every file it says whether it is the same as the one in the project. With nothing
changed, a building comes out as it lies there, byte for byte (tried on 2026-12-25 with the
ruin, Alanthor 1, Feraldis 3, Runai 3, the Temple, the gate and the sheets, and on 2026-12-26
with every piece of the stone wall and its two engines). Only the House,
the Barracks and the Shelter's two clips come out one or two per cent larger, by triangles
that nobody sees: they were exported before the last change to `shapes/seez.c`.

Runs on Linux (or WSL) with gcc and Python 3.13: `pip install bpy==5.1.2 numpy scipy
opencv-python pillow`. The first run takes five minutes more: it cuts the pictures out of the
project's own packs (`Assets/Synty`, not in git) and paints the brushwork. After that a
small building takes two or three minutes and a Fortress five to ten, on two cores.
Work lies in the system's temp folder (`TWB_WORK` puts it elsewhere, `TWB_PROJECT` names
another project).

**Names:** `site1` is the ruin, `age01` the Shelter, `al` `fe` `ru` with 1 to 3 the
cultures' Fortresses; `house gatherer ironpit veilpit barracks lookout temple vault palsection
palhub palgate` are Age 0 (`gatherer` the Gatherer's Hut, `ironpit` the Mine, `veilpit` the
Veilstone Mine); `houseal1` to `houseal3` the Alanthor House, `templeal`
its Temple and `vaultal1` to `vaultal3` its Vault; `wallseg` `wallhub` `walltower` `wallgate`
`wallbal` `wallcan` with 1 to 3 the stone wall, `wallballista` and `wallcannon` the engines on it, `battletower1` to `battletower3` the Battle Tower. Age 0 builds `vaultal1` too; `vault`, the
people's own, is shown nowhere, but the other three take their old stones from it. **Only what stands on the ruin may
have a name that begins with `age`, `al`, `fe`, `ru` or `site`**: the game goes by it
(`PaintedBuildingModel.OnRuin`).

## From a shape to the game

| Step | Script |
|---|---|
| The shape: every stone, beam and strip of cloth is a piece with a name and a material | `shapes/scene9.py` |
| Cut into stones, beams and splinters | `shapes/frac6.py` |
| Dropped in three goes, with Blender's rigid bodies | `shapes/sim6.py` |
| Cut once more, for going up | `shapes/geo8.py` |
| What can be seen of it, its shade, lamps, fires and dust: standing, breaking, going up | `stand.py`; `shapes/export9.py`, `export9b.py` |
| The files Unity reads | `pack.py`, `wear.c`; the gate's two leaves `doors.py`. The shader reads 24 lamps of a standing building (`PaintedBuildingMesh.Lamps`): where a shape has more, `few()` in `pack.py` joins those that lie closest in their light |

For Age 0 and the Alanthor House the middle steps are the same scripts with other plots,
stones, fires and times put in: `set/run9.py`, `env9.py`, `export_set.py`. So they are for
Alanthor's Temple and Vault: what is different for these two is in `temple_vault/`. They
take the old stones over from the Age 0 building, corner for corner.

`put` copies `<name>.twbbuilding`, `<name>_fall.bytes` and `<name>_build.bytes` to where
they belong; Unity imports them by itself. A building it does not know yet needs a row
in `States` of `PaintedBuildingPass.cs` and the menu `Waning Border > Art > Painted
Buildings`: § 6.8, "A new one".

**The game has no texture of any building**: its shader works the paint out from the brushwork
sheets, so that a building wears the land it stands on and the player's colour. `blend.py` does
the same sum once and puts it down on a picture of 4096 points, for Blender. When
`PB_LayOn` in `TWBPaintedBuilding.hlsl` changes, `paint` in `blend.py` has to follow.

## Where to change what

| To change | Look in |
|---|---|
| The ruin and the Shelter | `shapes/old5.py`, parts in `kit_ol.py`; how the ruin stands inside every Fortress `old6.py` |
| Alanthor, Feraldis, Runai | `shapes/al5.py`, `fe5.py`, `ru5.py`, parts in `kit5.py`, `kit_fe.py`, `kit_ru.py` |
| The buildings of Age 0 | `age0/b_*.py`, parts in `kit0.py`; what the three at the resource nodes share `dug0.py` |
| The Alanthor House | `shapes/al_house.py`, on the plan of `age0/b_house.py`, with the Fortress's parts |
| The Alanthor Temple and Vault | `temple_vault/b_templeal.py`, `b_vaultal.py`, parts in `kit_tv.py`; how their great crystals shine `GEMS` in `age0/mat0.py` |
| How few and how heavy the parts are, so that a building matches the maps | `heavy/heavy5.py` (the cultures), `heavy.py` (all others) |
| Which material is painted how | `FAM` in `paint/mapreal.py`; the brushwork itself `paint/paints.py` |
| What a land lays on a building | `MAPS` in `paint/mapreal.py`, `LAND` in `shapes/export9.py`; then `make.py sheets` |
| What breaks when | `plan` and `ORDER` in `shapes/sim6.py` |
| Where it burns, what lies about, soot | `shapes/dress6.py` |
| How it goes up | `shapes/al8.py`, `fe8.py`, `ru8.py`, the Shelter `ag8.py` |
| All of these for Age 0 | `age0/cfg0.py`, `set/cfg9.py`, `set/plan9.py` |
| All of these for the Alanthor Temple and Vault | `temple_vault/cfg_tv.py`; how they go up `plan_tv.py` |
| All of these for the Alanthor House | the same two; how it goes up `set/planal.py` |
| Feraldis' Hall of Blood | `feraldis/b_bloodhall.py`, parts in `kit_fh.py` (`sign`: a piece that shows a path, left out by the game until it is chosen); what breaks `cfg_fh.py`, how it goes up `plan_fh.py`; its dark shingles in `age0/mat0.py` |
| Feraldis' Hall of Stones | `feraldis/b_stonehall.py` and `cfg_sh.py`; `engine()` is the arm, the Wallbreaker can be made of it |
| **The skin of Feraldis' buildings**: dark stone and rusted metal | `age0/skin_fe.py`: which buildings wear it and what each material is painted as; the brushes are `rust` and `rplate` in `paint/paints.py`. After a change to a brush alone `make.py sheets` is enough. The sheet holds 8 x 5 tiles and Unity cuts it so (`Sheet(i, 8, 5)` and `Means` in `PaintedBuildingPass.cs`) |
| The rest of Feraldis: Temple, Fiendstone Keep, Blood Pool, Great Forge, Veilstone Mine, wall, sects' buildings | `feraldis/b_bloodtemple.py`, `b_crownkeep.py`, `b_bloodpool.py`, `b_greatforge.py`, `b_shardmine.py`, `b_ironwall.py`, `b_sects.py`, parts in `kit_rest.py`; what breaks and when it goes up `cfg_rest.py`; **all of Feraldis' names, plots and which show signs: `age0/skin_fe.py`** |
| Runai's Temple of Ridan | `runai/b_templeru.py`, of the parts in `shapes/kit_ru.py`; what breaks `runai/cfg_ru.py`, how it goes up `runai/plan_ru.py`; **the names and plots of Runai's smaller buildings: `age0/skin_ru.py`** (no name may begin with `ru`: the game would look for the ruin under it) |
| The rest of Runai | `runai/b_economy.py` (tradepost, pithead = the Mine, sanctuary, waystation), `runai/b_halls.py` (routeguard, arrowyard, grazing, wagonworks, crossing), parts in `runai/kit_rb.py`; what breaks `runai/cfg_rb.py`, how they go up `runai/plan_rb.py`. Whatever floats is a group `Float A`, `Float B` ..., its cloth `Float A silk`: breaking and building go by these names |
| Feraldis' Hut, Labor Camp and Mine | `feraldis/b_slavehut.py`, `b_laborcamp.py`, `b_bloodmine.py`, parts in `kit_eco.py`; what breaks and when it goes up `cfg_eco.py`; `check.py` tries them against every version of their node |
| Feraldis' Hall of Wheels | `feraldis/b_wheelhall.py` and `cfg_wh.py`; `wheel()` and `hull()` are the parts the Trampler can be made of |
| Feraldis' Hall of Arrows | `feraldis/b_arrowhall.py`, with the same parts; what breaks and when each part goes up `cfg_ah.py`. **A next hall** is a `b_`, a `cfg_` and its name in the lists where `arrowhall` stands |
| The Battle Tower | `walls/al_tower.py`, where `EAVE RIDGE GUN HIGH` are the heights that all three levels share; its numbers are the row `alone` in `wcfg.py`, and what breaks off it is its own (`ALONE` in `region`, `whole` and `_harm`); all else is the wall's |
| Alanthor's stone wall and its engines | `walls/al_walls.py`, parts in `wkit.py` and `wparts.py`; what breaks, burns and lies about `wcfg.py`, how it goes up `wplan.py`; `quick.py` makes a piece standing only, in ten seconds |

- A piece that looks hollow has its faces the wrong way round: `data/flips.json` lists
  the ones that get turned, by name and box. `shapes/turned.py` finds them.
- A fall that throws a great wheel off the plot: `shapes/seeds.py` tries other tumbles (for the Temple
  and the Vault `temple_vault/tumble.py`, which also says where the great things come to rest), and
  the one to keep goes into `TUMBLE` in `make.py` or `homes.py`. A change to a shape changes how it
  tumbles: look at the fall again.
- `b_store`, `b_mine`, `b_veilmine` and `nodes0` are first drafts that were dropped. What is in
  the game is `b_gatherer`, `b_ironpit` and `b_veilpit`.
- `<work>/` and `<project>/` in the scripts are filled in by `make.py`, so they run from
  the folder of work, not from here.

**What every one of them has to keep** (all of it asked for by the developer, or
measured in the game):

- It stays inside its plot. A level is height and machinery, never width. The Battle Tower's levels are not even height:
  all three are equally tall, and each is more ornate than the one before.
- What a building was before stays where it was: a level, or a culture, builds on it.
- What stands on a resource node is built round it, and leaves it in sight. `check.py` puts every
  version of the node into it at every turn: nothing may reach in by more than 20 cm, and what
  does is a stone at the foot, or a post among leaves.
- The stones of the ruin stand where they stand, whole or damaged or in rubble. So do
  the old stones of the people's Temple and Vault when Alanthor builds on them.
- Nothing of Alanthor's is taller than its Fortress of the same level.
- The wall's sizes are the game's (`WallShape.cs`): its foot, the height of the walk and of the
  engines' platforms. Change both or neither. A section is 3 m long and ends flush, because the
  next one stands there; what falls off it comes to lie before and behind the wall.
- A piece of the wall that may stand in the way of another wall has a number (`gap` in `wkit.py`)
  and the game leaves it out: `PaintedWallGaps.cs` knows the numbers.
- What a chunk rests on goes no sooner than the chunk (`walls/wheld.py`): nothing hangs in the air.
- A piece that shows a state (`PaintedSigns.cs`: the Blood Pool's four levels of blood, two for each of the Great Forge's four bays) may hide another one. What lies under a sign has to be named in `UNDER` (`age0/skin_fe.py`), or the export throws it away as never seen. A turned part (`lathe`) has lids: a ring that is looked into is an `annulus`.
- The walk of a level 3 piece and the platform under an engine hold until the piece itself comes down, and so does
  what carries them (`holds` in `walls/wcfg.py`): men and machines stand on them. Nobody stands on the Battle Tower.
- Nothing of Alanthor's looks like raw timber or a palisade: in the shade brass passes for
  wood, so pipes are iron and rods are gold.
- The base goes as deep as the steepest slope needs: 4 m for a Fortress, 3.3 m on a
  plot of 8 m, 1.75 m on one of 4 m.
- Alanthor's red columns are thick and stand on the ground. Runai is awnings, drapes and
  pieces of the building that float; a balloon is a rare extra, long and never a ball. Feraldis has wheels and bellows, not a chimney in every corner.
- The player's colour is on cloth, shields, bands and a few painted panels.
- **The flags hang, and they are plain** (2026-12-26): cloth in the player's colour, on walls and on poles, without a
  civilisation's sign. It is the four cloths that are drawn without one (`banner` in `shapes/texs3.py`, `banner0`,
  `bannerf` and `bannerr` in `shapes/tex_*.py`), so a flag in a shape needs nothing done to it, on a new building
  either. The `flags.py` that took flags off what was packed came from a misunderstanding and is gone: **nothing is
  taken off any more.**

`before_2026-12-25.zip` holds what was there before these buildings: the pictures of the
build menu, which are not in git, and the scripts and documents that were changed.
