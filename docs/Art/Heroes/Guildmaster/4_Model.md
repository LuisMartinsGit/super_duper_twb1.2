---
hero: Guildmaster
phase: 4
name: Model
status: approved
round: 1
opened: 2026-12-30 13:33 +0000
sent: 2026-12-30 16:59 +0000
approved: 2026-12-30 17:37 +0000
seal: 88f32e08f9f5
work: 17d67f41435b
covers: 6
---
# Guildmaster, phase 4: Model

## Goal
Finish the model. Rich detail where the eye should stay, calm surfaces everywhere else, nothing that floats or cuts through.

## Carried in
- **His first answer:** the lid and the round door of the vault carry the player's colour, together with the cloak. The other two ways are not taken further.
- **His second:** the coins land 12 m away. The number goes into the skill's asset in phase 7, the swing that carries them so far is work for phase 6.
- **His third:** the cyan is right as it is. New detail brings no new lines of light, its share stays where it was measured: 0.7 % from the front, 2.0 % from behind.
- Colours and lightness are settled. New parts take ramps that are there already, and every area stays within 6 steps of phase 2.
- Known to be unfinished: the inside of the round door is bare, and at Seize the player looks right at it. The blades beside the vault are weak on dark ground. The eight close-ups will add to this list, and the list is the work of this phase.
- The budget is used up: 16,500 triangles. Whatever comes to him is paid for by something nobody sees.
- Fine detail belongs to the gold, the head and the vault. Legs and feet stay calm, and so do cloak, robe and the case of arms.
- Seven poses with eleven pairs of groups touch nowhere, and it has to stay that way after every change.

## What I made
The finished Guildmaster: 16,455 triangles, 240 parts, 60 bones. First I took the eight close-ups of the model of phase 3, looked at each at full size and wrote down whatever looked unfinished. That gave ten points, and seven more came up during the work. All of them are mended, and the list is under "Problems and fixes". There are no new lines of light and no new colours: every new part wears a ramp of phase 3.

**What carries the vault.** It hung 8 to 18 cm behind his back, the strut beside it ended in the air at both ends, and its leather pad did not touch him and came through its wall. Now two bolsters of quilted leather lie against his back, one on either side of his spine. Two straps are riveted to the wall of the vault and go in under his fur. The strut stands in a collar on the brass frame round his hips and turns on a bolt in the corner post.

**The gold.** The map of fine detail showed it nearly empty, 28 % busy from the front, although the eye should go there. Its sides are struck like coins now: a sunk frame with a row of small cubes in it, like the beads on the edge of a coin, and the sign of his sect larger and deeper (`ingot()` in `lines.py`). Three of the eight small cubes stand parallel to the big one, the way crystals grow on one another. Before, its edges cut them in half, sign and all, and corners came out of the next cube by a crumb (`BUDS` and `TURNS` in `model.py`, tested at all four levels).

**The round door.** The fine ticks on its enamel looked like scratches. They are gold inlay now, with a long one between every two bolts. Its inside, which the player sees when he seizes, has six bars that lock it and a gear that draws them. The gold behind it is struck like the gold on top.

**His head and his clothes.** The wreath was sixteen square tabs, it is laurel now: 34 leaves in two rows, each with a fold down its middle. The edge of his collar is one line, the fur runs out in points instead of cut boards, the linen under the golden cube looks like cloth instead of wood, and the cloak falls over his left arm in one sweep, without the step of 3 cm that it had since phase 1.

**The weapons he hands out.** Axe and glaive are ground: along their edge the two sides meet in a line and are bright. The spear has a ridge. The socket of the axe was an open pipe and is closed.

**What nobody sees is gone.** 773 triangles that cannot be seen from any side, in any pose, at any level of the gold are cut away while he is built (`unseen()` in `model.py`). They paid for everything above.

![The finished Guildmaster, the gold close up, the man under the laurel, the round door, what carries the vault, his cloak as the calm area, and the map of where the fine detail sits with its share by zone](sheets/4_model.jpg)

![Eight pairs, phase 3 and now: what carries the vault, the gold, the wreath, fur and linen, the weapons, the inside of the round door, and him at the size a player sees, from the front and from behind](sheets/4_work.jpg)

