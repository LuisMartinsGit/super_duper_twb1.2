# The looks of the interface: how they are drawn

Every picture in `Assets/GameData/UISkins/` (but the fonts) comes from here. The
rules they follow are in [docs/Design/UI_Skins.md](../../docs/Design/UI_Skins.md).

```bash
pip install numpy opencv-python-headless cairocffi pillow fonttools brotli
python tools/ui_skins/make.py            # everything, about five minutes on two cores
python tools/ui_skins/make.py al         # one look: ag Age 0, al Alanthor, fe Feraldis, ru Runai
python tools/ui_skins/make.py al bars    # only some pieces of a look
python tools/ui_skins/make.py --pack     # only cut the sheets and write the assets again
```

It needs `gcc` (for `relief.c`), so on Windows run it in WSL or let a Claude
session run it. Work files go to the system's temp folder; only `pack.py` writes
into the project, and the ids in the
`.meta` files are made from the names, so a new drawing replaces the old one in
place.

| File | What it does |
|---|---|
| `make.py` | runs the steps below in order |
| `geo.py` | **where everything stands on the screen**, in points of 1920 x 1080 from the lower left. `MatchDock.cs` and the panels use the same numbers: change both together |
| `rl.py`, `relief.c` | an outline drawn as a vector gets height, stuff and wear, and is lit by one soft light in a dark room. Drawn at three times the size, given out at twice |
| `look.py` | the pieces. `Look` is Alanthor; `Age0`, `Feraldis`, `Runai` say what they do differently. `python look.py all` draws what they share |
| `menuart.py` | the banner of the main menu and the game's name |
| `icons.py` | the flat pictograms, chased in the metal of a look |
| `newpicto.py` | pictograms the old set lacks, or had in a shape that means something in a real faith |
| `extra.py` | the formations, the three stores, the shade |
| `pack.py` | sheets, cuts, `.meta` files, one `UISkin` asset a look, the catalogue. **The colours of the letters are here** (`PAL`). It also turns the alpha of every half-clear point into the one that looks the same in the game, which blends in linear light (`seen`): judge a piece by the drawing in the temp folder, not by the sheet |
| `fonts.py` | the font files, from the open originals (not part of `make.py`) |
| `src/` | what cannot be drawn: the veilstone's picture, cut out |

The pictograms come from `Assets/Resources/UI/icons/` and from the bought pack in
`Assets/Tools/Layer Lab/`; neither is in git.

**A new piece:** draw it in `look.py` (add its function to `ALL`), run `make.py`,
name it in code with `Kit.Piece(parent, "Name", "piece")`. If it is stretched, give
its border in `pack.py` (`B`).
**A new pictogram:** add its name to `FROM_PACK` in `icons.py`, or draw it in
`newpicto.py`. Look at it first: no sign of a real faith (UI_Skins.md § 2).
**A colour of the letters:** `PAL` in `pack.py`, then `make.py --pack`.
