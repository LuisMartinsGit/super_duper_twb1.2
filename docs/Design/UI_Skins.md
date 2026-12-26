# The interface and its four looks (2026-12-26)

**Status: canonical for how the interface looks, where things stand and what a
control's shape means.** What a panel says and does is in the doc of its
feature ([Overview.md](Overview.md) § The units' panel and § The actions panel,
[Religion_Menu.md](Religion_Menu.md), [Stances.md](Stances.md),
[Lobby_Setup.md](Lobby_Setup.md), [Heroes.md](Heroes.md)).

Developer, 2026-12-25/26: "I need all UI sections to be thought over: they should
have a different look depending on the Age the player is in and depending on the
culture the player chooses", "this is a full remake", "all the menus look flat,
square and uninteresting", and on the first attempt: "clunky and cartoonish".

---

## 1. The four looks

The interface is fine metalwork on a dark ground, made by the hands of the side
it belongs to.

| Look | When | The ground | The edge | The light |
|---|---|---|---|---|
| **Age 0** | until the age-up, for everybody (Age 0 is culture-neutral) | hide, with what was scratched into it by the fire: rings, a herd walking | a torn rim, stitched with cord, bone and antler | amber and pigment, no glow |
| **Alanthor** | from the moment their age-up is done | dark blue lacquer, engine-turned like the face of a watch | a thin brass moulding with a milled band | cool blue, a drop in every joint |
| **Feraldis** | same | dark pattern-welded steel, oxblood | hammered iron, plaited, with thorns beside the joints | the forge behind a slit |
| **Runai** | same | night violet, mended with gold | silver beads and gold | warm gold |

- **The look follows the side the screen belongs to.** A spectator sees the look
  of the player they watch, and it changes when that player ages up.
- **The menus wear the Alanthor look** (`UISkinCatalog.menuCulture`), whoever
  plays. The match review and the pause menu wear the match's look.
- **Every look puts everything in the same place, at the same size, with the
  same words.** A player who ages up finds each button where it was.
- **The player's colour is one thin line** let into the edge of every panel, and
  nothing else. It is a layer of its own, tinted in the game.
- Purple stays the curse's and cyan stays veilstone's
  ([Art_Direction.md](Art_Direction.md) § 6.1): no look uses either as its light.

## 2. What a shape means

The same in every look. A new control takes the shape of what it is.

| Shape | What it is |
|---|---|
| Lies flat on the panel, no frame | **to be read**: names, numbers, bars |
| Sits in a sunk tray | **can be pressed** |
| Cell with cut corners | something a building makes or a Worker builds; its tint is the category |
| Rounded square in a double rim, with a small switch under it | **a unit's own skill**: dial = recharging, gold = running, switch = automatic use |
| Plain field, side by side with others | **a control every unit has**: orders, formation, stance. Nothing here recharges |
| Circle | faith: a power, a step of a sect, a sect |
| Round coin with a picture | a unit: in the army, in the queue, a hero |
| Hexagon | a button that stands over a place in the world |
| Pill | a small thing to do now |

- **A control that cannot be used is dim and says why** in its hint. It is not
  removed, unless its rule says so.
- **Red letters** are a refusal or a loss. **Gold letters** are a name, a title or
  what is chosen.