## Decisions
- **Chosen:** the new detail goes on the gold and not on his clothes, because the map showed belt, chain and cord brighter than the focal point. From the front the gold went from 28 to 56 % busy, from behind from 32 to 68 %. His body is a little calmer than before, 42 % instead of 44.
- **Chosen:** bolsters, straps and one strut on his right, because that is what the camera sees. His left side and his back are under the cloak, so nothing is built there.
- **Chosen:** three of the small cubes parallel to the big one, because a cut along an edge looks grown, and a cut across a face looks like a mistake. The tilted ones stay on top and keep the shape lively. It costs a little of the outline approved in phase 1: 95 to 97 % of it are left, by side.
- **Chosen:** the bars and the gear inside the door are real shapes and not paint, because the player looks straight at them when he seizes, and the light has to catch them.
- **Turned down:** brass hooks over his shoulders to hold the vault, because they would lie beside chain and clasp, where he is busy enough.
- **Turned down:** real relief on the gold, because it costs 100 triangles for each cube, and paint shows the same at every distance a player has.

## Checks
| Id | Check | Target | Result | Evidence | Verdict |
|---|---|---|---|---|---|
| M1 | Fine detail where the eye should go | focal zones 35 % busy or more on average, resting zones under 30 % | 46 % on average: gold 68, vault 37, head 33. Resting: legs 22, feet 6 | numbers/4_model.txt, numbers/4_more.txt | pass |
| M2 | Triangles, full model | about 16,500 or fewer | 16,455 | numbers/4_model.txt | pass |
| M3 | Parts through parts | 0 in every pose, exceptions named | 0 touches, 7 poses with 12 pairs of groups each. Clothes, named: one fold of the cloak lies over the lower tip of the fur, in every pose, and in Seize two corners of the robe stand on the fur at the raised right shoulder. The kit counts up to 40 corners in one pose, because it also counts what comes out beside an edge, a sleeve below a hem or the cloak between two tufts of fur | numbers/4_model.txt, numbers/4_more.txt | pass |
| M4 | Everything is held by something | an axle, hinge, strap or seam for every part | the vault by bolsters, straps, frame and strut; the door by its hinge; the gold by its lamp and by the cube it grows from; the weapons by their case; the coins by their strings | sheets/4_work.jpg, sheets/4_model.jpg | pass |
| M5 | Looked at up close | 8 angles that are not on the sheet, every fault fixed or named | looked at before the work, twice during it and at the end: 17 faults mended, five weak spots named below | numbers/4_eight_angles.jpg | pass |
| M6 | Lightness by zone | within 6 of phase 2, or the reason named | largest step 4, the gold, 66 against 70, for its sunk frames | numbers/4_model.txt | pass |

## Problems and fixes
- **The ten points from the eight close-ups:** the vault hung in the air; its pad came through its wall; the wreath was made of tabs; the blades were flat plates; the ticks on the door looked like scratches and its inside was bare; a corner of the big cube broke out under a small one; the cloak had blocky patches; the collar had a ragged edge; the linen looked like wood; there was a slit under the lid that one could see through.
- **Seven more, found while working:** a gap between his hair and his nape; the coins on his belt with their faces toward him; his eyelids inside out; open ends at the axe, the case and the bracer; the cut ends of the fur; the end of the shoulder roof and of a strap standing free beside his neck; a corner of the cloak that hung on the bone of the wrong arm and jumped toward the vault when he throws.
- **The game would have shown holes that no picture here shows.** Blender draws both sides of a face. The game draws only the outside: `LedgerBody.shader` has no `Cull Off`, and his shader will be like it. A test with rays from all sides found the coins, the eyelids and the open ends. 0.74 % of him would have been left out, now it is 0.31 %. The next hero should run this test in phase 2 already (`inside_out()` in `phase4.py`).
- **Beard and robe flipped inside out when an edge moved by a millimetre.** The kit's export finds the outside of an open shell from its farthest corner, and there it can be a toss-up. `outward()` asks the export the same question, `grows()` tries several depths until the answer is right, and `unseen()` stops the build if any part would come out wrong.
- **Clothes stood out through clothes.** In phase 3 four corners of the cloak stood visibly through the fur, in every pose. The kit's own count could not tell them from cloth that comes out beside an edge, so `phase4.py` counts anew (`through()`): only what truly stands on the upper layer and can be seen. The fur now lies on the cloak tuft by tuft, and `beneath()` puts what is left back under its layer. One corner stays: where the clasp gathers the cloak, a fold lies over the lowest tip of the fur. It looks like cloth over fur, and one finds it only from a hand's breadth away.
- **One of these repairs tore his cloak.** The first `beneath()` took corners beside the fur for corners above it and pushed them 4 cm in. A piece of the front hem was gone, and no number told it. I saw it only on the finished sheet, at full size. Now `beneath()` first makes sure that the upper layer really covers the corner, and both sheets are drawn again.
- **The struck gold was too dark at first,** because the beads lay in their own shadow. What stands raised is now taken out of the shadow (`clear()` in `lines.py`).
- **The kit takes seconds longer to start** after a change of shape or pose, because `unseen()` tests every face again. The answer lies in the work folder until the next change.
- **Weak spot that stays:** when he throws, the cloak folds over itself at its left edge, and its inside shows through. The pose is still the rough one. Phase 6 gives him the real swing and has to look there.
- **Weak spot that stays:** when he seizes, his raised right shoulder lifts through the edge of the fur, as it did since phase 2. The fur is stiff and hangs on his chest alone. Phase 6 lets that side of it follow the shoulder.
- **Weak spot that stays:** his head is 33 % busy, it was 38. The leaves are finer than the tabs were. On average the focal zones are far above their target, so I left it.
- **Weak spot that stays:** brown and maroon are 10.6 apart from behind, the target is 10. Phase 3 had 10.9. Phase 5 measures it at night.
- **Weak spot that stays:** from the front one sees spear and glaive on their narrow side. Phase 5 shows whether they hold on dark ground now.

