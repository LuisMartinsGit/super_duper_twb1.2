---
hero: Ledger
phase: 4
name: Model
status: approved
round: 1
opened: 2026-12-23
sent: 2026-12-23
approved: 2026-12-23
seal: a1261515807c
work: 
---
# Ledger, phase 4: Model

## Goal
Finish the model. Rich detail where the eye should stay, calm surfaces everywhere else, nothing that floats or cuts through.

## Carried in
- Midnight covers. The runes stay as they are.
- The triangle limit comes later: put detail where it is seen, count at the end.
- What still looks unfinished up close: crystal, drum, forearms, the pillar behind the drum.

## What I made
First eight close-ups from angles nobody had asked for, and a list of everything that looked unfinished. Then the model:

- **Crystal:** a cut gem with broad and narrow facets and a crown, broken planes inside, five small shards round its foot. Its light on the pieces near it is baked, with real shadows.
- **Counter:** two rails and pointers frame the row being read, five punched cards loop out below the drum.
- **Arms:** a pressure gauge on one forearm, a lens on the other, finger tendons, a wrist ring, pins at every joint.
- **Behind the drum:** three cogs whose teeth mesh as they turn, two lift rams.
- **Covers:** a faint star chart, close in lightness to the enamel. Everything else on them stays empty.

![The finished Ledger, four close-ups, before and after, a calm area, where fine detail sits](sheets/4_model.jpg)

## Decisions
- **Chosen:** detail only round the crystal, on counter and arms, because the camera looks down on them. Covers and legs rest the eye.
- **Chosen:** lines on the shins that fade out before the feet, because a bright foot pulls the eye to the ground.
- **Chosen:** a small glowing drop under the belly. New, so the developer was asked. It stays.

## Checks
| Id | Check | Target | Result | Evidence | Verdict |
|---|---|---|---|---|---|
| M1 | Fine detail where the eye should go | focal zones 35 % busy or more on average, resting zones under 30 % | counter 67, arms 45, crystal 36, pages 35; legs 27, cover backs 18 | numbers/4_model.txt | pass |
| M2 | Triangles, full model | about 16,500 or fewer | 16,441 | numbers/4_model.txt | pass |
| M3 | Parts through parts | 0 in every pose, exceptions named | 0, legs lifted up to 28 cm, book folding | numbers/4_model.txt | pass |
| M4 | Everything is held by something | an axle, hinge, strap or seam for every part | axles, pins, rams, straps of brass; nothing floats but the runes | sheets/4_model.jpg | pass |
| M5 | Looked at up close | 8 angles that are not on the sheet, every fault fixed or named | 8 angles looked at first, every fault on the list mended | sheets/4_model.jpg | pass |
| M6 | Lightness by zone | within 6 of phase 2, or the reason named | largest step 6, at the feet, for the cuff they got in phase 5 | numbers/4_model.txt | pass |

## Problems and fixes
- The crystal's light turned the brass pink. Each material now takes its own share of it: pages .84, iron .46, brass .09.
- The cogs' teeth cut through each other. A search over overlap and phase, 16 positions a tooth, found a mesh that never collides.
- A white player's crystal had no facets. Inner planes were made crisp, laid over the brushwork.
- The close-up of the cogs from the front showed nothing. It was taken from behind, that is where they are.

## Files
- `tools/blender/heroes/ledger/model.py`: the final mesh
- `tools/blender/heroes/ledger/lines.py`: gauge, cards, tendons, star chart
- `numbers/4_model.txt`: detail by zone, contacts, lightness

## How to rebuild it
```
python tools/blender/heroes/make.py Ledger model
```
About four minutes.

## Questions for the developer
1. Is the crystal large and bright enough?
2. Does any part look too busy or too plain?
3. I added a small glowing drop under the belly. Should it stay?

## His answer
Asked on 2026-12-23.

**Approved, 2026-12-23:**
> 1 - yes
> 2 - it looks good
> 3 - stays
> 
> Use stand-ins

## Carried into phase 5
- The drop stays, the crystal is bright enough, nothing is too busy.
- Stand-in soldiers and grounds: his word.
- The feet are dark: look at them on dark rock first.

