# Replays and saved games

*2026-10-08.* Built from [Save_And_Replay_Plan.md](../Save_And_Replay_Plan.md)
(steps R1–R3, R5–R7 and saved-game design A, S1–S2 and S6). This page is the
rule; that one is the history of how it was chosen.

## 1. Single-player runs through lockstep (solo lockstep)

Every single-player **skirmish** now runs on the same driver as multiplayer:
a `LockstepManager` with no sockets and no peers. Every order — the player's
and the AI's — becomes a `LockstepCommand` stamped **one tick ahead**, and the
world steps at the fixed tick rate, exactly once per tick.

- **What the player feels:** what multiplayer already feels like — a fixed
  30 Hz simulation and one tick (≈33 ms) of input delay. Game speed and the
  pause menu work as before (the tick clock runs on `Time.deltaTime`).
- **What it buys:** a single-player match is now a reproducible stream of
  commands. That is what replays and saves are made of, and it removes the
  "works in single-player, desyncs in multiplayer" class of bug: there is no
  longer a separate single-player path.
- **Not in solo lockstep:** scenarios, the unit sandbox and the tutorial.
  Their tools write the world directly, so a recording of them could never
  reproduce the match; they stay frame-driven, record nothing and cannot be
  saved. `-twbNoSoloLockstep` turns solo lockstep off for diagnosis.

`GameSettings.UsesLockstep` is the test for "must this order travel as a
command?". `IsMultiplayer` is only for genuinely network things.

## 2. Replays

**Every lockstep match records its replay.** A replay is the match's set-up
plus every command it executed, tick by tick, plus the world's state hash once
a second. The AI's commands are in it too: the AI runs outside the simulation
and is not deterministic, so it does not think during playback — its recorded
decisions are replayed instead. The curse needs nothing; it is in the
simulation and seeded.

- **Where:** `Replays/` beside the executable (falls back to the user data
  folder if that is read-only). The newest replays are kept and older ones
  deleted; how many is `replaysKept` on `ReplayRecorder.asset`. Headless batch
  runs write `Replay.twbr` into the match's log folder instead.
- **Watching:** Load Game → **Replays** → Watch, or **Watch Replay** on the
  end-of-match screen. The view is a spectator's — no command panels, full
  vision, or the selected faction's vision — and no order can be given.
- **Playback bar:** clock, a progress bar (click to jump), pause (Space),
  speeds and a skip-ahead button (both on `ReplayControlsPanel.asset`), and
  restart. **The speeds are 0.5x, 1x, 2x and 5x, and nothing else**
  (2026-11-10). Speed changes how fast the match plays, never how the camera
  moves: every camera movement (edge scroll, key pan, zoom, rotation and their
  smoothing) runs on real time. Jumping **forward** fast-forwards; jumping **back** restarts the map
  and fast-forwards to the moment, because the simulation only runs forward.
- **Self-verifying:** playback compares its own state hash to the recorded
  one every second. The bar says *In sync* or *Out of sync from m:ss* — the
  first second the replay stopped being the match that was played (something
  changed the world outside the command stream).
- **A save belongs to the match (2026-12-28).** Writing a save leaves the
  running world in another order in memory: its copies are made in that world
  and then moved out of it. Fights go by that order (who strikes first), so
  the replay of a match that had been saved could part from it some time
  later. The recording therefore notes every save (a `saved` line), and
  playback makes the same copies at the same tick and throws them away.
- **Where things lie in memory is an accident, and no rule may rest on it.**
  Code of the simulation that lets the first of several win, or makes
  something new for each of them (new things take their network numbers in the
  order they are made in), walks by network number: `Core/StableOrder.cs`.
  Workers, training queues and the path fields do. The fights do not yet; for
  them the order is the same on every machine only because nothing outside the
  simulation adds or removes a component of a unit.
- **A match begins the same whatever was played before it (2026-12-28).** What
  outlives a match (statics, the systems themselves) is dropped when the next
  one begins (`SimCadence.Epoch`) and leaves no trace in its state. It is never
  taken down by the next match's own rules: the walks of level 3 walls were,
  which counted as a change of the ground in its first step. A replay watched
  right after such a match parted from it at once, and so would two players of
  whom only one had played such a match before.
- **End:** a replay of a decided match shows the same victory screen; one that
  was quit shows *REPLAY ENDED*. Both offer **Game Review** and **Watch
  Again**.
- **Build-bound:** a replay only plays on the build that recorded it (the
  file carries the build fingerprint: game version + lockstep protocol +
  save-format version, §3). Others are listed, greyed with the reason, but
  cannot be played.

## 3. Saved games

**A saved game is a snapshot of the match, and loading comes only from the
snapshot.** Nothing is re-simulated. (Revised 2026-10-08: the first version
re-simulated the replay up to a marker, so load time grew with the match.)

A `.twbsave` holds:

