# Music (2026-12-24)

The match score follows what the player is doing. It is presentation only: it reads the
world and one count the simulation only writes, so it cannot affect lockstep.

Outside a match the menu theme plays, as before.

## The pieces

All pieces share one tempo and one pedal note. The clips are in `GameData/Audio/Music/`.

| Piece | Clip | Plays when |
|-------|------|------------|
| **Peace theme** (loop) | 03 Exploracao | The local player is not fighting |
| **War theme** (loop) | 04 Combate | The local player is fighting |
| **Base ambience** (loop) | 01 Orla da Vila | The camera looks at a base |
| **March** (loop) | 02 Coluna em Marcha | An army is marching across the screen |
| **Battle won** (stinger) | 05 Vitoria | A battle ends in the player's favour |
| **Battle lost** (stinger) | 06 Derrota | A battle ends against the player |
| **Notable event** (stinger) | 07 Acontecimento Notavel | The player takes a territory, a landmark falls, the player leaves Age 0 |

## Rules

- **The four loops never restart.** They start on the same sample when the match scene
  loads and run for the whole match. Only their volumes move, so the peace and war themes
  are always at the same bar and a crossfade lands in time.
- **Combat is weapon hits.** A hostile weapon hit given or taken by the local player counts
  (posted where the under-attack horn is, so cursed-ground decay does not count). Enough hits
  inside a short window start the war theme; a stretch with none ends the battle and brings
  the peace theme back. A single stray arrow does not change the music.
- **A battle has a result only when it was a battle.** At its end the units the player killed
  and lost since it began are compared (counts, from `MatchScore`). Under a minimum of
  casualties there is no stinger; a clear margin either way plays the won or lost stinger;
  an even fight plays neither. The end of the match keeps its own fanfare
  ([Alert_Sounds.md](Alert_Sounds.md)) and plays no battle stinger.
- **A base is buildings round the point the camera looks at.** A few buildings of one side
  within a radius of the middle of the screen, walls and palisades left out, curse nodes
  never. The player's own and allied bases always count. Another side's base counts only
  while the player can see those buildings, so the ambience never tells what stands under fog.
  During a fight the ambience drops to a share of its volume.
- **The march is heard from the army.** An army is formations on the move under one order
  (a large army is split into several formations that share a convoy), with a minimum of
  soldiers; Workers do not count. The sound sits on the leader of its largest formation and
  is placed in the world, so it pans and fades with the camera. Only one army is heard: the
  one whose leader is on screen nearest the middle. A hostile army must be in sight. It stops
  when the formation arrives.
- **Stingers start on a beat** of the main theme, and the loops dip under them. A battle's
  result always plays. Notable events closer together than a minimum gap play once.
- **Notable events are the player's own gains.** A territory count that goes up, the age-up
  completing, and any landmark (the culture's choice building) falling into rubble. The
  opening seconds of a match are not events (the home claim, a start-age promotion), and
  neither is what a loaded game arrives with.
- **A replay seek is silent** and nothing it passes over is an event. A paused game does not
  end a battle.
- **Volume** is the music slider. A headless run creates no music at all.

## Where it lives

`GameSystems/Audio/MusicManager.cs` is the mixer (sources, fades, scheduling) and
`MusicManager.Director.cs` reads the match. Every clip, level, fade, threshold, radius and
the tempo is on `MusicManager.asset` beside them (`MusicManagerConfig`). The combat count is
`SimSignals.Fight`, posted by `CombatDamageHelper.ApplyBonusDamageOnHit`. The loops are
imported as streaming clips and the stingers preloaded. The tracks are Alanthor's; a second
culture's score means a second set of clips on the asset, chosen by culture.