## Files
- `tools/blender/heroes/guildmaster/model.py`: all new shapes, `unseen()`, `beneath()`, `outward()`, `blade()`, `laurel()`, `BUDS` and `TURNS`
- `tools/blender/heroes/guildmaster/lines.py`: the struck gold, the dial of the door, ground edges, quilting, leaves
- `tools/blender/heroes/guildmaster/hero.py`: lightness and zones of the new parts, the twelfth pair for the contact test, `CLOSEUPS`
- `tools/blender/heroes/guildmaster/phase4.py`: the command that draws both sheets, and the measurements the kit does not make
- `sheets/4_model.jpg`, `sheets/4_work.jpg`: what the developer is shown
- `numbers/4_model.txt`, `numbers/4_more.txt`: every measurement
- `numbers/4_eight_angles.jpg`: the eight close-ups that are not on the sheet
- `numbers/4_before.jpg`: the model of phase 3 from the eight views of the second sheet

## How to rebuild it
```
python tools/blender/heroes/guildmaster/phase4.py
```
It draws both sheets and writes both files of numbers, in about 11 minutes on two cores. With `work` behind it, it draws only the second sheet, with `numbers` it only measures. The lock lets it draw only while phase 4 is open. The packages are those of phase 2. The light model for a distance builds as well, 8,100 triangles, and is not tuned yet: that is work for phase 7.

## Questions for the developer
1. **Is the gold strong enough, or too busy now?** Every side is struck like a coin, 68 % of it is busy. On the Ledger the counter had 67 %. I recommend keeping it: at a player's distance it is still one bright shape, and close up it finally looks like treasure.
2. **Is this how he should carry the vault?** Two leather bolsters at his back, two straps over his shoulders, and a strut from the corner of the vault to the brass frame round his hips. I recommend it. Nothing hangs in the air any more, and from the front one sees only the two straps behind his head.
3. **Do you like the round door like this?** Outside a dial with gold ticks, inside six bars and a gear, which the player sees when he seizes. I recommend it.
4. **Is anything else too busy or too plain?** I left cloak, legs, boots and the case of arms calm on purpose. The plainest spot is the vault's dark wall behind his head. I would leave it dark, because it makes his face stand out.

## His answer
Asked on 2026-12-30 16:59.

**Approved, 2026-12-30 17:37:**
> Pass it onto unity

## Carried into phase 5
- **His answer, "Pass it onto unity":** the model stands as he saw it, with what was recommended at all four questions: the struck gold, the way he carries the vault, the round door inside and outside, and the calm areas.
- **It goes on without a stop until he stands in Unity.** Phases 5 and 6 are covered by this answer. Each of them still leaves its document, and he gets them together with phase 7.
- Look at him in the game's own light before any clip is made. The Ledger's round skipped that, and only in the game his brass turned lemon yellow.
- Measure on dark rock first: the blades beside the vault and the narrow side of spear and glaive were weak on dark ground in phase 3.
- Brown and maroon are 10.6 apart from behind, the target is 10. Measure them at night too.
- For phase 6: the cloak folds over itself at its left edge when he throws, and the fur does not follow his raised right shoulder when he seizes.

