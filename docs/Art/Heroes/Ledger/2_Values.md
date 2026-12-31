---
hero: Ledger
phase: 2
name: Values
status: approved
round: 1
opened: 2026-12-23
sent: 2026-12-23
approved: 2026-12-23
seal: d990707ee043
work: 
---
# Ledger, phase 2: Values

## Goal
Decide light and dark in grey. The eye goes to the focal point, the feet stay quiet, no colour hides a mistake.

## Carried in
- D: book, crystal in the gutter, ribbon backwards, one hand raised.
- Straight on he is a box: the crystal has to stand out against what is behind it by light alone.
- The book must be able to fold round the crystal without touching the shoulders.

## What I made
D rebuilt as the mesh the game will get: 13,900 triangles, 65 bones, every piece with UV charts in metres on one 2048 sheet. The hinge of the book went up by 27 cm to 0.82 m above the turntable, tilted back 38 degrees, so that it folds clear of the shoulders.

Painted in grey, with brush strokes, on top of a bake of the shade between the pieces. Every part has a lightness at its foot and one at its top. Feet .10 to .20, legs .22 to .41, arms and shoulders .44 to .82, crystal .70 to .86. The light comes from above. Edges are lit and chipped, metal has a band of sky and a dark horizon, energy lines are drawn as channels.

The pages carry two rows of figures and streams that fan out of the gutter. The drum under the crystal shows number wheels: that is what makes a computer of him.

![The painted Ledger in grey, five flat tones, the game camera, dark and light pages, true size on three grounds](sheets/2_values.jpg)

## Decisions
- **Chosen:** dark pages, because the glow needs something dark behind it and the crystal stands 60 steps lighter than they are. The developer chose them.
- **Chosen:** one fixed neon colour, cyan, for all players. The developer chose it. The player's colour stays on crystal and cloth.
- **Turned down:** light pages, because the glow would be weak on them, though they read as paper at once.

## Checks
| Id | Check | Target | Result | Evidence | Verdict |
|---|---|---|---|---|---|
| V1 | Lightness climbs to the focal point | feet < legs < body < focal point | feet 13 < legs 22 < arms 36 < crystal 79 | numbers/2_values.txt | pass |
| V2 | Focal point against what surrounds it | 40 steps lighter or more (0 black, 100 white) | crystal 79, pages 19: 60 steps | numbers/2_values.txt | pass |
| V3 | No pure black, no pure white | everything between 8 and 92 | 8.5 to 91.5 | numbers/2_values.txt | pass |
| V4 | Lower body quieter than the upper body | smaller spread of lightness | lower body 10, upper body 22 | numbers/2_values.txt | pass |
| V5 | Five flat tones | still the same figure | crystal, book, arms and legs stay apart | sheets/2_values.jpg | pass |
| V6 | True size on dark, mid and light ground | every limb seen, or the loss named and carried on | clear on mid and light ground, legs lost on dark ground | sheets/2_values.jpg | accepted |
| V7 | Texture sheet | 2048, 300 texels a metre or more | 2048, 89 % filled, 335 texels a metre | numbers/2_values.txt | pass |

## Problems and fixes
- The covers swept through the shoulders on their way. Four hinge heights and two tilts were tried in a scan, 0.82 m and 38 degrees was the lowest that is clean.
- The turntable grazed a thigh, then a cog of the drum did, both in the middle of a step. Found only because the test turns the body over lifted legs too. Drum and cog went back and got smaller.
- In the browser's viewer the crystal went pure white. The viewer's lights were lowered, not the paint.
- V6 is accepted: on dark ground the legs almost vanish at true size. Told to the developer, to be mended by brighter lines and lighter edges in phase 3.

## Files
- `tools/blender/heroes/ledger/model.py`: the mesh, the skeleton, the poses
- `tools/blender/heroes/ledger/hero.py`: lightness of every part, VALUES and PAGES
- `tools/blender/heroes/ledger/lines.py`: every drawn line
- `numbers/2_values.txt`: lightness by zone

## How to rebuild it
```
python tools/blender/heroes/make.py Ledger values
```
Baking 45 seconds, painting 6, the pictures about four minutes on two cores.

## Questions for the developer
1. Dark or light pages? I would take dark ones.
2. Should the neon take the player's colour like the crystal, or stay one fixed colour such as cyan?

## His answer
Asked on 2026-12-23.

**Approved, 2026-12-23:**
> 1 - dark pages
> 2 - cyan

**Approved, he added, 2026-12-23:**
> The book should have holographic runes on top of the oages

## Carried into phase 3
- Dark pages, neon in cyan for everybody.
- Holographic runes float over the pages: his second message. They must not look Norse.
- The legs need lighter edges and wider lit channels, V6.
- Lightness is approved: colour may not change it.

