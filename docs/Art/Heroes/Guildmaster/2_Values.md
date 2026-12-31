---
hero: Guildmaster
phase: 2
name: Values
status: approved
round: 1
opened: 2026-12-30 08:24 +0000
sent: 2026-12-30 10:35 +0000
approved: 2026-12-30 11:55 +0000
seal: 16f0fdaa67a0
work: d6fe67a770c1
---
# Guildmaster, phase 2: Values

## Goal
Decide light and dark in grey. The eye goes to the focal point, the feet stay quiet, no colour hides a mistake.

## Carried in
- The walking staff stays. The sword is not built.
- The vault stays as on `sheets/1_vault.jpg`: four steps of gold, three drawers on his right, the case of arms on his left, the round door behind, the brass frame round his hips.
- A new skill for level 1: he throws coins to a point near him, and for 2 seconds enemies are made to walk to the point where the last coins fell. So he needs coins on his body, a free hand and a movement. The right hand holds the staff, so the left one throws, out from under the cloak. That pose joins `POSES` and has to pass the contact test before anything is painted.
- With it his four skills are complete: coins at 1, Bounty at 3, Restock at 6, Seize at 10. The four in the game's files go when he enters the game, in phase 7. Stake is not kept.
- Three weak spots of phase 1 are for light and dark to mend: the head of the staff has to be one of the light spots, the round door has to carry the view from behind, and the man must not drown under his vault.
- His fist needs `figure.grip()`, not the kit's own grip, for everything he holds.

## What I made
The Guildmaster as the game will get him, painted in grey. Phase 1 was a sketch in clay, one stiff figure of 52,274 triangles. This is a new model on the same man: 16,500 triangles in 210 parts on 60 bones, in the seven poses his skills and his staff need. His outline is still the one that was approved: from all eight sides at least 97 % of it is the same.

**Light and dark** (0 black to 100 white, from the foot of a part to its top; the full list is `VALUES` in `hero.py`):

| Area | Painted | Average |
|---|---|---|
| Boots | 9 to 19, the plate on the instep up to 32 | 15 |
| Legs | trousers 12 to 17, skirt 17 to 27, greaves 29 to 43 | 23 |
| Vault | walls 10 to 17, lid 18 to 34, bands and posts 20 to 40, round door 42 to 60, its wheel up to 80 | 28 |
| Body | robe 15 to 27, cloak 25 to 47, fur 58 to 76 | 33 |
| Head | hair and beard 9 to 18, face 48 to 62, wreath 48 to 76 | 35 |
| Arms | bracer 36 to 54, hands 46 to 60 | 40 |
| Gold on the vault | 70 to 91 | 70 |

Three smaller lights stand beside the gold: the head of his staff (72), the coins at his belt (64), and the wheel of the round door (60), which carries the view from behind.

**Drawn on him:** his face, a man of about forty with a calm look. A border of tumbling blocks round the cloak. The cube of his sect, struck into the gold like the stamp of a coin, and again on staff, greaves, cloak and the case of arms. A merchant's tally in rows of small cubes on the drawers: three, six, nine. Bands and rivets on the vault. And channels in which light will run, from the ring of the round door over the lid to the foot of the gold.

**The coin throw, his new skill for level 1.** Two strings of coins with a square hole hang from his belt, before the left hand. The hand leaves the belt and swings out to his left at the height of his chest, palm up, with three coins on it. His head follows, the cloak is flung back, the staff stays in his right hand. The coins in the air are drawn 1.4 times too large and for the picture only: in the game they are an effect of their own.

**What changed since phase 1:**
- The front edge of the cloak runs over his left upper arm and falls behind the elbow. It used to cover the arm down to the wrist, and no arm could have come out from under it.
- The coins at his belt are new.
- The gold stands on a stepped foot of iron instead of a round cushion.

