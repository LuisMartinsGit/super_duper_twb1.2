---
hero: Guildmaster
phase: 7
name: In Game
status: sent
round: 1
opened: 2026-12-30 19:37 +0000
sent: 2026-12-30 22:22 +0000
approved: 
seal: 98c9ca75d1ad
work: 6a9a832909f9
---
# Guildmaster, phase 7: In Game

## Goal
Put it into the game, see it in real matches, and leave the project tidy.

## Carried in
- **Covered by his answer "Pass it onto unity".** Phase 7 needs his own answer. He gets the sheets and the video of phases 5 to 7 together, with one numbered list of questions.
- The two questions of phase 5 and the two of phase 6 are still to be put to him.
- The four skills he wants: **coin throw** at level 1 ("he can throw coins to a point in his vicinity. Enemies are forcefully moved to the last point for 2 seconds", 12 m, answered on 30 December), **Bounty** at level 3 (kills around him earn supplies, then iron, then veilstone), **Restock** at level 6 (30 HP, removes debuffs), **Seize** at level 10 (take control of 20 enemy units). They replace Bounty, Stake, Liquidate and Windfall. The design documents change first.
- Skills below level 10 cast themselves, Seize is the one the player presses.
- The view plays a gesture when it is told to (`GuildmasterHero.Play`). In the game the coins leave his hand .37 seconds after the start of the throw, the staff strikes .37 seconds after the start of Restock, and in Seize they are his after 1.07 seconds. What the rules do has to fall together with that.
- The gold breaks off at picture 37 of his death, and the round door opens only in Seize.
- When his body dissolves, his cloak turns grey: the dissolving material does not know the player's colour.
- His old place in `EliteKit.cs` would overwrite the new prefab, and `FloatingHealthBars.cs` does not ask him yet how high his bar has to sit.

## What I made
He stands in the game in place of the old Guildmaster, under the old name (`Sect_Guildmaster`) and with the old price and values: 300 supplies, 200 iron, 150 veilstone, 640 health, 34 damage, 7 m/s. New are his body, his movements, his four skills, what is seen and heard of them, his portrait and four icons.

| Skill | From | What it does | Again after | Who casts it |
|---|---|---|---|---|
| Largesse | level 1 | coins up to 12 m away; enemies within 15 m of them drop everything and go for them for 2 seconds, then do what they were told | 30 s | he himself, when 3 or more would go |
| Bounty | level 3 | every enemy who dies within 15 m pays a quarter of what he cost: supplies, iron too from level 6, veilstone too from level 10 | always on | |
| Restock | level 6 | 30 health for his side within 15 m, and all that an enemy has put on them is gone | 45 s | he himself, when 3 or more need it |
| Seize | level 10 | the 20 nearest enemy soldiers within 25 m are his player's for good | 600 s | the player |

- **What is seen** is his own gold: one coin and one cube cut out of his model, wearing his paint. A handful of coins flies and lies on the ground, and a coin turns over the head of everybody who runs for it. Cubes fly to his vault when a death pays him, and out of it when he restocks or buys. A golden and a cyan ring show how far it reaches.
- **What is heard** comes from the game's own sounds: a purse, the chime of the Bounty Ward, a crate, a deal struck.
- **Not for sale:** heroes, great units, the curse's creatures, Workers, Scouts, caravans, soldiers called up for a while, soldiers on a wall. Who is bought keeps his health, and his weapons and armour go by his new master's research.
- **When he dissolves,** he keeps his own colours to the end. The game's dissolving cloth turned him grey, so his shader now does it itself. The Ledger wears the same one: killed beside him, he falls apart as before and now dissolves in his own colours too.
- **Computer players** cast Seize from 8 soldiers on, and let go of soldiers who have been bought from them.

![Every skill in four pictures, a whole battle, his death, his panel, and the list of what has changed in the project](sheets/7_in_game.jpg)

