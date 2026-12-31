---
hero: Ledger
phase: 6
name: Motion
status: approved
round: 1
opened: 2026-12-23
sent: 2026-12-23
approved: 2026-12-23
seal: 6394ff1b9294
work: 
---
# Ledger, phase 6: Motion

## Goal
Make it move, and make the files Unity needs. Its weight and its character show in the walk.

## Carried in
- Nothing to change on the look.
- Two models: the full one, and a light one for normal zoom.
- He walks without turning his legs, the upper body turns to where he goes.

## What I made
A skeleton of 78 bones, nine of them mounts, and a walk that is worked out while it runs. Every foot has a place on the ground and stays on it. A step is 0.4 of the cycle, neighbouring legs are two fifths of a cycle apart, so at most two of five feet are in the air. Stride and lift grow with speed. The hip swings toward the foot, the ankle is placed, the knee bends between them. The body sinks, leans into the walk and turns up to 480 degrees a second.

Three sliders run from 0 to 1 and blend: Operate (works the screen), Fold (the book closes round the crystal), Power (shut down and wake). The code exists twice, in C# for the game and in JavaScript for tests, and both give the same bones.

A light model of 6,835 triangles on the same sheet, five looping clips for whoever wants clips, two shaders for URP, a menu that builds the prefab.

![One walk cycle, four states, the two models, the skeleton](sheets/6_motion.jpg)

## Decisions
- **Chosen:** code instead of clips for the walk, because he moves in every direction without turning his legs and no set of clips covers that.
- **Chosen:** a holographic screen as a mesh of its own, because it can be taken out again. The developer had described it, it was shown here for the first time.
- **Chosen:** the body 6 cm higher and the stance wider while he walks, because raised thighs touched the drum.

## Checks
| Id | Check | Target | Result | Evidence | Verdict |
|---|---|---|---|---|---|
| R1 | Every state and ability has a movement | the list in the brief, none missing | idle, walk, run, turn, work, fold, shut down, wake | sheets/6_motion.jpg | pass |
| R2 | Planted feet | slide under 5 mm at every speed the unit can have | 0.00 mm from 1 to 5 m/s in 12 directions | numbers/6_motion.txt | pass |
| R3 | Parts through parts while moving | under 5 % of the pictures, each one named | 0 of 144 at 3 m/s, 2 of 60 at 5 m/s | numbers/6_motion.txt | pass |
| R4 | Looping clips | gap under 1 mm | 0.00 mm, three clips | numbers/6_motion.txt | pass |
| R5 | Arms and hands | watched from four sides at full frame rate, every fault fixed | hands reach the screen at every lean, watched in a one minute video | sheets/6_motion.jpg | pass |
| R6 | Light model | about 6,900 triangles; 5 % of pixels or fewer differ at game zoom | 6,835 triangles, 2 % of pixels | numbers/6_motion.txt | pass |
| R7 | The file read back in | worst vertex under 0.1 mm at rest and in every clip | 0.0 mm at rest and in five clips | numbers/6_motion.txt | pass |
| R8 | Scripts and shaders | 0 errors against the project's own versions | 0 errors, URP 14 to 17.7, C# 9 | numbers/6_motion.txt | pass |

## Problems and fixes
- Raised thighs hit the drum at 4 m/s and more. A map of all foot positions at three body heights showed the lowest height that is clear.
- The root bone carried a turn, so Unity would have shown him lying down. The root now points up.
- At 5 m/s the counter's window brushes a leg guard in 2 of 60 pictures, once more while shutting down. Named, left, too short to see.
- Shaders were compiled outside Unity against four versions of URP. One mistake was put in on purpose to see that the test finds it.
- In the video the labels stood on his feet and the horizon had a hard edge. Seen on a sheet of one picture in twenty, before the long render.

## Files
- `tools/blender/heroes/ledger/motion/rig.js`: the walk, twin of LedgerRig.cs
- `tools/blender/heroes/ledger/motion/spec.py`: bones, hinge axes, mounts
- `tools/blender/heroes/ledger/motion/feet.js`: the test for sliding feet
- `Assets/GameData/TechTree/Civs/Alanthor/Units/Ledger/LedgerRig.cs`: the walk in the game
- `numbers/6_motion.txt`: the measurements

## How to rebuild it
```
python tools/blender/heroes/make.py Ledger export
node tools/blender/heroes/ledger/motion/feet.js <folder with spec.json>
```
About six minutes. It needs Node for the walk.

## Questions for the developer
1. Does the walk feel right, or should it be heavier, slower or springier?
2. Should the holographic screen stay as it is, change or go?
3. Does anything red show in the Console when you import it?

## His answer
Asked on 2026-12-23.

**Approved, 2026-12-23:**
> Make a video of the ledger animations

**Approved, 2026-12-23:**
> Replace the game ledger with this one. Make a video of the ledger doing all it's animations in the yiel lymwerra map

## Carried into phase 7
- He goes into the game in place of the old Ledger, with a video of every animation on Yiel Lymwérra: his words.
- The prefab stays out of SubScenes, baking would delete the walking script.
- He runs up to 7.5 m/s in the game: test the walk at that speed first.

