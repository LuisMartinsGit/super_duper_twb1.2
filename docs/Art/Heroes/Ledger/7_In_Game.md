---
hero: Ledger
phase: 7
name: In Game
status: approved
round: 1
opened: 2026-12-23
sent: 2026-12-24
approved: 2026-12-24
seal: 6b6d1e5f29a2
work: ca2df77f55fe
---
# Ledger, phase 7: In Game

## Goal
Put it into the game, see it in real matches, and leave the project tidy.

## Carried in
- He goes into the game in place of the old Ledger, with a video of every animation on Yiel Lymwérra: his words.
- The prefab stays out of SubScenes, baking would delete the walking script.
- He runs up to 7.5 m/s in the game: test the walk at that speed first.

## What I made
The package fitted to the project: model, sheets and shaders in the unit's `Art/` folder, `LedgerRig` for the walk, `LedgerHero` which reads the entity (facing, casting, damage reduction, owner, health) and moves the three sliders, `LedgerDisassembly` for his end. One menu, Author Ledger Hero, sets the import settings and builds the prefab again after every export. A film tool records shots from a list while a match runs.

After his answers: collision radius 1.4 with a rule that moving soldiers walk round him, no blood, one sun on every map, the old files deleted.

![Eight pictures from a match on Yiel Lymwérra](sheets/7_in_game.jpg)

## Decisions
- **Chosen:** import settings in the author script, because a new AssetPostprocessor makes Unity import every model of the project again.
- **Chosen:** his answer to the light at .62 and his colours at .82 strength, because the game's sun and grading made the brass lemon yellow.
- **Chosen:** he shuts down first and falls apart after, because the entity lives on for two seconds and he stood there unmoved.

## Checks
| Id | Check | Target | Result | Evidence | Verdict |
|---|---|---|---|---|---|
| G1 | Console | no new error or warning | no new error | numbers/7_in_game.txt | pass |
| G2 | Real matches | 2 maps with different light: idle, run, turn, fight, every ability, death | Yiel Lymwérra and a test scene | sheets/7_in_game.jpg | accepted |
| G3 | Frame time | no slower than the unit it replaces | not compared | numbers/7_in_game.txt | accepted |
| G4 | Player colour | the owner's, and the new owner's when that changes | read from the owner, again when he changes | numbers/7_in_game.txt | pass |
| G5 | Click box, ring, health bar, collision radius | fit its real size | radius 1.4, click box 2.6 x 4.2 x 2.6 m, bar at 4.5 m | numbers/7_in_game.txt | pass |
| G6 | Death | plays to the end, nothing left behind | shuts down, falls apart, dissolves after 8 s, no blood | sheets/7_in_game.jpg | pass |
| G7 | Borders and rings on the ground | not painted on its body | lines stay on the ground | numbers/7_in_game.txt | pass |
| G8 | Play mode | off again after the last test | off | numbers/7_in_game.txt | pass |
| G9 | Look written into the design docs | Art_Direction.md and CHANGELOG.md name it | both name him, how he looks stands in Age_1_Alanthor.md | docs/Design/Art_Direction.md, CHANGELOG.md, docs/Design/Age_1_Alanthor.md | pass |
| G10 | Old files | listed for the developer, deleted only after his yes | listed, then deleted after his yes | numbers/7_in_game.txt | pass |

## Problems and fixes
- Brass looked lemon yellow in the game: fixed on the material, by comparing screenshots with the sheet.
- The blue line of a territory was painted across his body. His shader now writes its rendering layer, as URP's own do.
- Soldiers walked between his legs and his ring was small: radius 0.5 to 1.4, after the developer's yes. Then his blows fell short, so his reach counts from his edge.
- His health bar crossed the middle of the book. It is at 4.5 m now.
- Two suns shone on eleven maps, a different one each match. The developer decided: one, stronger.
- Unity was left in play mode. The developer: "please make sure you stop play mode when done". The film tool leaves it by itself since.
- G3 is accepted: frame time was not compared, there is one Ledger a match.
- G2 is accepted: filmed on one map and one test scene only.

## Files
- `Assets/GameData/TechTree/Civs/Alanthor/Units/Ledger/LedgerHero.cs`: what he does in a match
- `Assets/GameData/TechTree/Civs/Alanthor/Units/Ledger/LedgerDisassembly.cs`: how he ends
- `Assets/GameData/TechTree/Civs/Alanthor/Units/Ledger/Art/LedgerBody.shader`: the shader, fit for every hero the kit paints
- `Assets/GameSystems/Editor/PrefabAuthoring/LedgerHeroAuthor.cs`: builds the prefab
- `Assets/GameSystems/Editor/LedgerFilm.cs`: records a match from a list of shots
- `numbers/7_in_game.txt`: the measurements

## How to rebuild it
```
python tools/blender/heroes/make.py Ledger export
```
Copy the FBX and the sheets into `Art/`, then in Unity: Waning Border > Art > Units > Author Ledger Hero.

## Questions for the developer
1. Do the look and the movement feel right in the game?
2. Do you want an attack animation? He has none.
3. Should I raise his collision radius from 0.5 to about 1.4? I would.
4. Should he stop bleeding? I would.
5. Should I remove the extra sun from your maps? I would.
6. Can I delete the old Ledger's files? One of them is not in git.

## His answer
Asked on 2026-12-24.

**Approved, 2026-12-24:**
> 1 - looks OK
> 2 - No
> 3 - Yes
> 4 - no blood
> 5 - yes
> 6 - yes

