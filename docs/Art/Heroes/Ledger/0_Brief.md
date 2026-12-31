---
hero: Ledger
phase: 0
name: Brief
status: approved
round: 1
opened: 2026-12-23
sent: 
approved: 2026-12-23
seal: 
work: 
assets: Assets/GameData/TechTree/Civs/Alanthor/Units/Ledger
sources: tools/blender/heroes/ledger
---
# Ledger, phase 0: Brief

## Goal
Know what the developer asked for, what the game already says about this hero, and what nobody may change.

## What the developer asked for
2026-12-23:
> read this guide: [Steam Support :: Dota 2 Workshop - Character Art Guide](https://help.steampowered.com/en/faqs/view/0688-7692-4D5A-1935) Create the LEdger Hero for my game. The ledger is a mechanical computer that scuttles on 5 long spider-like legs. It is powered by a large shinging crystal and has two mechanical arms. The whole vibe should be aetherpunk, with brass colors and neon flowing patterns. ask for feedback at the end of each step.

A walking calculating machine that has to be recognised from a camera high above, drawn by the principles of that guide, with his word at the end of every step.

## What the game says
- A hero is one unit of its kind, stronger than every other unit, trained like a soldier: `docs/Design/Heroes.md`
- The Ledger is an armoured automaton that also drives the economy around it: `docs/Design/Heroes.md`
- Automate Facility boosts a building: he works a holographic screen while he does it. Iron Frame makes him take less damage: `docs/Design/Heroes.md`
- He belongs to the Alanthor: fortress builders whose magic is a machine, runes, a cool light: `docs/Design/Art_Direction.md`
- The crystal in his body is the player's own colour: `docs/Design/Age_1_Alanthor.md`
- Violet is the curse, cyan is veilstone. Nothing else may be taken for them: `docs/Design/Art_Direction.md`
- He is no man, so the rule of one body height does not bind him: `docs/Design/Art_Direction.md`

## Must keep
- Five long legs, two arms, one large crystal, brass, flowing neon: his words.
- The lower body moves in every direction without turning, the upper body turns to where he goes.
- No signs that look Norse, those are the Feraldis'. No real religious signs anywhere in the game.
- Blue, black and brown players have to be found as fast as yellow ones.

## Where it will be seen
At the time the project could not be reached, so the camera was assumed: pitch 52, later 50. The real one, from `CameraController.asset`: pitch 47, yaw 45, lens 40, 37.5 m away when a match starts. One metre is 40 pixels at 1080p, the Ledger about 150 pixels tall. Beside him: spearmen 1.8 m tall, archers, riders, siege engines, on grass, sand, snow, rock and cursed ground.

## Movements it needs
- Idle: breathing, cogs, a ticking counter. Code
- Walk and run in any direction, the feet planted, on uneven ground. Code
- Turning the upper body. Code
- Automate Facility: works the screen with both hands. Code
- Iron Frame: folds his book round the crystal. Code
- Shut down, wake up, fall to pieces. Code
- No attack: the developer, 2026-12-24

## Targets changed for this hero
None

## Assumptions
- The camera, see above.
- Unity's URP, one texture sheet of 2048, 14,000 to 17,000 triangles for a unit of which there is one a player.
- Two arms, as he wrote. An older note of his had four.

## Files
- `docs/Design/Heroes.md`: what a hero is and does
- `docs/Design/Art_Direction.md`: light, palettes, what may glow
- `tools/blender/heroes/ledger/hero.py`: the Ledger as the drawing kit reads him

These eight documents were written on 2026-12-29 from the scripts, the sheets and the messages of 23 and 24 December. Nothing had been written down at the time. That is why the lock exists.

## Carried into phase 1
- Five legs at 72 degrees look the same from every side. Something above them has to say where the front is.
- The crystal is large and stands where the camera sees it.
- He has to look like a computer, not like a spider with a gem.

