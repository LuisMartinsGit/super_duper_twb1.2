# Hero Blueprint

How to draw a hero for The Waning Border with the detail of the Ledger. This is for every Claude that is asked how a hero looks or moves. Written 2026-12-29 from the work on the Ledger, 23 and 24 December 2026.

**To start one,** the developer only has to say: *Draw the Cinderwife by docs/Art/Hero_Blueprint.md*.

**In short**

1. A hero is drawn in eight phases. Each phase answers one question and ends with one sheet the developer can judge in a minute.
2. Every phase leaves a document in `docs/Art/Heroes/<Hero>/`. You write it **before** he sees anything.
3. `tools/hero_gate.py` keeps the next phase locked until that document is complete, its pictures and numbers are saved, and his answer stands in it.
4. The Ledger's own documents, `docs/Art/Heroes/Ledger/0_Brief.md` to `7_In_Game.md`, show what a finished one looks like. Read them before you write your first. They were written on 29 December from the scripts, sheets and messages, because nothing had been written down at the time. That gap is why this flow exists.

Contents: [1 The bar](#1-the-bar) · [2 The flow and its lock](#2-the-flow-and-its-lock) · [3 Getting ready](#3-getting-ready) · [4 The principles](#4-the-principles) · [5 The phases](#5-the-phases) · [6 How the Ledger is painted](#6-how-the-ledger-is-painted) · [7 If the hero is a person](#7-if-the-hero-is-a-person) · [8 Already turned down](#8-already-turned-down) · [9 Working with the developer](#9-working-with-the-developer) · [10 Traps in Unity](#10-traps-in-unity)

---

## 1. The bar

"The same detail" means this:

| | The Ledger |
|---|---|
| Shape | 204 separate parts. Each has a reason to be there and something that holds it: an axle, a hinge, a strap |
| Weight | 16,441 triangles, and a light model of 6,835 for the normal zoom |
| Paint | one 2048 sheet, 335 texels a metre, 89 % filled. Three passes of brush strokes, worn edges, about 600 drawn lines, most of them 5 to 20 mm wide |
| Colour | three source colours and their blends. The player's colour covers 10 % from the front and 16 % from behind, the glow 4 % |
| Movement | 78 bones, eight states. A planted foot slides 0.00 mm |
| Proof | its numbers were measured, and the measurements are saved beside its documents |

Two habits made the difference:

- **Detail sits only where the eye should stay.** Everything else is calm on purpose.
- **You find the faults first.** Look at every picture at full size and from angles nobody asked for, write down what is wrong, fix it, and only then show it.

---

## 2. The flow and its lock

### The phases

| # | Phase | The question it answers | What the developer sees |
|---|---|---|---|
| 0 | Brief | What is this hero, and what may nobody change? | nothing yet, its assumptions come with phase 1 |
| 1 | Silhouette | Is it recognised from its black outline, and which way does it face? | three or more concepts in clay |
| 2 | Values | Does the eye go to the right spot, in grey? | the painted hero without colour |
| 3 | Colour | Is it beautiful, and is the player's colour found at once? | the coloured hero, 12 players |
| 4 | Model | Is it finished up close, and calm where it should be? | close-ups, a map of the detail |
| 5 | Battlefield | Does it work at the size and in the light of a match? | battles at true size, day and night |
| 6 | Motion | Does it move with the right weight? | a video of every movement |
| 7 | In Game | Does it work in a real match? | a video from real matches |

### The rules

1. **Nothing is shown before it is written down.** No picture, no video, no "quick look" goes to the developer until `send` has accepted the phase's document.
2. **Write while you work.** Open the document when the phase opens. Put a decision, a number or a fault into it when it happens, not at the end. If the session breaks off, the next one starts from what is saved.
3. **A result needs evidence.** Every check names a picture or a file of measurements that is saved in the hero's folder. `Temp/`, `Library/` and `Logs/` do not count, Unity clears them.
4. **The next phase waits for his answer.** You record it word for word with `approve` or `redo`. Never write words he did not say, and never approve a phase for him.
5. **What he approved is closed.** To change it, open it again with `redo`, whatever the size of the change. The phases after it have to be measured again.
6. **A target is not lowered to pass.** Meet it, or write `accepted` with the reason and tell him. A target that does not fit this hero is changed in the brief, before phase 1.
7. **A fault you found is worth writing down** even when it is fixed. The next hero starts from there.

### The loop

Run these from the project's folder. `<Hero>` is written as the game's folders do, for example `ArchivistOfHours`.

```
python tools/hero_gate.py start <Hero> --assets Assets/GameData/TechTree/.../Units/<Hero>
        fill in 0_Brief.md
python tools/hero_gate.py next  <Hero>          opens the phase and writes its empty document

        for each phase:
        draw, measure, look, fix, and write it down as you go
python tools/hero_gate.py check <Hero>          lists what the document still lacks
python tools/hero_gate.py send  <Hero>          locks it in and prints what to send and ask
        send the developer the sheet, the document's name and the questions. Then stop and wait
python tools/hero_gate.py approve <Hero> "his words"
        write what his answer means for the next phase under "Carried into phase N"
python tools/hero_gate.py next  <Hero>
```

`status` shows where every hero stands, `checks <N>` prints a phase's checks and targets. The drawing scripts ask the same lock: `make.py` refuses to draw a phase that is not open.

### What a document holds

The lock writes the empty form. Replace every `[[...]]`.

| Section | What belongs there | It is refused when |
|---|---|---|
| Goal, Carried in | written for you | |
| What I made | what was built, with the numbers somebody needs to make it again, and the sheet with a line on what it shows | it is under 40 words, or the picture is not saved |
| Decisions | `**Chosen:**` and why. In phases 1 to 3 also `**Turned down:**` and why it lost | a decision has no reason |
| Checks | your result, its evidence, and `pass` or `accepted` | a row is missing, a target was changed, or an `accepted` is not explained |
| Problems and fixes | what went wrong, how you noticed, what fixed it | it is empty. If nothing went wrong, say how you looked |
| Files | every file the next session needs, with its path in backticks | nothing from the hero's own source folder is in it |
| How to rebuild it | the commands, and how long they take | there is no command |
| Questions for the developer | numbered, one decision each, with what you recommend | they are not numbered |
| His answer | written by the lock | |
| Carried into phase N+1 | what his answer means for the next phase, one point a line | `next` finds it empty |

Write for a Claude that has never seen this hero: full sentences, real names of files, no "as discussed".

### When it does not go straight

| What happens | What you do |
|---|---|
| He wants something changed | `redo <Hero> "his words"`. Add `### Round 2` under "What I made", change the work, measure again, `send` again |
| He wants something changed that an earlier phase settled | `redo <Hero> "his words" --phase 3`. Settle phase 3, then `next` opens each later phase again for its checks |
| He says go on without asking | `approve <Hero> "his words" --covers 5`. The phases up to 5 need no answer now. **Each still needs its document**, and he gets all of them at the end |
| He has not answered | Stop there. Silence is not a yes |
| His answer fits two readings | Ask one short question before you record it |
| You notice a fault after `send` | Fix the document or the work, then `send` again and tell him what changed. `approve` refuses if anything moved in between |
| A new session takes over | `status <Hero>`, then the brief, then the last two documents. They are enough to go on |
| You cannot write to his project | Work in a copy of the same folder layout with `--root <folder>`, and put `docs/Art/Heroes/<Hero>/` and the sources into the project when you can |
| `hero_gate.py` is missing | Write the same documents by hand with the sections above, and keep the same order. Tell him the lock is missing |

### Let Claude Code keep the rules too

`python tools/hero_gate.py install` adds hooks for Claude Code to `.claude/settings.json` (that folder is not in git, so once for each copy of the project; ask the developer first). From then on Claude Code itself

- refuses to write a file of a locked phase,
- takes only words the developer really wrote for `approve` and `redo`,
- tells every new session which heroes are open,
- does not let a session end while a hero's document is behind the work.

---

## 3. Getting ready

### Read first

| Read | For |
|---|---|
| `docs/Design/Heroes.md` | role, trained where, the abilities of each level |
| `docs/Design/Sects.md`, `docs/Design/Age_1_<Culture>.md` | the people it belongs to, its building, its story |
| `docs/Design/Art_Direction.md` § 3 and 4 | light, palettes by culture, what may glow and how strongly, where the player's colour goes |
| `docs/Design/Art_Direction.md` § 6.13, 6.14, 14 | the creatures and units it stands beside, the one body size for people on foot |
| `docs/Design/Sky_And_Weather.md` | the day of 15 minutes and the skies it will be seen under |
| the hero's folder under `Assets/GameData/TechTree/` | what it looks like today, its scripts, its abilities |
| `docs/Art/Heroes/` | what earlier heroes already own: shapes, colours, signs. Do not take them twice |

### Facts to check again

Read on 2026-12-29. They change, so read them again and write what you find into the brief.

| What | Value | Where |
|---|---|---|
| Camera when a match starts | 47° down, turned 45°, 37.5 m away, lens 40° | `CameraController.asset` |
| One metre on a 1080p screen | 40 pixels. A line thinner than 25 mm is less than one pixel | worked out from it |
| A soldier | 1.8 m tall | `Art_Direction.md` § 14 |
| Heroes are drawn larger | 1.18 times | `UnitWorldScale.asset`, `eliteScale`. The Ledger's prefab takes it back with a scale of 0.85 |
| Player colours | 12, blue to maroon | `FactionColors.ColorPool`, also in `kit/colour.py` |
| Full model to light model | at 0.7 of the screen's height, gone at 0.005 | `LedgerHeroAuthor.cs` |
| Taken colours | violet is the curse, cyan is veilstone. The Ledger's lines are cyan | `Art_Direction.md` § 3.4 |

### Tools

Blender 5.1 as a Python module, no window. Python 3.13.

```
pip install bpy==5.1.2 numpy opencv-python-headless pillow cairocffi        Linux
pip install bpy==5.1.2 numpy opencv-python-headless pillow pycairo          Windows
pip install ziglang                                                         only if there is no gcc or clang
```

Everything heavy goes to the system's temp folder (`TWB_WORK` puts it elsewhere). The kit has run on Linux only. Its painter compiles for Windows as well, but nobody has run it there yet. If something stops, fix the kit and say so in the phase's document.

### Where things live

```
docs/Art/Hero_Blueprint.md                      this file
docs/Art/Heroes/<Hero>/                         0_Brief.md to 7_In_Game.md, STATUS.md (written by the lock)
                       sheets/                  what the developer saw
                       numbers/                 what was measured
tools/hero_gate.py                              the lock
tools/blender/heroes/make.py                    one command for each phase
                     kit/                       shapes, baking, painting, colour, pictures, measuring, export
                     <hero>/hero.py             everything that is this hero's own
                     ledger/                    the Ledger, complete. The example to copy from
                     lampkeeper/                a person, only to show how one is built (chapter 7)
Assets/GameData/TechTree/.../Units/<Hero>/Art/  model, sheets, materials. Only from phase 7 on
```

### How the kit learns about a hero

Write `tools/blender/heroes/<hero>/hero.py` with a class `Hero` based on `kit/hero.py`. `ledger/hero.py` is a full example. Metres, up is +Z, the hero looks toward -Y, its left hand is on +X.

| Fill in | In phase | It says |
|---|---|---|
| `concepts()`, `PICK` | 1 | your three or more ideas, and the one you would take |
| `model()`, `bones()`, `pose()`, `POSES`, `CLEAR`, `LAYERS` | 2 | the parts, the skeleton, every pose it must hold, what may never touch, which cloth lies over which |
| `ZONES`, `LOWER`, `CLIMB`, `FOCAL_POINT`, `AROUND` | 2 | which part belongs to which area, and where the eye goes |
| `value()`, `art()`, `VALUE_CHOICE` | 2 | how light each part is at its foot and at its top, the drawn lines, the open choice |
| `ramp()`, `player()`, `GLOW`, `PALETTE`, `COLOUR_CHOICE` | 3 | which colours a material takes, where the player's colour is, the open choice |
| `FOCAL`, `QUIET`, `CLOSEUPS`, `lamps()`, `extras()` | 4 | where fine detail belongs, the close-ups, its own light, what floats |
| `DROP`, `clips()`, `FEET`, `axes()` | 6 | what the light model leaves out, the movements, the soles, the hinges |

```
python tools/blender/heroes/make.py <Hero> clay | values | colour | model | field | preview | export
```

Each command draws the phase's sheet into `sheets/`, writes its measurements into `numbers/`, and takes four to twelve minutes on two cores. With `TWB_DRAFT=1` it draws rough pictures in about half the time, for your own eyes.

---

## 4. The principles

The developer pointed to Valve's [Dota 2 character art guide](https://help.steampowered.com/en/faqs/view/0688-7692-4D5A-1935). Read it once. This is what it asks for and where it is checked:

| Principle | Checked by |
|---|---|
| The outline alone says who it is and where it faces | S1 to S5, B4 |
| The pose shows its character | S1, R1 |
| Light rises from dark feet to a light head. The strongest contrast is high on the body | V1, V2, V4 |
| Light and dark work in grey before there is any colour | all of phase 2, C1 |
| One main colour, a second, an accent. Everything else is mixed from them | C2 |
| Strong colour is rare, high up and small. The lower body stays muted | C3, C8 |
| Detail fills a small share of the figure. What is smaller than a pixel in the game is noise | M1, R6 |
| The view from the game's camera counts more than the portrait, by day and by night | S5, V6, all of phase 5 |

---

## 5. The phases

"Kit" marks what `make.py` measures. Everything else you judge by looking, with the picture as evidence. The last column is the Ledger's result, `accepted` where it missed the target and the reason stands in its document.

### Phase 0: Brief

**Goal.** Know what the developer asked for, what the game already says about this hero, and what nobody may change.

1. `start` the hero. Copy the developer's message into the brief word for word, then say in one line what you take it to mean.
2. Read the list in chapter 3. Write down at least five facts, each with the file it came from.
3. List every movement it needs: idle, run, turn, attack, each ability by its name, death. Say which are clips and which are code.
4. Write what others already own. A hero next to the Ledger cannot be a spider, and cannot glow cyan or violet.
5. Say what must be understood at first sight, in one sentence. The Ledger's was: a computer that walks. Every later choice is tested against it.
6. Write down what you had to assume. He sees that list with phase 1.

**Traps.** Numbers from memory. Two rules of the project that contradict each other: name both and ask.

### Phase 1: Silhouette

**Goal.** Find the shape. The hero is recognised, and its facing read, from the black outline alone.

1. **Build one body for all concepts,** the same legs, height and stance, so that only the idea is compared. The Ledger's four shared one five-legged base.
2. **Give each concept one sentence and one dominant shape.** Ring, barrel, shard, book. If two concepts share their main shape, one of them is not needed.
3. **Model big shapes only,** 30 to 60 parts from `kit/shapes.py`, in plain clay. No pattern, no small parts.
4. **Pose it doing something.** One hand raised, weight on one side, nothing mirrored.
5. **Run `clay`.** It shows each concept from the hero angle and the game's camera, its outline beside a soldier, its eight facings, and how much of the outline changes when it turns its back.
6. **Look at the eight black outlines side by side.** If your favourite has the worst number, believe the number and change the shape.
7. **Turn and step it.** Whatever turns against something else is tested through a full circle, also with the legs lifted (`mesh.touching`).

| Id | Check | Target | Kit | The Ledger |
|---|---|---|---|---|
| S1 | Different ideas shown | 3 or more, each known by its own main shape |  | 4, one idea each: ring, barrel, shard, book |
| S2 | Outline that changes when it turns its back | 33 % or more, a person 45 % or more | yes | 36 % (A 36, B 40, C 35) |
| S3 | Height beside a soldier | as the brief says |  | 3.7 m, twice a soldier |
| S4 | Beside its neighbours in black | taken for none of them |  | no unit of the game has five legs or a book |
| S5 | Main shape at true game size | still clear in every facing |  | book, arms and ribbon are clear in all eight |
| S6 | Turning and working without hitting itself | 0 touches in the poses it needs |  | 0 of 60 angles, legs at rest, walking and lifted 30 cm |

**On the sheet.** One sheet: every concept in clay from the hero angle and from the game camera, its black outline beside a soldier, its eight facings, and which one you would pick.

**Ask.** Which one, and what would he change? Say which you would take and why.

**Traps.**
- A figure as wide from behind as from the front hides its facing. The Ledger's book scored worst (31 %) until it leaned back like a lectern and got a ribbon that trails behind it.
- Both arms held forward look like a sleepwalker.
- A concept that only looks good in the portrait. The small pictures decide.

### Phase 2: Values

**Goal.** Decide light and dark in grey. The eye goes to the focal point, the feet stay quiet, no colour hides a mistake.

1. **Build the chosen concept as the mesh the game will get.** Every piece is a `Part` with a clear name, one bone and one material. Pieces that repeat share their paint (`share`, `copy`): that is where the texels come from.
2. **Settle all geometry that moves before you paint.** Fold it, stretch it, turn it. Run `measure.touches` over every pose in `POSES`. The paint depends on the shapes.
3. **Write the plan of light.** Each part gets a lightness at its foot and one at its top. This scale worked:

   | Area | Lightness, 0 to 1 |
   |---|---|
   | Feet | .10 to .20 |
   | Legs | .22 to .41 |
   | Body, dark machinery | .11 to .38 |
   | What surrounds the focal point | .13 to .23 |
   | Arms, shoulders, trim | .44 to .82 |
   | Focal point | .70 to .86 |

4. **Draw the lines** in `art()`: seams, rivets, grooves, figures, the hero's own signs. They are in metres and stay the same width on every piece.
5. **Run `values`** and look at the five flat tones first. If the figure falls apart there, colour will not save it.
6. **Find the one open choice** and paint both sides of it, for example dark or light pages. Put it on the sheet as two pictures with your pick marked.

| Id | Check | Target | Kit | The Ledger |
|---|---|---|---|---|
| V1 | Lightness climbs to the focal point | feet < legs < body < focal point | yes | feet 13 < legs 22 < arms 36 < crystal 79 |
| V2 | Focal point against what surrounds it | 40 steps lighter or more (0 black, 100 white) | yes | crystal 79, pages 19: 60 steps |
| V3 | No pure black, no pure white | everything between 8 and 92 | yes | 8.5 to 91.5 |
| V4 | Lower body quieter than the upper body | smaller spread of lightness | yes | lower body 10, upper body 22 |
| V5 | Five flat tones | still the same figure |  | crystal, book, arms and legs stay apart |
| V6 | True size on dark, mid and light ground | every limb seen, or the loss named and carried on |  | clear on mid and light ground, legs lost on dark ground (accepted) |
| V7 | Texture sheet | 2048, 300 texels a metre or more | yes | 2048, 89 % filled, 335 texels a metre |

**On the sheet.** One sheet: the painted hero in grey, the same in five flat tones, lightness by body zone, front and back from the game camera, true size on dark, mid and light ground, and the open choice side by side.

**Ask.** The open choice, and what colour the glow or the main cloth should take.

**Traps.**
- A dark figure on dark ground. The Ledger's legs vanished there. It was said openly, carried on, and mended with wider lines and lighter edges.
- Turning over legs that stand still proves nothing. The turntable cut through a thigh only in the middle of a step.
- A picture that burns out to white: change the lamp, not the paint.

### Phase 3: Colour

**Goal.** Add hue and strength of colour to the approved lightness. The player's colour is found at once, front and back.

1. **Name three source colours:** main, second, accent. The Ledger: brass, midnight, cyan. Every other colour is a blend of them with grey.
2. **Give every material a ramp** from dark to light in `kit/colour.py`. All shadows lean toward one cold colour and all lights toward one warm colour. That is what makes one family of many materials.
3. **Keep the lightness.** The kit changes hue and strength only, so what he approved in phase 2 stays true.
4. **Place the player's colour** on the focal point and on something large that is seen from behind. The Ledger: crystal, ribbon, page tabs.
5. **Set the glow last.** One colour, few lines, brightest at its source and fading outward. If two glowing things compete, turn one down: the page streams went to 58 % so that the runes lead.
6. **Run `colour`** and look at the twelve small players first, then at the same picture in grey.
7. **Try the open choice against all twelve players.** Oxblood lost because brown and maroon players vanished on it, verdigris because the teal one did.

| Id | Check | Target | Kit | The Ledger |
|---|---|---|---|---|
| C1 | Lightness kept from phase 2 | average drift under 1 | yes | 0.0 |
| C2 | Source colours | 3: main, second, accent; the rest are blends of them |  | brass, midnight, aether cyan |
| C3 | Colour strength from feet to top | climbs, the top 3 times the feet or more | yes | 8 at the feet, 17 at the thighs, 42 on the arms, 54 on the book's trim |
| C4 | Player colour, share of the figure | 8 to 20 % from the front and from behind | yes | 10 % front, 16 % back |
| C5 | Glow, share of the figure | 5 % or less from either side | yes | 4 % front, 3 % back |
| C6 | The 12 players told apart, front and back | closest pair 10 or more | yes | black and brown from behind, 14.2 |
| C7 | Focal point in every player's colour | 20 steps lighter than what surrounds it | yes | weakest is black: 36 against 14, 22 steps |
| C8 | Head-room for the game's light | no channel under 8 or over 243 of 255 | yes | 8 to 243 |

**On the sheet.** One sheet: the coloured hero large and close up, the three source colours, the same picture in grey, game camera front and back, dark ground, the open choice side by side, and all 12 player colours front and back.

**Ask.** The open choice, with the player it fails for. Whether the glow leads or shouts.

**Traps.**
- Cyan, violet and pure white already mean something on the map.
- Signs that look Norse belong to the Feraldis. Draw a script of the hero's own.
- A pale player turns a crystal into one flat white. It needs lit edges and three tones.

### Phase 4: Model

**Goal.** Finish the model. Rich detail where the eye should stay, calm surfaces everywhere else, nothing that floats or cuts through.

1. **Look before you add.** Take the eight close-ups that `model` saves in `numbers/`, open each at full size, and list everything that looks unfinished. That list is the work of this phase.
2. **Spend detail where the eye goes.** On the Ledger: cut facets and broken planes in the crystal, a frame round the counter, punched cards, a gauge, a lens, cogs that mesh.
3. **Ask of every part: what holds it, what does it do?** Axles for cogs, hinges for covers, straps for plates. A part without an answer goes.
4. **Leave large areas empty,** and choose which. The Ledger's covers and legs rest the eye.
5. **Bake the light of its own glow** with real shadows (`lamps()`), and decide how much of it each material shows. Metal takes little: with too much of it the brass turned pink.
6. **Run `model`** and read the map of detail. Light areas should be where you want the eye.

| Id | Check | Target | Kit | The Ledger |
|---|---|---|---|---|
| M1 | Fine detail where the eye should go | focal zones 35 % busy or more on average, resting zones under 30 % | yes | counter 67, arms 45, crystal 36, pages 35; legs 27, cover backs 18 |
| M2 | Triangles, full model | about 16,500 or fewer | yes | 16,441 |
| M3 | Parts through parts | 0 in every pose, exceptions named | yes | 0, legs lifted up to 28 cm, book folding |
| M4 | Everything is held by something | an axle, hinge, strap or seam for every part |  | axles, pins, rams, straps of brass; nothing floats but the runes |
| M5 | Looked at up close | 8 angles that are not on the sheet, every fault fixed or named |  | 8 angles looked at first, every fault on the list mended |
| M6 | Lightness by zone | within 6 of phase 2, or the reason named | yes | largest step 6, at the feet, for the cuff they got in phase 5 |

**On the sheet.** One sheet: the finished hero, four close-ups named by what they show, before and after, one calm area, and the map of where fine detail sits with its share by zone.

**Ask.** Too busy, too plain, focal point strong enough? One question for each addition he has not seen.

**Traps.**
- A close-up that does not show the part it is named after. Find the angle first, in clay.
- Parts that fit at rest and cut through each other in a pose. Every pose, not only the pretty one.
- Detail finer than 25 mm on parts that are only ever seen from above.

### Phase 5: Battlefield

**Goal.** See it as the player will: true size, among soldiers, on every ground, by day and night, in every colour.

1. **Run `field`.** It puts the hero at true size between soldiers of two armies, on five grounds, by day and by night, in twelve colours.
2. **Then take it to the project's real maps** and the game's own light. `preview` writes the model without clips. Put it under `Assets/_HeroPreview/`, look at it on two maps in the morning, at noon, in the evening, at night and in rain, save the screenshots in `sheets/`, and take the folder out again. The Ledger's round skipped this: only in the game did its brass turn lemon yellow.
3. **Look at the pictures at 100 %,** not enlarged. Find it in one second, tell where it faces, name its player.
4. **Mend what fails with light, not with outline tricks:** a thin rim on dark feet, a lighter spine, a pool of light under it at night.
5. **Show the weakest case on the sheet.** For the Ledger it was a purple player beside the curse's crystals.

| Id | Check | Target | Kit | The Ledger |
|---|---|---|---|---|
| B1 | Outline that stands out from the ground | 90 % or more, on dark rock 75 % or more, day and night | yes | 90 to 100 %, lowest on dark rock by day |
| B2 | Drawing the eye in its own army | first or level in 9 of 10 scenes | yes | 9 of 10, a siege engine leads on snow by day |
| B3 | The 12 players, front and back, day and night | closest pair 10 or more | yes | teal and cyan by night from the front, 12.4 |
| B4 | Eight facings at true size | all told apart |  | open book, arms and crystal point forward in all eight |
| B5 | Mistaken for something else on the map | never: not curse, veilstone or a building's light |  | a purple crystal among violet curse crystals (accepted) |
| B6 | Seen in the game's own light and colour grading | yes, on the project's real maps |  | stand-ins, not the game's light (accepted) |

**On the sheet.** One sheet: a battle at true 1080p size by day and by night, every ground enlarged with its number, eight facings, 12 players front and back, and the weakest case shown openly.

**Ask.** Does it stand out enough, or too much? What to do about the weakest case?

**Traps.**
- Stand-in soldiers and grounds hide the game's colour grading.
- Counting on the health bar and the ring to find the hero. Take them away for the test.

### Phase 6: Motion

**Goal.** Make it move, and make the files Unity needs. Its weight and its character show in the walk.

1. **Decide clip or code.** What moves the same way every time is a clip. A walk in every direction, looking at a target or folding halfway is code. The Ledger is all code, soldiers are clips.
2. **Start with the walk,** its weight tells who it is. A foot that touches the ground stays where it is until it lifts.
3. **Test it at the speed the unit really has,** boosts included, not at the speed that looks nice. The Ledger runs at up to 7.5 m/s.
4. **Give arms and hands the most time.** The developer looks there first. Watch each movement from four sides at full frame rate.
5. **Cloth hangs when the hero stands** and flows only when it runs.
6. **Make the light model** on the same sheet: fewer sides, and the parts under two pixels left out (`measure.thin` lists them).
7. **Run `export`,** which writes the FBX, reads it back in and compares every corner.
8. **Film every movement** before he sees any of it. Look at one picture in twenty on a contact sheet first, then render once.

| Id | Check | Target | Kit | The Ledger |
|---|---|---|---|---|
| R1 | Every state and ability has a movement | the list in the brief, none missing |  | idle, walk, run, turn, work, fold, shut down, wake |
| R2 | Planted feet | slide under 5 mm at every speed the unit can have | yes | 0.00 mm from 1 to 5 m/s in 12 directions |
| R3 | Parts through parts while moving | under 5 % of the pictures, each one named | yes | 0 of 144 at 3 m/s, 2 of 60 at 5 m/s |
| R4 | Looping clips | gap under 1 mm | yes | 0.00 mm, three clips |
| R5 | Arms and hands | watched from four sides at full frame rate, every fault fixed |  | hands reach the screen at every lean, watched in a one minute video |
| R6 | Light model | about 6,900 triangles; 5 % of pixels or fewer differ at game zoom | yes | 6,835 triangles, 2 % of pixels |
| R7 | The file read back in | worst vertex under 0.1 mm at rest and in every clip | yes | 0.0 mm at rest and in five clips |
| R8 | Scripts and shaders | 0 errors against the project's own versions |  | 0 errors, URP 14 to 17.7, C# 9 |

**On the sheet.** A video of every movement at full frame rate, and one sheet: the walk cycle picture by picture, every state, the two detail levels at game zoom, the skeleton.

**Ask.** Weight and speed of the walk. Is any movement missing, is any of them wrong?

**Traps.**
- A root bone that carries a turn: Unity lays the hero on its back.
- Attack clips that loop. The game starts them once for every blow.
- A shooter whose arrow leaves before the string does: the clip begins `releaseSeconds` before the shot.

### Phase 7: In Game

**Goal.** Put it into the game, see it in real matches, and leave the project tidy.

1. **Write an author script** in `Assets/GameSystems/Editor/PrefabAuthoring/`, as `LedgerHeroAuthor.cs` does: one menu entry that sets the import settings and builds the prefab, so that a new export goes in with one click. Keep the prefab's GUID.
2. **Fit what the player clicks:** collision radius, click box, ring, health bar. A large hero needs a larger reach as well.
3. **Play real matches** on two maps with different light. Idle, run, turn, fight, every ability, death, a change of owner.
4. **Measure the frame time** with and without it.
5. **Leave play mode** when you are done, and say that you did.
6. **Write its look into the project:** a section in `docs/Design/Art_Direction.md`, a line in `CHANGELOG.md`, and the culture's page if it says how the hero looks.
7. **List the old files.** Delete them only after his yes.

| Id | Check | Target | Kit | The Ledger |
|---|---|---|---|---|
| G1 | Console | no new error or warning |  | no new error |
| G2 | Real matches | 2 maps with different light: idle, run, turn, fight, every ability, death |  | Yiel Lymwérra and a test scene (accepted) |
| G3 | Frame time | no slower than the unit it replaces |  | not compared (accepted) |
| G4 | Player colour | the owner's, and the new owner's when that changes |  | read from the owner, again when he changes |
| G5 | Click box, ring, health bar, collision radius | fit its real size |  | radius 1.4, click box 2.6 x 4.2 x 2.6 m, bar at 4.5 m |
| G6 | Death | plays to the end, nothing left behind |  | shuts down, falls apart, dissolves after 8 s, no blood |
| G7 | Borders and rings on the ground | not painted on its body |  | lines stay on the ground |
| G8 | Play mode | off again after the last test |  | off |
| G9 | Look written into the design docs | Art_Direction.md and CHANGELOG.md name it |  | both name him, how he looks stands in Age_1_Alanthor.md |
| G10 | Old files | listed for the developer, deleted only after his yes |  | listed, then deleted after his yes |

**On the sheet.** A video or pictures from real matches on two maps, and the list of what was changed in the project.

**Ask.** Look and movement in the game, and one question for each decision that is his: old files, sizes, sounds.

---

## 6. How the Ledger is painted

The order matters, big to small. `kit/paint.py` and `kit/colour.py` do all of it. The numbers are for lightness from 0 to 1 and widths in metres.

| Step | How much |
|---|---|
| Slope from the part's foot to its top | the two values from the plan of light |
| Light from above | +.06 on what faces up, -.05 on what faces down |
| Shade between the parts, baked with the ground | takes up to 66 % of the light, 22 % on glowing parts, 45 % on skin |
| Metal: a bright band of sky, a dark horizon, a little light from the ground | +.15, -.075, +.045 |
| Three passes of strokes, along the form, across it on metal | 20 x 7 cm, 11.5 x 3.6 cm, 6 x 1.8 cm, each .04 to .026 lighter or darker. Half as strong on metal, skin and crystal |
| Drawn lines | dark ones take 70 % of the light, light ones add 30 %. Seams 12 to 20 mm, fine marks 7 to 10 mm |
| Lit edges, 10 to 18 mm wide | gold .21, brass .17, steel .15, enamel .13, leather .12, iron .09, cloth .08, skin .03 |
| Chips on worn edges | gold, brass, bronze, enamel, leather and wood only, in patches |
| Glow lines last | lightness .70 under them, in a dark bed 1.9 times as wide |
| Limits | nothing under .085 or over .915 |

Colour then adds, without touching the lightness:

- **A ramp for each material,** shadows toward midnight, lights toward pale gold.
- **Less strength low, more high:** 62 % at the feet, 108 % at the top.
- **A wandering hue:** two more fields of strokes shift it by a few steps, so that no area is one flat colour.
- **Patina** in the crevices of brass and gold.
- **Light lines on enamel, page and cloth turn to gold,** like inlay.
- **The player's colour in three tones,** deep, true and pale, picked by the painted lightness. Black and brown get a floor so that folds survive.

---

## 7. If the hero is a person

Most heroes are. The Ledger is a machine, so this chapter comes from the Scout, the soldiers and the Workers, and from a test person made with the kit. **No person drawn with this kit has been in front of the developer yet.** Expect more rounds than the Ledger took.

**What he will accept**

- **A real human figure with true proportions,** as tall as a soldier. No larger head, no larger hands, no freehand face. All three were tried and turned down.
- **Hands that close round what they hold.** The wrist follows the shaft in every picture of every clip.
- **A face only if it comes out well.** It is under 10 pixels wide in a match. Otherwise give the hero a helmet, a hood or a mask, which was his own way out: "just give him a helmet and call it a day".
- **An outline made by what the hero wears and carries:** a hat, a cloak on one side, a staff taller than itself. The Scout's outline changed by 71 % when he turned his back.
- **A death like the soldiers',** forward onto the ground, with what it held beside it. No blood unless he asks for it.
- **A rider and its mount as one model** with one skeleton.

**How the kit builds one.** `lampkeeper/hero.py` does every step below. He is no hero of the game and his detail is far below the bar: his busiest area reaches 19 % where the Ledger's has 66 %. Take the way, not the look.

| Step | With |
|---|---|
| The figure: height, sex, age, muscle, weight | `body.Body(1.78, male=1, age=.5)`. MakeHuman's mesh, public domain, fetched with git the first time |
| Closed hands, and the line a shaft runs along in them | `fist("R")`, `grip["R"]` |
| Skin that shows: head, hands, forearms. Leave out what is covered | `skin(name, areas)` |
| Clothes that lie on the body: shirt, trousers, boots | `shell(name, areas, material, distance)` |
| Clothes that hang: skirt, hood, cape, cloak | `shapes.drape`, a formula for the place and one for the weights |
| Fewer faces on the same paint. The figure is far too dense as it comes | `shapes.lighter(part, .35)`. Head and both hands of the test person take 5,600 of his 15,300 triangles |
| A stance: feet on their places, the staff upright in the hand, the wrist bent as little as possible | `mesh.fk`, `mesh.reach`, `mesh.hold` |
| Proof that no layer of cloth stands out through the next | `LAYERS`, `measure.pokes`. On the test person it still finds the shirt through the cape at 48 corners |
| Lightness by area without what is hidden under other clothes | `HIDDEN = .25` |
| Proof that feet do not slide | `FEET`, and `speed` on the clip |
| Eyes, brows, hems on the body's own charts | paint by place: in `surface()`, `q.P` holds where every texel is |

The game's own bodies are the other way in: `WorkerRagged.fbx`, `ScoutAlanthor.fbx`. `tools/blender/riders_and_workers/soldier_heads.py` reads them back. Those units have normal maps baked from a sculpture, which this kit does not make.

---

## 8. Already turned down

His words, from the Ledger, the Scout, the soldiers and the Workers. Do not offer these again.

| He said | So |
|---|---|
| "character looks cartoonish. and has swolen cheeks/lips, strange ears" | no freehand faces |
| "lookup a basic human shape, and model from there" | a real body first |
| "I don't like the worker looking like a dwarf, he should look like the other units" | one body size, true proportions |
| "These look like rubbish. I expect the same LOD as in the ledger" | no hero patched together from old pieces |
| "sword arm animations are baaad" | arms and hands get the most time |
| "the archer's arm is clipping, and his face looks very bad" | watch every clip from four sides |
| "I don't like the hair and the folds on the coat" | few, large folds that follow the body. Tidy hair, or a hat |
| "Make sure that the scarf only flows when running." | cloth hangs when the hero stands |
| "strapping shields to the horse and calling it armor is strange" | armour is made for the body that wears it |
| Blood on the Ledger: no. An attack animation for it: no | ask before adding either |

---

## 9. Working with the developer

- **He asked for feedback at the end of each step.** One sheet, two to four numbered questions, your recommendation in each. He answers by number: "1 - dark pages, 2 - cyan".
- **Say the weak spot yourself,** with its number, before he finds it.
- **He notices** arms, faces, cloth, whether a unit fits its neighbours, and whether Unity was left in play mode.
- **Look at what other sessions changed** before you match terrain, light or neighbours. Several work on this project at once.
- **Ask before** deleting a file, adding a package, changing game rules or starting a build. Commit only when he says so.
- **While something runs long,** tell him in one line what is done and what is left.

---

## 10. Traps in Unity

| Trap | What to do |
|---|---|
| Model lies on its back, or is 100 times too large | the FBX stands Y up and looks along +Z, no node carries a turn or a scale, `bakeAxisConversion` is off |
| A new `AssetPostprocessor` makes Unity import every model again | set import settings in the author script |
| Lines of a territory are painted across the body | the shader writes its rendering layer in its main and depth-normals passes (`_WRITE_RENDERING_LAYERS`), as `LedgerBody.shader` does |
| Colours differ from the sheet | the game's sun and grading. Compare a screenshot with the sheet and correct the material. The Ledger: light at .62, strength of colour at .82 |
| The hero stands still for two seconds when it dies | the entity lives on for a moment. Start the ending from its health, not from its removal |
| Soldiers walk through it | `Radius` on the unit asset, and `SolidBodyTag` if others should walk round it |
| Its blows fall short after that | reach has to count from its edge |
| A prefab in a SubScene loses its scripts | keep it out of SubScenes |
| Textures in the FBX | name none. The author script assigns materials |
| Optimised rigs jump when they are culled | never set `rootBone` on them |
| Two sessions on one editor take each other's answers | one session at a time on the editor |

`LedgerBody.shader` fits every hero the kit paints. It reads three sheets: `_Albedo`, `_Glow` (red the lines, green halo and glints, blue the light they throw) and `_Mask` (red the player's area, green its kind, blue the phase of the pulse).