![Out of running matches on two maps, by day, at dusk and at midnight, with the game's own sound, 53 seconds](sheets/7_in_game.mp4)

## Decisions
- **Chosen:** the first skill is called Largesse. That is the old word for a lord who throws coins to the crowd, and he does just that.
- **Chosen:** he throws over their heads, away from his own side. So they turn their backs on your soldiers, and it helps you although nobody aims it.
- **Chosen:** a quarter of the price for Bounty. A Spearman pays 15 supplies, a War Wagon at most 50, 40 and 30. It is felt in a big battle and does not replace a mine.
- **Chosen:** Seize never costs the enemy his heroes or his Workers. Twenty soldiers can turn a battle; without Workers he could not go on at all.
- **Chosen:** what flies about him is drawn by one script for all Guildmasters, 16 coins and at most 6 cubes for each death. The rules only tell it what has happened, so it cannot change a match.
- **Chosen:** the old files stay until his yes. Nothing in a match uses them any more.

## Checks
| Id | Check | Target | Result | Evidence | Verdict |
|---|---|---|---|---|---|
| G1 | Console | no new error or warning | none from him, in any test match or in the Replay Check; the few there were came from the test tool itself | numbers/7_in_game.txt, numbers/7_replay.txt | pass |
| G2 | Real matches | 2 maps with different light: idle, run, turn, fight, every ability, death | Forgefall in the late morning, Yiel Lymwerra at noon, dusk and midnight: all of it seen and filmed, every amount checked against the rule | sheets/7_in_game.mp4, sheets/7_in_game.jpg, numbers/7_in_game.txt | pass |
| G3 | Frame time | no slower than the unit it replaces | 60 of him 21.3 to 22.2 ms, 60 Wardens 21.4 to 22.2 ms, 200 draw calls fewer. The Warden is of the kit the old Guildmaster was made of | numbers/7_in_game.txt | pass |
| G4 | Player colour | the owner's, and the new owner's when that changes | blue, red, yellow, each in the same picture | sheets/7_in_game.jpg, numbers/7_in_game.txt | pass |
| G5 | Click box, ring, health bar, collision radius | fit its real size | box 1.35 x 2.90 x 1.50 m, 178 of 180 clicks on him find him, the bar clears the gold; the radius of 0.55 m leaves out the back of his vault | numbers/7_in_game.txt, sheets/7_in_game.jpg | accepted |
| G6 | Death | plays to the end, nothing left behind | he falls, the gold breaks off, he lies for 15 seconds and dissolves within 1.5; only the pool of blood stays that every body leaves | sheets/7_in_game.mp4 | pass |
| G7 | Borders and rings on the ground | not painted on its body | filmed in the middle of a border, it stays on the ground | sheets/7_in_game.jpg | pass |
| G8 | Play mode | off again after the last test | off since 22:21, my last test | numbers/7_in_game.txt | pass |
| G9 | Look written into the design docs | Art_Direction.md and CHANGELOG.md name it | Art Direction 6.16, the changelog, and his page in Sects.md | docs/Design/Art_Direction.md, CHANGELOG.md | pass |
| G10 | Old files | listed for the developer, deleted only after his yes | listed below, none deleted | 7_In_Game.md | pass |

## Problems and fixes
- **G5, accepted: the radius.** 0.55 m is what every hero of a man's size has. The vault reaches 0.75 m behind his middle, so somebody standing right behind him can come 20 cm into it. His staff reaches 1.2 m from his middle: with a radius of 0.75 m he would no longer reach the man in front of him. I would leave it.
- **Seize broke off in the middle of a fight.** He turned on the next enemy by himself, and the game took that for a new order. Now only an order, a stun or death breaks a skill that takes time. **This holds for every unit and every skill of that kind**, Raze and the wards among them.
- **A press on Seize was lost** if he was just throwing or restocking. A level 10 skill now waits the third of a second until his hands are free.
- **The gold drowned in the game's green healing clouds**, twenty at a time. Whoever heals with a look of his own now says so, and the green stays away.
- **Bought soldiers stayed red and stood still.** The body has to be built again for the new owner, and stance, quarrels and queued orders have to go.
- **A computer player went on leading soldiers who were no longer his.** It now strikes them off its lists.
- **His health bar ran through the gold.** The height of the heap in the pose of the file is not its height in the game. Measured from pictures, from four sides and two distances.
- **A match seemed to hang.** It was my test: an order without its number stopped all later orders, without a word. For the next hero: look into the probe's own log first.
- **What I could not test:** two computers over a network. The Replay Check is the nearest to it: the same match twice, 120 of 120 states the same, and a game saved while coins lay on the ground goes on the same way. And I cannot hear. I chose the sounds by what they stand for and measured how loud they are.

## Files
His own:
- `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/Abilities/Largesse/Largesse.asset`, `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/Abilities/Bounty/Bounty.asset`, `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/Abilities/Restock/Restock.asset`, `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/Abilities/Seize/Seize.asset`: the values of his skills. The rules lie beside them, one script each.
- `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/GuildmasterGold.asset`: sizes and colours of all that flies, turns and shines. `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/GuildmasterGold.cs` draws it, `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/GuildmasterSignals.cs` brings it the news from the rules.
- `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/GuildmasterHero.cs`: plays the gesture to the skill and says how high his bar sits.
- `Assets/GameSystems/Editor/PrefabAuthoring/GuildmasterHeroAuthor.cs`: *Waning Border > Art > Units > Author Guildmaster*.
- `Assets/GameSystems/Editor/CurseLookProbe.Heroes.cs`, `Assets/GameSystems/Editor/ReplayCheck.Guildmaster.cs`: the test orders, explained at the top of each file.
- `tools/blender/heroes/guildmaster/gold.py`, `tools/blender/heroes/guildmaster/icons.py`, `tools/blender/heroes/guildmaster/phase7.py`: the coin and the cube, the icons and the portrait, the film and the sheet.

Changed for everybody:
- `Assets/GameSystems/Abilities/AbilityLifecycleSystem.cs`: what breaks a skill that takes time, and the press that waits.
- `Assets/GameSystems/Rendering/Units/CorpseDissolver.cs`, `Assets/GameData/TechTree/Civs/Alanthor/Units/Ledger/Art/LedgerBody.shader`: a painted hero dissolves in his own colours.
- `Assets/GameSystems/Presentation/UI/Ingame/FloatingHealthBars.cs`, `Assets/GameSystems/Rendering/Units/IBarHeight.cs`: a unit that is taller than a man says so itself.
- `Assets/GameSystems/Rendering/Units/UnitHealVfx.cs`: no green clouds where a healer has a look of his own.
- `Assets/GameSystems/AI/SimpleAISystem/SimpleAISystem.Lost.cs`: a computer player lets go of soldiers who have changed sides.
- `Assets/GameSystems/Core/Save/SaveGameFile.cs`: coins on the ground are saved.
- `Assets/GameSystems/Abilities/HeroAutoCastSystem.cs`, `Assets/GameSystems/Abilities/AbilityEffectExecutor.cs`, `Assets/GameData/TechTree/Shared/Abilities/AbilityCard.cs`: six new effects, and when he casts by himself.
- `Assets/GameSystems/Editor/PrefabAuthoring/EliteKit.cs`: no longer builds the old Guildmaster over the new one.

Old, unused and not deleted:
- `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/Abilities/Stake/Stake.asset`, `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/Abilities/Liquidate/Liquidate.asset`, `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/Abilities/Windfall/Windfall.asset`, `Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/Abilities/Windfall/GuildmasterWindfall.cs`, with their texts and their code in the shared files.
- `Assets/GameData/TechTree/Age0/Buildings/Barracks/Units/Art/Guildmaster_Body.asset`, and beside it Guildmaster_Main_T0 to T4 and Guildmaster_Off_T0 to T4: the eleven meshes of the old body.

## How to rebuild it
```
python tools/blender/heroes/guildmaster/gold.py                           the coin and the cube, seconds
python tools/blender/heroes/guildmaster/icons.py                          the four icons; with --him his portrait
python tools/blender/heroes/guildmaster/phase7.py film <takes> <folder>   the film, 2 minutes
python tools/blender/heroes/guildmaster/phase7.py sheet <takes> <folder>  the sheet, seconds
```

After the first two run *Waning Border > Art > Units > Author Guildmaster*. `<takes>` are films from the editor's *Curse Look Probe*, `<folder>` is the one this document lies in. In a match: *Waning Border > Debug > Curse Look Probe*, first Launch, then Run, with the orders in `Temp/curse-look/probe.txt`.

## Questions for the developer
Phases 5, 6 and 7 together. If you agree with everything I recommend, a yes is enough.

1. **Do look and movement feel right in the game?** The run has short, heavy steps, because he carries his whole Treasury. I recommend leaving it.
2. **Does he stand out enough, or too much?** The gold is the first thing the eye finds. I recommend leaving it: at level 1 it is a single cube.
3. **Brown and maroon look too alike on him at midnight from behind.** I could make these two colours a little lighter on heroes. I recommend leaving them, his soldiers would no longer match him.
4. **Shall he throw the coins by himself?** Every skill below level 10 casts itself, so he does it as soon as 3 enemies would go. The other way is that you press it and aim. I recommend leaving it.
5. **Are the numbers right?** A quarter of the price for a kill, iron from level 6, veilstone from level 10, circles of 15 m, 25 m for Seize, and 30, 45 and 600 seconds between two casts.
6. **May the new rule hold for all units?** Only an order, a stun or death breaks a skill that takes time. I recommend yes. Otherwise I limit it to him.
7. **May I delete the old files?** Stake, Liquidate, Windfall and the eleven old meshes. I recommend yes.
8. **Are the sounds right?** Listen to the film. They come from the game's own sounds, and I cannot hear them.

## His answer
Asked on 2026-12-30 22:22.

