---
hero: Ledger
phase: 5
name: Battlefield
status: approved
round: 1
opened: 2026-12-23
sent: 2026-12-23
approved: 2026-12-23
seal: 5a351ff1e230
work: 
---
# Ledger, phase 5: Battlefield

## Goal
See it as the player will: true size, among soldiers, on every ground, by day and night, in every colour.

## Carried in
- The drop stays, the crystal is bright enough, nothing is too busy.
- Stand-in soldiers and grounds: his word.
- The feet are dark: look at them on dark rock first.

## What I made
A battlefield at the size of a player's screen: 70 stand-in soldiers of four kinds in two armies, a hall, trees, rocks, five grounds, day and night. The Ledger in it at true size, 29 pixels a metre with the camera assumed then, in eight facings and all twelve colours.

What the tests changed on him: the feet got a thin cuff and a spine of brass, he got a soft rim of light, and the crystal shines as bright by day as by night. At night it throws a pool of the player's colour on the ground.

![A battle at true size by day and night, five grounds, eight facings, twelve players, the weakest case](sheets/5_battlefield.jpg)

## Decisions
- **Chosen:** a brass cuff and spine on dark feet, because lighter feet would have broken the climb from dark to light.
- **Chosen:** a light version of the model for normal zoom, because 29 of 204 parts are thinner than two pixels there and shimmer.

## Checks
| Id | Check | Target | Result | Evidence | Verdict |
|---|---|---|---|---|---|
| B1 | Outline that stands out from the ground | 90 % or more, on dark rock 75 % or more, day and night | 90 to 100 %, lowest on dark rock by day | numbers/5_battlefield.txt | pass |
| B2 | Drawing the eye in its own army | first or level in 9 of 10 scenes | 9 of 10, a siege engine leads on snow by day | numbers/5_battlefield.txt | pass |
| B3 | The 12 players, front and back, day and night | closest pair 10 or more | teal and cyan by night from the front, 12.4 | numbers/5_battlefield.txt | pass |
| B4 | Eight facings at true size | all told apart | open book, arms and crystal point forward in all eight | sheets/5_battlefield.jpg | pass |
| B5 | Mistaken for something else on the map | never: not curse, veilstone or a building's light | a purple crystal among violet curse crystals | sheets/5_battlefield.jpg | accepted |
| B6 | Seen in the game's own light and colour grading | yes, on the project's real maps | stand-ins, not the game's light | sheets/5_battlefield.jpg | accepted |

## Problems and fixes
- The feet vanished on dark rock: 82 % of the outline stood out. With cuff, spine and rim light it is 90 % by day and 94 % by night.
- B5 is accepted: a purple player's crystal looks like the curse's crystals if those are violet. Shown on the sheet as the weakest case and asked.
- B6 is accepted: grounds and soldiers were stand-ins, as the developer said. In phase 7 the game's colour grading turned the brass lemon yellow, which these pictures could not show. Next time: the project's own maps.

## Files
- `tools/blender/heroes/ledger/hero.py`: the feet's inlay, EDGE_PARTS
- `tools/blender/heroes/kit/measure.py`: outline, pull and pairs, the same measures as then
- `numbers/5_battlefield.txt`: the measurements

## How to rebuild it
```
python tools/blender/heroes/make.py Ledger field
```
About eight minutes. The pictures of 2026-12-23 were taken in a browser with the same model and paint.

## Questions for the developer
1. What colour are your curse crystals? If they are violet, I can make the purple player's crystal paler or pinker.
2. Does he stand out enough among the units, or do you want more or less glow?

## His answer
Asked on 2026-12-23.

**Approved, 2026-12-23:**
> Go for 6

## Carried into phase 6
- Nothing to change on the look.
- Two models: the full one, and a light one for normal zoom.
- He walks without turning his legs, the upper body turns to where he goes.

