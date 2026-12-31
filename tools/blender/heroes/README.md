# The heroes: how they are drawn

The kit the Ledger was drawn with, made to fit any hero, and the Ledger himself. What each phase is for, what the developer sees and which document it leaves: [Hero_Blueprint.md](../../../docs/Art/Hero_Blueprint.md). Read that first.

Made in code, with Blender 5.1 as a Python module (Python 3.13) and no window:

```
pip install bpy==5.1.2 numpy opencv-python-headless pillow cairocffi        # Windows: pycairo instead of cairocffi
pip install ziglang                                                         # only if there is no gcc or clang

python tools/hero_gate.py start <Hero> --assets Assets/GameData/TechTree/.../Units/<Hero>
python tools/blender/heroes/make.py <Hero> clay                             # one command for each phase
```

| Command | Phase | Draws and measures |
|---|---|---|
| `clay` | 1 | every concept in clay, its outline beside a soldier, its eight facings |
| `values` | 2 | the texture sheet, light and dark, five flat tones, lightness by area |
| `colour` | 3 | colour, glow, the twelve players |
| `model` | 4 | close-ups, eight more angles, the map of fine detail, parts that cut through parts |
| `field` | 5 | true size among soldiers, five grounds, day and night |
| `preview` | 5 | the model without clips, to look at him in the game's own light |
| `export` | 6 | the light model, the clips, FBX and sheets for Unity, and the test that reads the file back |

`TWB_DRAFT=1` draws rough pictures in about half the time, for your own eyes. The sheet says so.

A command refuses to run while its phase is locked. For a phase that is already closed it draws into the temp folder and leaves the approved sheet alone.

| File | What it does |
|---|---|
| `make.py` | the six commands and their sheets |
| `kit/hero.py` | the class every hero starts from, with everything the kit asks of him |
| `kit/shapes.py` | the pieces: limbs, turned parts, cogs, plates, cloth, crystals. Their charts are measured in metres |
| `kit/body.py` | a real human figure to build a person on (MakeHuman, CC0, fetched with git the first time) |
| `kit/mesh.py` | poses, feet and hands that reach a place, parts that touch |
| `kit/stage.py` | camera, lights, clay, a soldier for scale. The game's camera stands here |
| `kit/bake.py` | the texture sheet, the shade between the pieces, the light of his own glow |
| `kit/paint.py`, `brush.c`, `brush.py` | light and dark: slopes, strokes, drawn lines, worn edges |
| `kit/colour.py` | the ramps of all materials, the player's colour, the three sheets for Unity |
| `kit/look.py` | pictures of him: studio, grounds, day and night, bloom |
| `kit/measure.py` | every number the documents ask for |
| `kit/sheet.py` | the page the developer sees |
| `kit/export.py` | light model, FBX, the test that reads it back |
| `ledger/` | the Ledger: `hero.py` is the place to start, then `model.py`, `lines.py`, `runes.py`, `motion/` (his walk, needs Node), `concepts/` (his four first shapes) |
| `lampkeeper/` | **no hero of the game.** A person described to the kit: body, clothes, a staff in a closed hand, a walk. It shows how, its detail is far below the Ledger's |

**The front is -Y, up is +Z, metres, his left hand on +X.** The FBX stands Y up and looks along +Z, no node carries a turn or a scale, and it names no pictures.

**The numbers from the game** (camera in `kit/stage.py`, player colours in `kit/colour.py`) were read on 2026-12-29. Read them again before you trust them.

**The shader** the three sheets are made for is `Assets/GameData/TechTree/Civs/Alanthor/Units/Ledger/Art/LedgerBody.shader`.

**Tested on 2026-12-29, on Linux:** the kit rebuilds the three sheets the Ledger wears in the game without one different texel, and his FBX to 0.004 mm. The Lampkeeper went through phases 0 to 6 under the lock, one of them twice.
