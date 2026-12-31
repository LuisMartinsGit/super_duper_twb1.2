---
hero: Guildmaster
phase: 3
name: Colour
status: approved
round: 1
opened: 2026-12-30 11:56 +0000
sent: 2026-12-30 13:15 +0000
approved: 2026-12-30 13:32 +0000
seal: 24628ea9305e
work: caae58d3b012
---
# Guildmaster, phase 3: Colour

## Goal
Add hue and strength of colour to the approved lightness. The player's colour is found at once, front and back.

## Carried in
- **His first answer:** the vault is dark iron. Pale stone is not taken further.
- **His second:** the light in the vault is cyan, "same as the ledger's holograms". I had recommended amber. The Ledger's holograms are `_NeonColor` (.201, .776, .852) with a pale core of (.584, .965, .978), read on 2026-12-30 from `Assets/GameData/TechTree/Civs/Alanthor/Units/Ledger/Art/LedgerRunes.mat`. In the drawing kit that is `GLOW = (74, -28, -24)`. It is the same for every player.
- **His third:** the cloak carries the player's colour, and all cloth under it is a brown that is almost black. What stands out on him is the player's colour, the gold, and a thin line of cyan.
- **His fourth:** the coin throw is what he meant, but the coins have to land farther away. On `sheets/2_work.jpg` they fell 2 m from his hand. I take 12 m: that is the range of the Litharch's Cleanse and of all sect wards, his own Bounty Ward among them (`range: 12` in their assets). Phase 3 shows it at true scale and asks him. Phase 6 needs a throw that can carry that far, a swing and an arm that is stretched when the coins leave the hand. Phase 7 needs the number in the skill's asset.
- The lightness of phase 2 is approved, colour may not change it.
- Grey could not hold these, so colour has to help (V6): boots, trousers and weapons on dark ground, greaves and the shaft of the staff on middle ground, the rim of the gold on light ground.
- From behind nothing says whose he is. The vault hides most of the cloak there, so the player's colour needs a second place: at least 8 % of the figure from behind as well.
- Colours that are taken: violet by the curse, green by the Sect of Renewal, red by the Feraldis' blood, white-gold by the Sanctum, blue by the skills. The gold is his sect's own and never takes the player's colour.

## What I made
The Guildmaster in colour, on the model and the painting of phase 2. Three source colours: the gold of his sect, the brown of strong tea in which his clothes are dyed, and the cyan of the Ledger's holograms. Everything else is blended from them and grey: brass, hide, black iron, slate on his shoulder, silver fur, ivory. All shadows lean to midnight and all lights to pale gold, as on the Ledger. The ramps are `RAMPS` in `hero.py`.

**The player's colour** is in three places: on the cloak, whose border is gold thread, on the lid of the vault, lacquered like the roof of a house, and on the round door as enamel under and round the golden wheel. Together that is 13 % of him from the front and 15 % from behind. The enamel of the lid is 20 steps lighter than its iron was in grey, otherwise the dark players could not be told apart on it.

**The gold** is that of his sect's Treasury, compared lightness by lightness with its picture in the game: within 4 degrees of its hue and a little stronger, deep amber below, bright yellow on top. It is the same for every player. Its lightest faces are up to 4 steps darker than in phase 2, because no gold that light keeps its colour. It looked like cream.

**The light** is the cyan of the Ledger's holograms to the digit, `#33c6d9`. It leaves the ring on the round door, climbs two grooves over the lid and flows round the foot of the gold. That last ring is new, so that the game's camera sees the light from the front as well. Two small ones are new too: in the gear on his belt that carries the vault, and under the cube of his staff. One more waits behind the round door and shows when he seizes.

**The coin throw** now carries 12 m, six times as far as on the sheet of phase 2. Straight across a player's screen that is 475 pixels. The coins in the picture are drawn 3 times too large, how they fly and shine is work for later.

![The Guildmaster in colour, close up, the three source colours, the same picture in grey, from the game's camera, on dark ground, three ways to spread the player's colour, and all twelve players from the front and from behind](sheets/3_colour.jpg)

