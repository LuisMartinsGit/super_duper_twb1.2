---
hero: Guildmaster
phase: 6
name: Motion
status: approved
round: 1
opened: 2026-12-30 18:15 +0000
sent: 2026-12-30 19:37 +0000
approved: 2026-12-30 19:37 +0000
seal: a3554f0e1958
work: 8da282eca6d0
---
# Guildmaster, phase 6: Motion

## Goal
Make it move, and make the files Unity needs. Its weight and its character show in the walk.

## Carried in
- **Covered by his answer "Pass it onto unity":** no stop between phase 6 and 7. The document and the video still have to be complete, he gets them with phase 7.
- He already stands in the game as a real unit, so every clip is watched there too, not only in the kit's pictures.
- The game deals the damage of a blow in the moment the blow begins. The strike therefore starts with the staff already raised and lands within a few pictures.
- Every skill below level 10 casts itself. Coin throw, Bounty and Restock have to work while he runs or fights, so they move the upper body only. Seize is the one the player presses, it may take his whole body.
- What is shrunk in a pose (coins in the palm, the gold behind the round door, the gold's own growth) is shown by `GuildmasterHero.cs`. The clips carry no scale.
- To mend: the cloak folds over itself at its left edge in the throw, and the fur does not follow the raised right shoulder in Seize.
- The light model has 8,098 triangles, the target is about 6,900.

## What I made
Nine movements, 573 pictures at 30 a second, for the model of phase 4. They are written down as key poses in `motion.py`: a key names only what changes at that picture, everything between runs on curves that never overshoot. His feet are set first, then his fist on the staff and his left hand, and last of all his cloak and the coins on his belt swing after him as weights on strings.

| Movement | Pictures | What happens |
|---|---|---|
| Idle | 120, loop | he leans on his staff and breathes, his eyes go over the field |
| Trade, the second idle | 135 | he takes coins from his belt, throws them up twice, catches them and puts them away |
| Run | 16, loop | two steps of 1.87 m at 7 m/s, low under his load; a foot stands for 5 pictures |
| Blow | 24 | the staff is up already and lands on picture 6 |
| Coin throw (level 1) | 34 | a handful from his belt, it leaves his hand at picture 11 |
| Bounty (level 3) | 28 | his open hand goes up and closes round what flies to it |
| Restock (level 6) | 54 | the staff strikes the ground at picture 11, the three drawers run out, the three blades rise |
| Seize (level 10) | 90 | the round door opens on his gold, one step forward, the staff goes over those he means; they are his at picture 32 |
| Death | 72 | one knee at picture 18, he lies under his Treasury at 37, its round door to the sky |

- **In the game** `GuildmasterHero.cs` plays them. A gesture is always made by his left arm on a layer of its own, and by the vault if it opens. The rest of him joins in while he stands. So he throws while he runs, restocks while he fights, and goes on throwing if he is sent off halfway. The cloak has a layer too and comes to rest later than he does.
- **When he falls, his gold breaks off.** At picture 37 every cube becomes a thing that falls, rolls out before him and lies there until he dissolves. No second mesh, the skin follows the bones.
- **The light model** went from 8,098 to 6,992 triangles, the full one has 16,496.

![The run picture by picture, every movement, the two models at the size of a match, the skeleton](sheets/6_motion.jpg)

![Every picture of every movement, from the front, from behind and as small as in a match, 33 seconds](sheets/6_motion.mp4)

## Decisions
- **Chosen:** he runs with short, low steps and knees that never stretch. He carries his whole Treasury. A long stride would have looked like an empty box on his back.
- **Chosen:** the blow has no wind-up. The game takes the damage in the moment the blow begins, so the staff is raised in the first picture and lands a fifth of a second later. Between two blows he does not sink back to his stance, the next one takes him from where he is.
- **Chosen:** the gestures of level 1, 3 and 6 need only his left arm, because these skills cast themselves in the middle of whatever he does.
- **Chosen:** he dies like his soldiers, forward onto the ground, and what he spills is gold. His model shows no blood. The pool that appears under every body on the map belongs to the rules, the Feraldis live on it, and it stays.
- **Chosen:** cloth and coins are worked out beforehand and stand in the clips. A live cloth would cost every match something and move differently each time.

## Checks
| Id | Check | Target | Result | Evidence | Verdict |
|---|---|---|---|---|---|
| R1 | Every state and ability has a movement | the list in the brief, none missing | all of the brief: idle, second idle, run, blow, coin throw, Bounty, Restock, Seize, death. Turning on the spot is done by the game | sheets/6_motion.jpg | pass |
| R2 | Planted feet | slide under 5 mm at every speed the unit can have | 0.0 mm in the clip, 0.2 and 0.7 mm after Unity's compression, from 1.6 to 10 m/s | numbers/6_motion.txt, numbers/6_unity.txt | pass |
| R3 | Parts through parts while moving | under 5 % of the pictures, each one named | 28 of 573 pictures, 4.9 %. 22 of them while he falls (skirt on boots), 2 in the run, 3 in the blow, 1 in the throw, each named | numbers/6_motion.txt | pass |
| R4 | Looping clips | gap under 1 mm | Idle 0.05 mm, Run 0.0 mm | numbers/6_motion.txt | pass |
| R5 | Arms and hands | watched from four sides at full frame rate, every fault fixed | every movement looked at from four sides, the quick ones picture by picture; fastest turn of a hand 33 degrees a picture, in the blow | numbers/6_arms.jpg, numbers/6_motion.txt | pass |
| R6 | Light model | about 6,900 triangles; 5 % of pixels or fewer differ at game zoom | 6,992 triangles; from eight sides 0.2 to 1.9 % of his pixels differ, 1.2 % on average | numbers/6_motion.txt | pass |
| R7 | The file read back in | worst vertex under 0.1 mm at rest and in every clip | both models: 0.001 mm at rest, 0.063 mm at worst in a clip (Death) | numbers/6_motion.txt | pass |
| R8 | Scripts and shaders | 0 errors against the project's own versions | 0 compile errors in Unity 6000.0.37f1, 0 errors from him in two test matches; the shader is the Ledger's, unchanged | numbers/6_unity.txt | pass |

## Problems and fixes
- **The light model hung on the wrong bones, since phase 5.** Two rods of the vault had four weights too many each. The exporter puts all weights one behind the other, so every piece after them took eight corners from its neighbour, and the foot of his staff flew off as a bent stick. In the fight at true size on the second sheet of phase 5 it is there, a thin dark line at the foot of his staff, and I overlooked it. Found now, when both models were drawn beside each other. `build()` now refuses a piece whose weights do not fit, and `phase6.py` reads back both models. The kit reads back only the full one.
- **R3, what still meets.** The run: the tips of two belt plates touch the frame at his right hip, 2 of 16 pictures, 6 faces. The blow: the vault's lower edge presses into the cloak while he winds up, 3 pictures, hidden behind him. The throw: sleeve and cloak in 1 picture. The fall: the hem of his skirt lies across his boots, and coins, frame and cloak brush each other while he goes down, 22 pictures. Not counted, because it is meant: the pads that carry the vault press the cloak to his back, and his hand takes hold of the coins.
- **Fewer meetings by moving him, not by hiding them.** His feet come up 4 cm less in the run, they lie further apart when he falls (before that both boots came through the cloak for 49 pictures), a wall in the cloth's sums where the frame runs past his hip, and spheres for heels, arm and belt gear.
- **He showed where he had been cut open.** In phase 4 every triangle nobody can see was removed, but only the approved poses were asked. The clips show more of him. Now the pictures of all nine clips are asked too. The knees of his trousers always stay, and his greaves have an inside along the rim, seen from behind when he runs. The sheet was painted again for them: 1.9 of 255 steps different on average.
- **The kit's test of the file cried wolf: 47 mm.** Blender's reader glues a bone to the tip of its parent where the two touch and then drops the bone's own shift. The file was right. `phase6.py` sets the bones free before it compares.
- **A bone that leaves its place in one picture needs a key in all of them.** Without it the FBX let it drift between the keys, 114 mm at worst. `clips()` now names these bones for the exporter.
- **Mended from phase 5:** the cloak no longer folds over itself in the throw, and the fur follows the raised shoulder in Seize.
- **The hand flipped over** between palm down and palm up, because its two directions passed through nothing on the way. It now turns as a whole.

## Files
- `tools/blender/heroes/guildmaster/motion.py`: the nine movements, the cloth and the coins.
- `tools/blender/heroes/guildmaster/film.py`: draws him with OpenGL in a tenth of a second, for looking at movement and for the video.
- `tools/blender/heroes/guildmaster/phase6.py`: the measurements, the sheet, the video and the files for Unity.
- `tools/blender/heroes/guildmaster/model.py`: `loosen()` binds skirt, fur and cloak for movement, `slim()` thins both models.
- `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/Art/Guildmaster.fbx`: both models, the skeleton and all nine clips.
- `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/GuildmasterHero.cs`: gestures, second idle, coins, door and the gold that breaks off.
- `Assets/GameSystems/Editor/PrefabAuthoring/GuildmasterHeroAuthor.cs`: import settings, controller with its four layers, prefab, and the slide of his feet as Unity plays it.
- `Assets/GameSystems/Editor/CurseLookProbe.Heroes.cs`: the new order `deed <group> <gesture>` plays one gesture alone.

## How to rebuild it
```
python tools/blender/heroes/guildmaster/phase6.py numbers       2 minutes, everything measured, FBX and sheets into <work folder>/Guildmaster/unity
python tools/blender/heroes/guildmaster/phase6.py sheet         1 minute
python tools/blender/heroes/guildmaster/phase6.py film          6 minutes
python tools/blender/heroes/guildmaster/phase6.py arms Attack   his arms from four sides, picture by picture
```

It needs `pip install moderngl` beside what the kit asks for. After a change to the shape paint him first: `python tools/blender/heroes/make.py Guildmaster model`. Then copy FBX and the three sheets into `Art/` and run *Waning Border > Art > Units > Author Guildmaster*. It writes what it did to `Temp/guildmaster/author.txt`.

## Questions for the developer
1. **Is the run right?** Short, low steps under a heavy load, at 7 m/s. I recommend keeping it. A longer stride would look faster and lighter.
2. **Is anything wrong or missing among the nine movements?** I would add nothing before you have seen him in a match.

## His answer
Asked on 2026-12-30 19:37.

**Approved, 2026-12-30 19:37:**
> (covered by his answer in phase 4, see 4_Model.md)

## Carried into phase 7
- **Covered by his answer "Pass it onto unity".** Phase 7 needs his own answer. He gets the sheets and the video of phases 5 to 7 together, with one numbered list of questions.
- The two questions of phase 5 and the two of phase 6 are still to be put to him.
- The four skills he wants: **coin throw** at level 1 ("he can throw coins to a point in his vicinity. Enemies are forcefully moved to the last point for 2 seconds", 12 m, answered on 30 December), **Bounty** at level 3 (kills around him earn supplies, then iron, then veilstone), **Restock** at level 6 (30 HP, removes debuffs), **Seize** at level 10 (take control of 20 enemy units). They replace Bounty, Stake, Liquidate and Windfall. The design documents change first.
- Skills below level 10 cast themselves, Seize is the one the player presses.
- The view plays a gesture when it is told to (`GuildmasterHero.Play`). In the game the coins leave his hand .37 seconds after the start of the throw, the staff strikes .37 seconds after the start of Restock, and in Seize they are his after 1.07 seconds. What the rules do has to fall together with that.
- The gold breaks off at picture 37 of his death, and the round door opens only in Seize.
- When his body dissolves, his cloak turns grey: the dissolving material does not know the player's colour.
- His old place in `EliteKit.cs` would overwrite the new prefab, and `FloatingHealthBars.cs` does not ask him yet how high his bar has to sit.