- **The world**: every simulation entity and component (`WorldSnapshot`,
  Unity's `SerializeUtility`) — every unit, building, projectile, node, bank
  and order.
- **The state the world does not hold** (`SnapshotState`): the territory
  meters, curse wrath and the curse brain, the blood map, research, hero
  ledgers, cultures, the clocks, every simulation system's timers, fractional
  carries and RNG streams (found by reflection, so a new system is covered
  without a code change), the explored-map fog, and the start positions.
- **The match record** (2026-11-10): everything the Game Review screen shows
  of the match so far (`MatchRecorder.Save.cs`, the `matchrecord` section) —
  so the review of a loaded match runs from the start of the match, not from
  the load. Tracks of units and buildings alive at the save carry on through
  their network ids. A save made before this has none; its review starts at
  the load.
- **The commands already ordered** for ticks after the save (one tick of input
  delay).
- **The replay so far**: the resumed match keeps writing it, so a loaded game
  still produces one whole-match replay.

Saving takes a fraction of a second. Loading boots the map, restores the
snapshot in place of the starting spawn, rebuilds what is derived from the map
(navigation cost field and flow caches, start clearing, passability of the
resource nodes, territory types), and starts the clock at the saved tick.

- **Saving:** pause menu (Esc) → **Save Game**. Shown only in a single-player
  lockstep match that is being played — not in multiplayer, not while watching
  a replay, not after the match is decided. **The player names the save**
  (2026-10-16): the menu switches to a Save page with a name field (pre-filled
  "<map> <min>-<sec>"); the name is the save's label AND its file name
  (`<name>.twbsave`; a name already taken gets `-2`, never an overwrite).
  The save carries a **preview**: the minimap as the player saw it at that
  moment, fog included, so a save never shows more than its owner had seen.
- **Loading:** main menu → **Load Game** → **Saved Games** → Load. Saves live
  in `Saves/` beside the executable and are never deleted automatically.
  Each row shows the preview and every player's colour and name, the local
  player's in gold.
- **Exact for gameplay, warm-up for pathing.** Every gameplay value comes back
  exactly — positions, health, banks, research, territory, the curse, every
  RNG stream. What is rebuilt rather than restored are the navigation caches
  (which flow field a unit was following), so units' paths in the first
  moments after a load can differ by a step from what they would have been.
  Loading the same save twice and giving the same orders gives the same match:
  the load itself is deterministic.
- **What does not survive a load:** the AI's private plans. It re-plans from
  the restored board.
- **A loaded game's replay embeds the snapshot** (a `snap` line). Watching it
  re-simulates up to the load, then restores that snapshot exactly as the
  player's load did and carries on — so the replay shows what the player
  actually played, and still verifies every recorded hash on both sides of the
  load. A save made after a load chains: each load adds its snapshot.
- **Build-bound**, like replays.
- **A save carries a format version (2026-10-19).** `save.txt` holds
  `format` (`SaveGameFile.SaveFormatVersion`, the one place the number lives)
  and `build` (the game version that wrote it). **Any change to the layout of
  simulation state** (a component or buffer added, removed or reshaped, a
  static or system field the snapshot carries) **bumps it**, and a save of any
  other version — or one with no version at all — **is refused with a
  message** naming the version that made it ("This save was made with an
  older version of the game (0.0.47) and can't be loaded in this version.").
  The Load Game list still shows such a save, greyed with that reason; it is
  never hidden and never crashes the list. The version is also mixed into the
  build fingerprint, so replays recorded before a bump are refused the same
  way, and a replay whose embedded `snap` is of another format is refused
  before it plays.

### Clocks (2026-11-10)

**No saved value is ever measured against the application's clock.** The
match has its own clocks, both starting at zero when the match begins (after
the loading screen), both in the save, both carrying on from the saved value
after a load: `SimClock` (seconds of simulated time) and the ECS world clock
(`SystemAPI.Time.ElapsedTime`, restored from `save.txt`'s world clock). Any
time a simulation system or a saved static keeps — a throttle, a cooldown, a
"next notice at" — is one of those two.

`Time.time`, `Time.unscaledTime` and `Time.realtimeSinceStartup` count from
the launch of the program. A value taken from them and restored in another
launch lies minutes in that launch's future (or past): the fog pass kept its
throttle that way, and after a load in a fresh launch it did not run — no
building sight, and an explored map the main view never received while the
minimap showed it. They are allowed only in code the save never touches
(MonoBehaviours of the presentation, perf timing).

A system whose fields are only caches of something rebuilt at load is left out
of the save whole (`SnapshotState.OptOut`): the navigation stack, and the fog
pair `FogOfWarSystem` / `FogVisibilitySyncSystem` (static-layer hash, Unity
change versions, per-entity show/hide).

### Tables outside the world (2026-12-30)

Some answers are kept in a table that one system writes every so often and
others read: the road graph (Roads.md §0), whom the curse leaves alone
(Age_1_Runai.md §5.2). Such a table lies in statics, belongs to no system's
fields and is in no save, so after a load it is either empty or the one of the
match played before. **It is dropped when a match begins and made anew from the
restored world before the first tick of a loaded one**, not when its writer's
next turn comes: until then Farms walled up openings along the wrong roads, and
the curse went for caravans it had to leave alone, for as long as that took.

**And nothing a match remembers lies on an entity that a system makes for itself
in `OnCreate`.** Every world has such an entity of its own, and a load keeps the
one of the world it loads into and drops the saved one: whoever had fallen before
the save could not be brought back by Revive after it. It lies on an entity of the
match instead. The fallen lie on their side's bank (`FallenUnit`), which is saved,
belongs to one player and ends with the match.

A counter that hands out numbers the world keeps goes into the save with it
(`SnapshotState.StaticOwners`). The one of the convoys, the formations of one
march order that wait for each other, did not until the same day: it began anew
after a load, a march could get the number of one from before the save, and it
waited for strangers.

Multiplayer saves are out of scope (each peer records its own replay; a
resumed match would need every peer to load the same snapshot and reconnect).

## 4. The files

**Replay** (`.twbr`): UTF-8 text, tab-separated, documented in the header of
`Assets/GameSystems/Core/Replay/ReplayFile.cs` — header (build fingerprint, map,
`MatchSettingsSync` settings blob, players, the lobby slots, tick rate, input
delay), then `c` (command, lossless wire form), `h` (state hash), `saved` (the
match was saved before this tick), `snap` (tick + base64 saved game, for a
resumed match) and `end`.

**Saved game** (`.twbsave`): a zip, documented in the header of
`Assets/GameSystems/Core/Save/SaveGameFile.cs` — `save.txt` (format, build, tick, match time,
label, world clock), `replay.twbr`, `world.bin`, `state.bin`, `pending.txt`,
and the optional `preview.png` (the minimap bake; older saves have none and
still load).

## 5. Code

| Piece | Where |
|---|---|
| Format, header capture/apply | `GameSystems/Core/Replay/ReplayFile.cs` |
| Recorder (write-through, continuation after a load) | `GameSystems/Core/Replay/ReplayRecorder.cs` + `ReplayRecorder.asset` |
| World snapshot | `GameSystems/Core/Save/WorldSnapshot.cs` |
| Non-ECS state (statics, system fields) | `GameSystems/Core/Save/SnapshotState.cs`, `SnapshotCodec.cs`; Bootstrap's own section in `Bootstrap/SnapshotSections.cs`; the match record's in `Core/Diagnostics/MatchRecording/MatchRecorder.Save.cs` |
| Save file, Save Game | `GameSystems/Core/Save/SaveGameFile.cs`, `SaveGameWriter.cs` |
| Session carried across the scene load | `GameSystems/Core/Replay/ReplaySession.cs` |
| Folders, listing | `GameSystems/Core/Replay/SavedGames.cs` |
| Solo init, replay feed, hash verify | `LockstepManager.InitializeSolo` / `UpdateReplayFeed`, `LockstepBootstrap.InitializeSoloNow` |
| Snapshot load in place of the spawn | `SpawnDelayHelper.RestoreSnapshot` (from `GameBootstrap.InitializeFactions`) |
| Playback bar | `UI/Ingame/Panels/ReplayControlsPanel.cs` + `.asset` |
| End-screen buttons | `UI/Ingame/Panels/ReplayEndButtons.cs` (through `VictoryPanel.ExtraButtons`) |
| Pause-menu Save Game | `PauseMenuPanel.SaveGame` |
| Load Game screen | `Scenes/Menus/MainMenu/SavedGamesScreen.cs`, `LoadGameMenuButton.cs` |
| Headless verifier | `HeadlessBatch`: `-twbReplay <file>` (exit 0 identical, 42 diverged, 3 unreadable); `-twbSaveAt <s>` (save mid-match); `-twbResume <save> -twbLimit N`; `-twbOracle <save> -twbOracleReplay <replay>` (restore the snapshot, feed the uninterrupted match's commands, compare hashes — measures what a load does not carry) |
| The same in the editor, without a build (2026-12-28) | `GameSystems/Editor/ReplayCheck.cs`: **Waning Border > Debug > Replay Check** in play mode, orders in `Temp/replay-check/orders.txt` (listed at the top of the file); its matches' logs and replays go to `logs/checks`, so that they never push out a real match's. Plays a match of computer players (`match`), replays it (`verify`), loads a save made in the middle of it and compares **every component of every entity** with what was there when it was saved, then replays the loaded match too (`resume`): all three must be the same. `keep` before the match leaves its save for a built game (`-twbResume`, then `-twbOracle` in a second process): so whatever a check can set up in the editor is proved there too. Measured, not judged: `oracle` (paths differ after a load, §3) and `verify shuffle`, which lays the units elsewhere in memory every second and names what goes by the order they lie in. `marches` writes down whether the curse's armies get where they are going, `march` sends some of its creatures from one place to another, `heroes` and `skills` bring in what computer players do not have so early (the four Feraldis sects' heroes; the Siege Yard's skills and the giants' runes), and `closeups` draws the ground and the path round every unit that is on the move and gets nowhere |

The post-game Game Review screen records every match and every replay on sim
time: [Muster_Rolls_PostGame.md](Muster_Rolls_PostGame.md).
