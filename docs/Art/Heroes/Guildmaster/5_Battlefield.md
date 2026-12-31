---
hero: Guildmaster
phase: 5
name: Battlefield
status: approved
round: 1
opened: 2026-12-30 17:37 +0000
sent: 2026-12-30 18:14 +0000
approved: 2026-12-30 18:15 +0000
seal: aea61f3254f1
work: 1832804e8e6b
---
# Guildmaster, phase 5: Battlefield

## Goal
See it as the player will: true size, among soldiers, on every ground, by day and night, in every colour.

## Carried in
- **His answer, "Pass it onto unity":** the model stands as he saw it, with what was recommended at all four questions: the struck gold, the way he carries the vault, the round door inside and outside, and the calm areas.
- **It goes on without a stop until he stands in Unity.** Phases 5 and 6 are covered by this answer. Each of them still leaves its document, and he gets them together with phase 7.
- Look at him in the game's own light before any clip is made. The Ledger's round skipped that, and only in the game his brass turned lemon yellow.
- Measure on dark rock first: the blades beside the vault and the narrow side of spear and glaive were weak on dark ground in phase 3.
- Brown and maroon are 10.6 apart from behind, the target is 10. Measure them at night too.
- For phase 6: the cloak folds over itself at its left edge when he throws, and the fur does not follow his raised right shoulder when he seizes.

## What I made
He was measured twice. First with the kit, on five stand-in grounds. Then the finished model went into the Unity project and the game's own camera took him in running matches on two maps: Yiel Lymwérra (bright savannah) and Forgefall (dark volcanic rock).

- **The kit's round** (`make.py Guildmaster field`, 307 seconds): a battle at true 1080p size, five grounds by day and by night, eight facings, twelve players from the front and from behind.
- **The model in the game.** `phase5.py unity` writes his FBX with a single still clip, in which he stands as in the approved sheets. The prefab took over the old Guildmaster's place, so he is trained, selected and hit like any other unit. 16,455 triangles, 60 bones, the light model 8,098 triangles. He is drawn by `LedgerBody.shader` with the Ledger's own two corrections, light at .62 and strength of colour at .82.
- **The gold grows with his hero level.** In the game he starts with one cube 2.67 m over the ground and ends with nine at 3.24 m. The pictures on the savannah show level 1, the ones on dark rock level 10.
- **Pictures from matches,** taken at the match's starting distance of 37.5 m or closer: 7, 9, 12, 17:40, 18, 20 and 0 o'clock, rain, a fight of 21 against 20, all twelve colours front and back, and beside veilstone, the curse, iron, supplies and the hall.