![The coin throw over 12 m on a battlefield, the throw close up, Restock, Seize with the light behind the door, level 1 with one cube, and the brown and the maroon player from behind for each of the three ways](sheets/3_work.jpg)

## Decisions
- **Chosen:** the lid and the round door carry the player's colour, because the vault hides the cloak: with the cloak alone only 3.9 % of him is coloured from behind, and brown and maroon look the same. It is the game's own rule as well, its buildings wear the owner's colour on roof panels and plates (`docs/Design/Art_Direction.md` § 6.8), and this vault is his sect's Treasury in small. It is an exception to the dark iron the developer chose, so question 1 asks.
- **Chosen:** the gold stays gold for every player, because a sect's crystal never takes the player's colour (§ 6.8 as well). The blueprint wants that colour on the focal point. Here it lies right under it.
- **Chosen:** iron that is nearly black, because the first one was so blue that the vault looked like the blue player's.
- **Chosen:** silver fur, because cream-coloured fur melted into the gold chain that lies on it.
- **Chosen:** 12 m for the throw, because that is the range of the Litharch's Cleanse and of all eight sect wards, his own Bounty Ward among them (`range: 12` in their assets). A player knows that distance already.
- **Turned down:** amber for the light, my own recommendation, because the developer wants the cyan of the Ledger's holograms.
- **Turned down:** enamel on the door alone, because brown and maroon are then only 5.5 apart from behind and the target is 10.
- **Turned down:** the cloak alone, because they are only 4.5 apart, and a glance from behind says nothing.
- **Turned down:** the kit's own gold and cyan, because that gold is greener than the Treasury's and that cyan is 4.5 steps away from the Ledger's holograms, enough to see.

## Checks
| Id | Check | Target | Result | Evidence | Verdict |
|---|---|---|---|---|---|
| C1 | Lightness kept from phase 2 | average drift under 1 | 0.0 for the colours themselves, 0.08 against the painting that was approved, with everything that changed in it | numbers/3_more.txt, numbers/3_colour.txt | pass |
| C2 | Source colours | 3: main, second, accent; the rest are blends of them | the gold of his sect, strong tea, the Ledger's cyan | sheets/3_colour.jpg | pass |
| C3 | Colour strength from feet to top | climbs, the top 3 times the feet or more | 6 at the feet, 7 on the legs, 15 on the body, 20 on the arms, 58 on the gold | numbers/3_colour.txt | pass |
| C4 | Player colour, share of the figure | 8 to 20 % from the front and from behind | 13.2 % front, 15.3 % back | numbers/3_colour.txt | pass |
| C5 | Glow, share of the figure | 5 % or less from either side | 0.7 % front, 2.0 % back | numbers/3_colour.txt | pass |
| C6 | The 12 players told apart, front and back | closest pair 10 or more | brown and maroon, 13.8 from the front, 10.9 from behind | numbers/3_colour.txt | pass |
| C7 | Focal point in every player's colour | 20 steps lighter than what surrounds it | weakest is yellow: 66 against 27, 39 steps | numbers/3_colour.txt | pass |
| C8 | Head-room for the game's light | no channel under 8 or over 243 of 255 | 8 to 243 | numbers/3_colour.txt | pass |