![The Guildmaster in grey, the same in five flat tones, from the game's camera, the vault in dark iron and in pale stone, lightness by zone, and at true size on three grounds](sheets/2_values.jpg)

![The coin throw from two sides, Restock, Seize, the blow, the run, and the gold at levels 1, 3, 6 and 10](sheets/2_work.jpg)

## Decisions
- **Chosen:** the gold on the vault is the focal point, because it stands highest under a camera that looks down, it says what he is about, and it grows with his level.
- **Chosen:** a vault of dark iron, because the gold is 41 steps lighter than it, and his head and shoulders stand before a dark wall instead of drowning in it. Question 1 asks.
- **Chosen:** a wide throw to his left with an open palm, because from the game's camera an arm is seen only where it stands clear of his body.
- **Chosen:** the cloak lies on his upper arm, because of the coin throw. What it lost in front it keeps behind: from there it falls to his calves as before.
- **Chosen:** a face and not a mask, because he makes deals, and nobody trades with a man whose face he cannot see.
- **Chosen:** a tally of cubes for a script, because real Chinese or Japanese characters would say something, and staves are the runes of the Feraldis.
- **Chosen:** the light climbs from the door to the gold, because that is the way of the money: in at the door, out on top.
- **Turned down:** a vault of pale stone like the houses of his people, because the gold is then only 28 steps lighter than what surrounds it and the target is 40. It stands beside the dark one on the sheet.
- **Turned down:** nine small squares on every side of the gold, because from the game's camera they looked like windows and the gold like a pile of houses.
- **Turned down:** a low throw from the hip, because from above the arm drowned before his dark clothes and nobody could have told what he does.

## Checks
| Id | Check | Target | Result | Evidence | Verdict |
|---|---|---|---|---|---|
| V1 | Lightness climbs to the focal point | feet < legs < body < focal point | feet 15 < legs 23 < body 33 < gold 70 | numbers/2_values.txt | pass |
| V2 | Focal point against what surrounds it | 40 steps lighter or more (0 black, 100 white) | 41 steps: gold 69.5 against vault 28.1. The same at level 1, with a single cube | numbers/2_values.txt, numbers/2_poses.txt | pass |
| V3 | No pure black, no pure white | everything between 8 and 92 | 8 to 92 | numbers/2_values.txt | pass |
| V4 | Lower body quieter than the upper body | smaller spread of lightness | lower body 10, upper body 24 | numbers/2_values.txt | pass |
| V5 | Five flat tones | still the same figure | gold, coins, face, arms, cloak and greaves stand out from the dark clothes. Robe, hair and vault share the darkest tone, with face, fur and cloak between them | sheets/2_values.jpg | pass |
| V6 | True size on dark, mid and light ground | every limb seen, or the loss named and carried on | something is lost on each. Dark: boots, trousers and the weapons beside the vault. Middle: greaves and the shaft of the staff. Light: the rim of the gold | sheets/2_values.jpg | accepted |
| V7 | Texture sheet | 2048, 300 texels a metre or more | 2048, 85 % filled, 424 texels a metre | numbers/2_values.txt | pass |

Beyond the seven: **no part cuts into another in any of the seven poses** and check S2 of phase 1 still holds, his outline changes by 62 % when he turns his back and by 46 % from its weakest side, the target is 45 (`numbers/2_poses.txt`).

## Problems and fixes
- **V6 is accepted, not passed.** No grey stands out from a dark, a middle and a light ground at once. The greaves were made lighter so that his legs hold on dark ground, and now it is the middle ground that swallows them. The gold's rim fades on light ground, its dark lines and the dark vault below still give its shape. Colour has to do the rest in phase 3, and phase 5 measures it on real ground.
- **V2 is measured on the strict side.** The kit counts the gold behind the shut door as part of the vault, though nobody sees it as he stands. Without it the lead is 44 steps for dark iron and 30 for pale stone.
- **No arm came out from under the cloak.** Shifting the cloth cut into it, letting its edge ride on the forearm twisted it, a low throw could not be read from above. What worked: the edge lies on the upper arm, two new bones carry it along without the arm's roll, and a search through 7,000 positions of arm and cloth found a wide throw that touches nothing.
- **His left hand had been inside his belt since phase 1,** 205 faces of it, hidden under the cloak. Phase 1 had tested the staff and the right arm only. The hand has a new place, 5 mm clear of the belt, and the left arm and the coins are part of the test now.
- **The brass frame round his hips cut through the sash.** Its way round him is measured now, outside the cord, not guessed.
- **The brush dragged his eyes across his cheeks,** because its strokes are 6 to 20 cm long. What has to stay sharp goes on after the brush (`late` in `lines.surface()`), the whole face among it.
- **A weight of exactly 0 locks a corner for good** when Blender thins a mesh, and the rest is thinned to rags. `model.thin()` stops at .95.
- **Two faults no number showed, found by looking up close:** daylight between his right sleeve and the bracer, and black slits along the gold behind the door. A piece of under-sleeve closes the first. The second came from edges I had left out to save triangles.
- **The gold behind the door flew apart** when it was built from a bone shrunk to almost nothing. Whatever is hidden by shrinking is built with `rest_of_him(whole=True)`.
- **The kit draws one sheet for this phase, he needs two.** `guildmaster/phase2.py` runs make.py's own command and then draws the second one. The kit is unchanged, and phase 1 still builds corner for corner what was approved: compared for all four ideas, six gestures, four levels and the sword.
- **Weak spot that stays:** from straight behind one sees a vault on two legs and hardly the man. The wheel of the door is the light there now, but nothing on that side tells whose he is. Phase 3 has to bring the player's colour to it.
- **Weak spot that stays:** the inside of the round door is bare, and at Seize the player looks right at it. That is work for phase 4.
- **Weak spot that stays:** these are seven single poses. Whether the way from one to the next is free as well is measured in phase 6. In places cloth shows a few corners through the cloth above it, the worst are 25 at the rim of the fur collar. They are not visible on the sheets.

## Files
- `tools/blender/heroes/guildmaster/model.py`: the model for the game: every part with its bone, the skeleton, the seven poses
- `tools/blender/heroes/guildmaster/lines.py`: what is drawn on him by hand: face, tally, cubes, border, ironwork, the channels of light
- `tools/blender/heroes/guildmaster/hero.py`: the plan of light (`VALUES`), both vaults (`IRON`, `PALE`), what must never touch (`CLEAR`)
- `tools/blender/heroes/guildmaster/phase2.py`: the command that draws both sheets, and the measurements the kit does not make
- `tools/blender/heroes/guildmaster/figure.py`: the man himself, as in phase 1, his stance now with places for both feet and a turn of the body
- `tools/blender/heroes/guildmaster/gear.py`: where the pieces of the vault sit, unchanged
- `tools/blender/heroes/guildmaster/concepts.py`: the four ideas of phase 1, moved out of hero.py so that they can be drawn again
- `sheets/2_values.jpg`, `sheets/2_work.jpg`: what the developer is shown
- `numbers/2_values.txt`, `numbers/2_poses.txt`: every measurement

## How to rebuild it
```
pip install bpy==5.1.2 numpy opencv-python-headless pillow cairocffi
python tools/blender/heroes/guildmaster/phase2.py
```
It draws both sheets and writes both files of numbers, in about 11 minutes on two cores. With `work` behind it, it draws only the second sheet, with `numbers` it only measures, in half a minute. The lock lets it draw only while phase 2 is open. With `TWB_DRAFT=1` it draws rough pictures. The first time it fetches MakeHuman's body with git.

## Questions for the developer
1. **Vault of dark iron or of pale stone?** They stand side by side on the first sheet. I recommend 1, dark iron: the gold is 41 steps lighter than it. Against the pale vault it is only 28, and the target is 40.
2. **What colour is the light in the vault?** It runs from the round door up to the gold. I recommend amber, like the lit windows of your towns. Cyan is taken by veilstone and by the Ledger, white-gold by the Sanctum, violet by the curse.
3. **What colour are his clothes?** I recommend the cloak in the player's colour and all cloth under it in a brown that is almost black. Then only two colours speak on him, the player's and gold.
4. **Is this the coin throw you meant?** He scatters them to his left with an open hand and keeps the staff in the right one. For this the cloak no longer covers his left arm, as it did when you approved phase 1. I recommend keeping both.

## His answer
Asked on 2026-12-30 10:35.

**Approved, 2026-12-30 11:55:**
> 1 - dark iron
> 2 - cyan (same as the ledger's holograms)
> 3 - ok
> 4 - farther away, but yes

## Carried into phase 3
- **His first answer:** the vault is dark iron. Pale stone is not taken further.
- **His second:** the light in the vault is cyan, "same as the ledger's holograms". I had recommended amber. The Ledger's holograms are `_NeonColor` (.201, .776, .852) with a pale core of (.584, .965, .978), read on 2026-12-30 from `Assets/GameData/TechTree/Civs/Alanthor/Units/Ledger/Art/LedgerRunes.mat`. In the drawing kit that is `GLOW = (74, -28, -24)`. It is the same for every player.
- **His third:** the cloak carries the player's colour, and all cloth under it is a brown that is almost black. What stands out on him is the player's colour, the gold, and a thin line of cyan.
- **His fourth:** the coin throw is what he meant, but the coins have to land farther away. On `sheets/2_work.jpg` they fell 2 m from his hand. I take 12 m: that is the range of the Litharch's Cleanse and of all sect wards, his own Bounty Ward among them (`range: 12` in their assets). Phase 3 shows it at true scale and asks him. Phase 6 needs a throw that can carry that far, a swing and an arm that is stretched when the coins leave the hand. Phase 7 needs the number in the skill's asset.
- The lightness of phase 2 is approved, colour may not change it.
- Grey could not hold these, so colour has to help (V6): boots, trousers and weapons on dark ground, greaves and the shaft of the staff on middle ground, the rim of the gold on light ground.
- From behind nothing says whose he is. The vault hides most of the cloak there, so the player's colour needs a second place: at least 8 % of the figure from behind as well.
- Colours that are taken: violet by the curse, green by the Sect of Renewal, red by the Feraldis' blood, white-gold by the Sanctum, blue by the skills. The gold is his sect's own and never takes the player's colour.