![The kit's sheet: a battle at true size by day and by night, five grounds with their number, eight facings, twelve players](sheets/5_battlefield.jpg)

![The game's own pictures: a fight at true size at noon and at midnight, every hour on two maps, twelve players front and back, beside what he could be mistaken for, and the weakest case](sheets/5_work.jpg)

## Decisions
- **Chosen:** the Ledger's settings for light and colour strength, unchanged. They were found for the same sun and the same grading. At noon the game shows him slightly lighter than my sheet where the sun hits (gold 86 against 78, cloak 71 against 59) and the same in the dark parts (skirt 20 and 20, vault 12 and 11). Nothing turned lemon yellow.
- **Chosen:** he goes straight into his final folder, not into `Assets/_HeroPreview/`. The developer asked for him in Unity, and only as a real unit does he stand in the real light among real soldiers. The old model is untouched in git.
- **Chosen:** the gold follows his hero level and not his skills' cooldowns. A player who sees an enemy Guildmaster can read from the gold how dangerous he is.
- **Chosen:** brown against maroon stays as it is, and is asked about. See B3.

## Checks
| Id | Check | Target | Result | Evidence | Verdict |
|---|---|---|---|---|---|
| B1 | Outline that stands out from the ground | 90 % or more, on dark rock 75 % or more, day and night | grass, sand, snow, curse 100 % day and night; rock 90 % day, 75 % night | numbers/5_battlefield.txt | pass |
| B2 | Drawing the eye in its own army | first or level in 9 of 10 scenes | leads or is level in 10 of 10 scenes | numbers/5_battlefield.txt | pass |
| B3 | The 12 players, front and back, day and night | closest pair 10 or more | closest pair brown and maroon: in the game 18.1 and 13.5 at noon, 10.9 and 8.0 at midnight (front, back). On the kit's stand-in ground 12.1, 8.7, 9.0, 6.6 | numbers/5_more.txt | accepted |
| B4 | Eight facings at true size | all told apart | all eight differ: vault behind him, cloak on his left, staff on his right, round door only from behind | sheets/5_battlefield.jpg | pass |
| B5 | Mistaken for something else on the map | never: not curse, veilstone or a building's light | told apart at midnight beside veilstone as teal, in the curse as purple, beside iron, supplies and the lit hall | sheets/5_work.jpg | pass |
| B6 | Seen in the game's own light and colour grading | yes, on the project's real maps | yes, on Yiel Lymwérra and Forgefall, six hours and rain, 0 errors in the console | sheets/5_work.jpg | pass |

## Problems and fixes
- **B3, why accepted.** Brown and maroon are the two dark warm colours of the pool. At midnight from behind they are 8.0 apart in the game, two short of the target. By day, and at night from the front, they pass, and every other pair keeps 11.5 or more in the game from both sides. On the kit's darker stand-in ground brown and black fall to 9.9 as well. His cloak, lid and round door already carry the colour as pure as the pool gives it, so only a different brown or a lighter colour on him alone would help. Both would change what the developer approved in phase 3, so he is asked instead. The case stands openly on the second sheet.
- **The bind pose is not his stance.** The kit's `preview` exports him with his arms out and the vault closed over nothing. `phase5.py unity` writes one still clip with the approved stance instead.
- **An FBX clip carries no scale.** The first file read back 261 mm wrong, because the coins in his palm and the gold behind the round door are shrunk to nothing in his stance. They are now full size in the clip and hidden by `GuildmasterHero.cs` in the game. Read back again: 0.012 mm.
- **The probe could not show a hero's colour, level or skills.** `CurseLookProbe.Heroes.cs` adds `paint`, `level`, `cast`, `ready`, `hush`, `book` and `give`. `give` hands him to another player, which is how his colour was seen to change with his owner.
- **Two of twelve turned away.** Heroes of different players stand so close in a row that they turn to each other. All twelve now belong to one player, painted differently before each one is raised.
- **The first measurement of the players found nothing.** He reads his colour when his owner changes, not when somebody repaints the owner. The measurement now hands him back and forth between two players.
- **Measured, not guessed:** I first thought him too dark in the game. The same nine spots on him compared in Lab showed the opposite in the sun and no difference in the shade, so the material stayed.

## Files
- `tools/blender/heroes/guildmaster/phase5.py`: the still clip for Unity, the second sheet and its measurements.
- `docs/Art/Heroes/Guildmaster/numbers/5_battlefield.txt`: the kit's numbers. `numbers/5_more.txt`: what was measured on the game's own pictures.
- `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/Art/`: FBX, three sheets and the material.
- `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/GuildmasterHero.cs`: player colour, gold by level, click box, height of the health bar.
- `Assets/GameSystems/Editor/PrefabAuthoring/GuildmasterHeroAuthor.cs`: one menu entry, *Waning Border > Art > Units > Author Guildmaster*, puts a new export into the prefab.
- `Assets/GameSystems/Editor/CurseLookProbe.Heroes.cs`: the orders for heroes in a test match.

## How to rebuild it
```
python tools/blender/heroes/make.py Guildmaster field                        5 minutes, the first sheet
python tools/blender/heroes/guildmaster/phase5.py unity                      2 minutes, FBX and sheets into <work folder>/Guildmaster/preview
```

Copy the four files into `Art/`, run *Author Guildmaster* in the editor, then launch a match with *Waning Border > Debug > Curse Look Probe: Launch* and give the probe orders like these (`Temp/curse-look/probe.txt`, one a line). The twelve players:

```
ui off
hud off
paint Blue 9
raise b9 Blue Sect_Guildmaster 1 -33 -87 30
halt b9
hush b9
level b9 10
wait 7
sky 0 Clear
at q_00_back -33 -87 26 45
stop
```

`phase5.py sheet <folder>` puts the pictures together (3 seconds). Their names stand in its code. Beside them it needs `ref_noon.png`, the kit's picture of him from the angle of `y_12_front.png`: 5 degrees round, 18 down, 9 m away, lens 34.

## Questions for the developer
1. **Does he stand out enough, or too much?** The gold makes him the first thing the eye finds in every scene. I recommend leaving it so: a hero should be found at once, and at level 1 it is a single cube.
2. **Brown and maroon at midnight from behind.** They are 8.0 apart and should be 10. I could make these two colours a fifth lighter on heroes only. I recommend leaving them: two players would have to pick exactly these colours, and the soldiers would no longer match their hero.

## His answer
Asked on 2026-12-30 18:14.

**Approved, 2026-12-30 18:15:**
> (covered by his answer in phase 4, see 4_Model.md)

## Carried into phase 6
- **Covered by his answer "Pass it onto unity":** no stop between phase 6 and 7. The document and the video still have to be complete, he gets them with phase 7.
- He already stands in the game as a real unit, so every clip is watched there too, not only in the kit's pictures.
- The game deals the damage of a blow in the moment the blow begins. The strike therefore starts with the staff already raised and lands within a few pictures.
- Every skill below level 10 casts itself. Coin throw, Bounty and Restock have to work while he runs or fights, so they move the upper body only. Seize is the one the player presses, it may take his whole body.
- What is shrunk in a pose (coins in the palm, the gold behind the round door, the gold's own growth) is shown by `GuildmasterHero.cs`. The clips carry no scale.
- To mend: the cloak folds over itself at its left edge in the throw, and the fur does not follow the raised right shoulder in Seize.
- The light model has 8,098 triangles, the target is about 6,900.