## Problems and fixes
- **From behind he belonged to nobody.** The first colouring had the cloak and the door: 7.7 % from behind, brown and maroon 5.5 apart. The lid fixed it, because a camera that looks down sees a roof from every side.
- **The ring of light dyed the enamel beside it cyan** on the door, for every player the same. It is at 72 % of its strength now.
- **The cyan lines turned white where they cross the lid,** because the player's colour and the light were added up. The colour now leaves out every line of light (`C.neon` in `Hero.recolour`).
- **The gold looked like cream, and after a first repair like cheese.** A comparison with the Treasury's picture showed why: a fifth of it was lighter than any gold there, with not much more than half its strength of colour. Taking the lightest faces back brought the colour but took the shine. The shine came back with a ramp that runs from orange amber to lemon yellow.
- **The inside of the round door grew green patina.** It is part of the strip `door.side`, not a part of its own, and is iron now.
- **Gold thread on the player's colour mixed to a pinkish grey.** Whatever is drawn in light lines on the player's colour is wholly gold now.
- **C1 is measured twice.** The kit compares the colours with today's painting. `phase3.py` also compares them with the painting that was approved. The code still makes that one when the new lines of light are left out (`lines.AETHER = False`): checked once against the files of phase 2, the difference was 0.0. The new lines cover 0.16 % of the sheet.
- **The kit ran out of memory** when three options and twelve players were drawn in one scene, it keeps every sheet a scene has worn. `phase3.py` opens a fresh scene for each option.
- **What V6 of phase 2 left open:** on dark ground his boots, legs and staff hold now, warm brown on cold ground. The blades beside the vault are still weak there.
- **Weak spot that stays:** brown and maroon from behind are 10.9 apart, just above the target of 10. Phase 5 measures it again at night.
- **Weak spot that stays:** in the light of the sheets 8 % of his gold is still lighter than any gold on the Treasury. The game's own sun decides, phase 5 looks again.
- **Weak spot that stays:** the throw is still the pose of phase 2, made for a short toss. For 12 m he needs a real swing, with the arm stretched when the coins leave the hand. That is work for phase 6.
- **Weak spot that stays:** the inside of the round door is bare, as phase 2 said. That is work for phase 4.

## Files
- `tools/blender/heroes/guildmaster/hero.py`: the ramps, where the player's colour is, the three options, the exact cyan (`GLOW`)
- `tools/blender/heroes/guildmaster/lines.py`: the new lines of light, `aether()`
- `tools/blender/heroes/guildmaster/phase3.py`: the command that draws both sheets, and the measurements the kit does not make
- `tools/blender/heroes/guildmaster/phase2.py`: now leaves the lines of light out, so that it still draws what was approved
- `sheets/3_colour.jpg`, `sheets/3_work.jpg`: what the developer is shown
- `numbers/3_colour.txt`, `numbers/3_more.txt`: every measurement

## How to rebuild it
```
python tools/blender/heroes/guildmaster/phase3.py
```
It draws both sheets and writes both files of numbers, in about 12 minutes on two cores. With `work` behind it, it draws only the second sheet, with `numbers` it only measures. The lock lets it draw only while phase 3 is open. With `TWB_DRAFT=1` it draws rough pictures. The packages are those of phase 2.

## Questions for the developer
1. **May the lid and the round door take the player's colour?** You chose a vault of dark iron, and its walls stay that. Without the lid some players look alike from behind: brown and maroon are then only 5.5 apart, and the target is 10. I recommend option 1, lid and door.
2. **Is 12 m far enough for the coin throw?** That is as far as the Litharch's Cleanse and the sect wards reach. I recommend it. It stays a number that is easy to change.
3. **Is the cyan strong enough, or too strong?** It covers 1 % of him from the front and 2 % from behind, on the Ledger it is 4 and 3 %. I would leave it: it frames the gold and does not compete with it.

## His answer
Asked on 2026-12-30 13:15.

**Approved, 2026-12-30 13:32:**
> 1- yes
> 2- yes
> 3-right

## Carried into phase 4
- **His first answer:** the lid and the round door of the vault carry the player's colour, together with the cloak. The other two ways are not taken further.
- **His second:** the coins land 12 m away. The number goes into the skill's asset in phase 7, the swing that carries them so far is work for phase 6.
- **His third:** the cyan is right as it is. New detail brings no new lines of light, its share stays where it was measured: 0.7 % from the front, 2.0 % from behind.
- Colours and lightness are settled. New parts take ramps that are there already, and every area stays within 6 steps of phase 2.
- Known to be unfinished: the inside of the round door is bare, and at Seize the player looks right at it. The blades beside the vault are weak on dark ground. The eight close-ups will add to this list, and the list is the work of this phase.
- The budget is used up: 16,500 triangles. Whatever comes to him is paid for by something nobody sees.
- Fine detail belongs to the gold, the head and the vault. Legs and feet stay calm, and so do cloak, robe and the case of arms.
- Seven poses with eleven pairs of groups touch nowhere, and it has to stay that way after every change.

