# Sound effects (2026-12-24)

Every sound that is not music ([Music.md](Music.md)) or one of the map alerts
([Alert_Sounds.md](Alert_Sounds.md)). Presentation only: a caller says what happened, the
sound player picks a clip and decides whether it is heard. The simulation only writes to a
queue and reads nothing back, so sounds cannot affect lockstep.

The clips are the Alanthor set in `GameData/Audio/Alanthor/WAV/` (its `Catalogo.csv` says
what each one is for), and two sets that are synthesised: the Litharchs' wards in
`GameData/Audio/Wards/` (2026-12-26, `tools/audio/gen_ward_sounds.py`) and the curse's
creatures in `GameData/Audio/Creatures/` (2026-12-27, `tools/audio/gen_creature_sounds.py`).

## Two ways a sound is heard

- **Flat**: the interface, selection, order confirmations, notifications. Heard the same
  wherever the camera is.
- **In the world**: weapons, projectiles, spells, building work, hooves, boots, animals.
  Placed at a spot, so it pans and fades with the camera. A world sound is dropped when its
  spot is out of earshot, when the player cannot see that ground (fog never makes a sound),
  or when every voice is busy.

Each sound is a **cue**: a handful of clips, one picked at random and never the same twice
running, a volume, and a shortest gap between two plays. The gap is what keeps a battle or a
dragged order from becoming noise.

## What plays when

| Sound | When |
|-------|------|
| Click / confirm / cancel | A button, toggle or dropdown is pressed, in the menus and in a match. A control named as a confirmation or a cancel makes that sound |
| Panel opens / closes | The pause menu, the religion menu, the Field Guide, the Game Review screen, planning mode |
| Refused | An error notice: the order cannot be carried out |
| Notice / message | A plain notice; an announcement |
| Selection | One unit answers by its kind (infantry, archer, cavalry, Worker, religious), several as a group, an own building with a click. Nothing for an empty click or another side's things |
| Order | Move, attack, patrol, hold, stop, rally point, build / repair. The mounted variant when a rider is in the selection |
| Building ready, unit ready, research complete | The local player's own. Wall pieces are left out |
| Resource ran dry | A node in the player's ground is spent |
| Territory gained / lost | The player takes or loses a territory. A gain also plays the music's notable-event stinger, on its next beat |
| Under attack | A hostile weapon hit on the player's things: one alarm for a building (the base), one for a unit (troops). When it may repeat is [Alert_Sounds.md](Alert_Sounds.md)'s rule |
| Trade | A deal the player made at the Market |
| Hit | A weapon hit on a unit the player sees: melee, charge, arrow, bolt |
| Shot | An arrow, a ballista bolt, a siege stone and the stone landing, a crystal projectile |
| Building falls | Where it stood. The player's own and allied are always heard |
| Ability | At the caster, chosen by what the ability does: heal, shield, blessing, curse, charge, or a rune for the rest. Passives are silent, and so are the casts that plant a ward or cleanse: what they bring has sounds of its own (below) |
| Ward raised | A Litharch's ward grows out of the ground: its sect's voice comes in with its first pulse |
| Ward pulse | At every pulse, a breath and not a bell, for it comes as long as the ward stands. Cleansing: water in a bowl. Healing: a warm chord that is drawn in. Lookout: glass and a counting wheel. Bounty: small gold. Repair: stone and an iron clamp. War Drum: a skin struck softly three times. Ember: coals that breathe and crackle. Rust: iron that groans. Grudge: a breath drawn in, with chains. Wards of one kind pulse together, and only the one nearest to the camera is heard |
| Bounty paid | A unit has died in the circle of a Bounty Ward, and the ward pays |
| The Guildmaster | His coins come down: a purse. A death pays him: the Bounty Ward's own sound. His vault hands out: a crate of goods. He buys soldiers: a deal struck |
| Grudge answered | An enemy killed in the circle of a Grudge Ward, and is hurt for it: a blow and breaking glass |
| Cleanse Pulse | Where it lands |
| Curse pushed back | The wall of light of a Cleansing Ward or a Cleanse Pulse sets out against the curse: a low swell that leans into it, and crystal that grinds as it slides. Heard once a pulse, where the curse in its reach is nearest to the camera |
| Curse creature | One breaks out of the ground: it cracks, faster and higher. A Crystalling's two cuts; a Veilstinger's dart, a string of glass let go; the Godsplinter gathers, lobs, and the ball lands; its horn, then its weight; its wings, how it goes, and how it breaks on a wall. Each falls to pieces. They have no throat: nothing of it is a cry |
| Linked Veilstingers | The point over a group shoots, and a short crackle wherever the shot leaps to |
| Building work | Hammering from a building site near the point the camera looks at |
| Hooves, boots | Riders on the move near that point; men on foot when enough move together |
| Village | Animals and a distant forge while the camera is on a base and no battle is on |
| Wilds | Birds while the camera is away from any base and no battle is on |

## Rules

- **The opening seconds are silent for completions**: a start-age promotion or a loaded game
  finishes many things at once. A replay seek plays nothing.
- **The scene under the camera** (work, hooves, boots, ambience) is everything within a radius
  of the ground point at the middle of the screen, looked at a couple of times a second. A
  unit is moving when it stands somewhere else than at the last look.
- **A battle silences the ambience**, not the fighting.
- **Volume** is the EFFECTS VOLUME slider in the settings (`PlayerProfile.EffectsVolume`,
  applied by `GameSounds.SetVolume`), under the master volume.
- **A headless run** creates no sound player.

## Where it lives

`GameSystems/Audio/GameSounds.cs` plays (`GameSounds.Play` flat, `GameSounds.PlayAt` in the
world) and `GameSounds.Scene.cs` drains `SimSignals.Sound` and listens to the scene. Every
cue (clips, volume, gap) and every level, distance, radius and interval is on
`GameSounds.asset` beside them; a cue is named after its `Sfx` value. Adding a clip to a cue
or swapping one is an edit to the asset. The button click is
`Presentation/UI/Common/UiClickSounds.cs`, one listener for the whole interface.

The callers: `SelectionSystem` (selection), `SelectionOrders.Confirm` (orders),
`PlayerNotificationSystem` (notices), `UnitCombatVfx` (hits), `ProjectileVisualSystem`
(shots), `AbilityVfxPlayer` (abilities), `WardPulseVfx` (wards and Cleanse Pulses), `GuildmasterGold` (the Guildmaster's skills), `CurseCreatures` (the curse's creatures; made by `tools/audio/gen_creature_sounds.py`); and from the simulation, `SimSignals.Sound` in
`BuildingConstructionSystem`, `TrainingSystem`, `FactionResearchState`, `DeathSystem`,
`NodeCollapse`, `TerritoryClaimSystem` and `CommandRouter.MarketTradeDirect`.
