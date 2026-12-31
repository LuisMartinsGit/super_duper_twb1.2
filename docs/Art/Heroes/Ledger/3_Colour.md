---
hero: Ledger
phase: 3
name: Colour
status: approved
round: 1
opened: 2026-12-23
sent: 2026-12-23
approved: 2026-12-23
seal: bb4e2e41bf8a
work: 
---
# Ledger, phase 3: Colour

## Goal
Add hue and strength of colour to the approved lightness. The player's colour is found at once, front and back.

## Carried in
- Dark pages, neon in cyan for everybody.
- Holographic runes float over the pages: his second message. They must not look Norse.
- The legs need lighter edges and wider lit channels, V6.
- Lightness is approved: colour may not change it.

## What I made
The grey painting mapped to colour, texel by texel, its lightness kept. Three source colours: brass, midnight, aether cyan. Every material has a ramp from dark to light whose shadows lean to midnight and whose lights lean to pale gold: brass, gold, bronze on the legs, iron, steel, page, ivory. Strength of colour climbs with height. Patina sits in the crevices of brass, the hue wanders with the brush.

Ten runes float over the open pages, five a side, 32 to 43 cm tall, in two depths. The script was drawn for him: rings, arcs, ticks, star charts. They fade as the book folds. The glow has a phase, 0 at the crystal and 1 at the shins, so its pulse runs outward.

The player's colour is worked out in the shader: a deep, a true and a pale tone for the crystal, picked by its painted lightness, and cloth with a floor for black and brown so that folds survive.

![The Ledger in colour, close up, in grey, from the game camera, three covers, twelve players](sheets/3_colour.jpg)

## Decisions
- **Chosen:** midnight enamel for the covers, because brass and cyan stand out most on it and only a black player's ribbon comes close (16).
- **Chosen:** the player's colour on crystal, ribbon, page tabs and the gems of the covers: 10 % from the front, 16 % from behind.
- **Chosen:** streams on the pages at 58 % of their strength, because the runes above them have to lead.
- **Turned down:** oxblood leather, because brown and crimson players nearly vanish on it (18 and 28).
- **Turned down:** verdigris copper, because a teal player's ribbon almost disappears on it (10).
- **Turned down:** runes with straight staves, because they would read as Feraldis.

## Checks
| Id | Check | Target | Result | Evidence | Verdict |
|---|---|---|---|---|---|
| C1 | Lightness kept from phase 2 | average drift under 1 | 0.0 | numbers/3_colour.txt | pass |
| C2 | Source colours | 3: main, second, accent; the rest are blends of them | brass, midnight, aether cyan | sheets/3_colour.jpg | pass |
| C3 | Colour strength from feet to top | climbs, the top 3 times the feet or more | 8 at the feet, 17 at the thighs, 42 on the arms, 54 on the book's trim | numbers/3_colour.txt | pass |
| C4 | Player colour, share of the figure | 8 to 20 % from the front and from behind | 10 % front, 16 % back | numbers/3_colour.txt | pass |
| C5 | Glow, share of the figure | 5 % or less from either side | 4 % front, 3 % back | numbers/3_colour.txt | pass |
| C6 | The 12 players told apart, front and back | closest pair 10 or more | black and brown from behind, 14.2 | numbers/3_colour.txt | pass |
| C7 | Focal point in every player's colour | 20 steps lighter than what surrounds it | weakest is black: 36 against 14, 22 steps | numbers/3_colour.txt | pass |
| C8 | Head-room for the game's light | no channel under 8 or over 243 of 255 | 8 to 243 | numbers/3_colour.txt | pass |

## Problems and fixes
- The legs vanished on dark ground (V6 of phase 2): lit channels wider, knee rings lit, edges of feet and shins 1.4 to 2.3 times stronger.
- With a pale player the crystal was one flat white. It got glints along its cut edges and three tones instead of one.
- Hardest players to tell apart: black and brown from behind, red and crimson from the front. Both stay above 14.

## Files
- `tools/blender/heroes/ledger/hero.py`: which material takes which ramp, where the player's colour is
- `tools/blender/heroes/ledger/runes.py`: the script, its sheet, where the ten runes float
- `tools/blender/heroes/kit/colour.py`: the ramps and the player's tint
- `numbers/3_colour.txt`: the measurements

## How to rebuild it
```
python tools/blender/heroes/make.py Ledger colour
```
About five minutes, most of it the twelve players.

## Questions for the developer
1. Are you happy with midnight for the cover, and would you change anything about the runes?
2. What is the triangle limit? He is at 13,900.

## His answer
Asked on 2026-12-23.

**Approved, 2026-12-23:**
> Use midnight, we worry about triangle limit later.

## Carried into phase 4
- Midnight covers. The runes stay as they are.
- The triangle limit comes later: put detail where it is seen, count at the end.
- What still looks unfinished up close: crystal, drum, forearms, the pillar behind the drum.