- **Words where there is room.** A pictogram alone needs a hint that names it.
- **No sign of a real faith, anywhere** (developer, 2026-12-26: "make sure there
  are no real life religious symbols"): no cross, no star of five, six, eight or
  nine points, no crescent with a star, no raised hand, no hammer on a cord, no
  wheel of eight spokes. `Dock/SectSigns.cs` names the sign of every sect and
  power; `tools/ui_skins/icons.py` leaves the shapes out that the bought icon
  pack has of these.

## 3. The match screen

```
crest (menu)            countdowns · clock · countdowns              scores
                               notices
sect powers                                                   religion menu
to cast                                                       (R)

stores | who is selected | tray A | tray B              pings (  map  )
```

- **The dock** (bottom left) is one body with four zones: the stores; who is
  selected, which is read; tray A, what the selection can do **of its own** (a
  unit's skills and abilities, what a building makes, what a Worker builds); tray
  B, what **every** unit can be told (orders, formation, stance), or the sects'
  buildings while Workers are selected, or the Vault's bars. It is as long as what
  it has to show and never moves a zone.
- **What does not fight has no numbers and says in words what it is for**, in the two
  rows where the others have theirs: a node (with a bar of what is left in it, the
  same number as over the node), a monument, a Counting House, the Shardroot, a plan,
  a building out of sight.
- **The map** is round and turns with the camera. The three ping buttons stand in
  sockets of its ring. Nothing reaches over it.
- **Beside the pointer** is one strip that says what a click would do here, or why
  it would do nothing.
- **Over the world** float slim bars with round ends in the owner's colour, white
  figures with a dark edge, and nothing square. Their size follows the height of
  the screen, so they are as large on a 4K screen as on a small one.
- **Interface size** (Settings) scales the match interface. The menus always fill the
  screen the same way.

## 4. The menus

One stage behind all of them: the scene's picture under a dark that rises from
the edges, the title, a way back at the lower left, the thing to do at the lower
right. Lists, fields and switches are the same pieces as in the match.

- **The main menu** is the game's name and its entries on a hanging banner. An
  entry says what it is under the pointer; arrows and Enter work as well.
- **The lobby** is [Lobby_Setup.md](Lobby_Setup.md).

## 5. The Field Guide

Opened from the pause menu, in every match, mission and replay. A window of short
pages in nine chapters: controls, economy, army, culture, territory, the curse,
religion, heroes and victory, tech tree.

- **A page is one thought.** A title, one sentence under it, and then a few entries:
  what it is in a word or two, and one or two short sentences. A page that needs
  scrolling is two pages.
- **Whatever the game knows, the page reads from it when it opens**: the keys as the
  player has set them, who is trained where and which level opens it, the sects and
  their powers, the heroes' last abilities, the pictures of buildings and units, the
  cultures of the edition. Only the rules themselves are written by hand
  (`FieldGuidePages.cs`); when a rule changes here, its page changes with it.
- **No balance numbers**, as in GAME_MANUAL.md. The dock shows the live ones.
- It replaced the infographic cards ([Tutorial_Cards_And_Story.md](Tutorial_Cards_And_Story.md)).

## 6. Fonts

One text face for every look (Alegreya Sans, medium and bold), because numbers and
sentences have to read the same whatever the culture. One title face a look:
IM Fell English SC (Age 0), Cinzel (Alanthor), Texturina (Feraldis), El Messiri
(Runai). All are under the SIL Open Font License; the licences lie beside the
files in `Assets/GameData/UISkins/Fonts/`. The files there are renamed copies with
lining figures of one width built in, and an arrow (`tools/ui_skins/fonts.py`).

- **Titles are for titles**: a window's name, a unit's name, an announcement.
  Nothing smaller than 15 points is set in a title face; a name too long for it is
  written in the bold text face.
- Text is never smaller than 12 points of a 1080-line screen.
- **Every text goes through `Loc.T`** and has to fit in European Portuguese, which
  is a third longer.

## 7. Code

| Piece | Where |
|---|---|
| One look: its pieces, pictograms, colours and fonts | `Presentation/UI/Skin/UISkin.cs`; assets in `Assets/GameData/UISkins/<Look>/` |
| The looks a build has | `Resources/UISkinCatalog.asset` |
| Which look is on, and telling everything to dress again | `UISkins.cs`; `UISkinDirector.cs` watches the age-up |
| Building a panel out of pieces | `Kit.cs` and `Kit.Controls.cs`: windows, trays, cells, buttons, fields, lists |
| Pieces that change over by themselves | `SkinImage`, `SkinText`, `SkinTint`, `SkinButton`, `SkinSwitch`, `SkinSlider`, `SkinPicker`, `SkinList`, `SkinBar`, `WorldBar` |
| The dock | `UI/Ingame/Dock/` and `Scenes/Menus/GameUI/ActionsPanel/` |
| The Field Guide | `UI/Ingame/FieldGuide/` |
| The stage of the menus | `Scenes/Menus/Shared/MenuStage.cs` |

- **Panels are built in code**, in points of a 1920 x 1080 screen measured from
  the lower left corner: the same numbers the pieces were drawn with
  (`tools/ui_skins/geo.py`). There are no prefabs behind them.
- **A panel names a colour of the look (`Ink`), never a value of its own**, or it
  keeps the old culture's after an age-up. Colours that mean something in the
  world (a resource, a player, the curse) are the exception.
- **A half-clear colour goes through `Kit.Seen`.** The project's colour space is Linear,
  so the game blends in linear light: the alpha that looks right in a drawing program
  makes a shade too weak and a glow far too strong. `Kit.Flat`, `Kit.Dial` and
  `SkinTint` do it by themselves; whoever sets `Image.color` with an alpha of its own
  calls it. The pieces have had the same done to them by `pack.py`.
- **Every picture has mip levels.** The interface draws them at a fifth of their
  size; without mips fine detail breaks into specks. `BuildingIconRenderer` sets
  them on the building pictures it writes (`Resources/UI/icons/Buildings`).
- **A look that lacks a piece borrows Age 0's and says so once in the log.**
- **A picture its panel has switched off stays off** (`Image.enabled = false`) when the
  look changes or the panel is shown again. Only a piece named anew (`Kit`, `Show`) is
  switched on: a health bar has a shield to show only while its unit has one.
- **IMGUI is left** only in the log overlay, the multiplayer notice for the case
  the interface never came up, the numbers board on a second screen, and tools of
  single scenarios.

## 8. Drawing and changing the looks

The pictures are generated, never edited by hand: `tools/ui_skins/` draws every
piece as an outline with height, lights it, cuts the sheets and writes the assets
([README](../../tools/ui_skins/README.md)). To change a look, change its class in
`look.py` and run it again; ids stay the same, so nothing loses its picture.

**Editions** ([Alpha_Build.md](Alpha_Build.md) § 4): a build without a culture
ships without its look (`Editor/EditionContent.cs`).
