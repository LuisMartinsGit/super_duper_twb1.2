# The Waning Border — Player Manual

A real-time strategy game of culture, conquest, and the slow tide of the
The Border.

> **For game-design content** (resources, buildings, units, techs, factions,
> sects, era progression), see **[docs/Design/](docs/Design/Overview.md)** —
> the canonical truth source. This manual covers **player-facing UX only**:
> controls, hotkeys, UI, victory conditions, AI personalities, multiplayer.
> Earlier drafts of this manual carried duplicate mechanic content that
> conflicted with Design/; those sections were retired on 2026-05-19.

---

## Table of Contents

1. [Overview](#1-overview)
2. [Starting a Match](#2-starting-a-match)
3. [Controls & Interface](#3-controls--interface)
4. [Combat — Damage Math](#4-combat--damage-math)
5. [Victory Conditions](#5-victory-conditions)
6. [AI Opponents](#6-ai-opponents)
7. [Multiplayer](#7-multiplayer)
8. [Appendices](#8-appendices)

---

## 1. Overview

The Waning Border is an RTS in which you take command of one of three
rising cultures on a continent slowly being consumed by the The Border.
You start in a **neutral, pre-culture age (Age 0)**, gather supplies and
iron, and at the right moment commit your people to a culture — **Runai**
(nomadic traders), **Alanthor** (defensive forgemasters), or **Feraldis**
(fierce warbands). Each culture rewrites your economy, your buildings, and
your military doctrine.

Beyond the rival player factions, every map is haunted by **Veilstone Main
Nodes** — alien growths that spawn hostile veilstone creatures and slowly
spread border ground. Defeating, cleansing, or converting these nodes is
at the heart of every match — and it's the only source of **Glow**, the
late-game super-resource.

**Engine:** Unity 6 with DOTS/ECS for unit simulation; classic
MonoBehaviour UI on top.

**For the design-level mechanics this overview hints at:**
- [docs/Design/Overview.md § Movement axis](docs/Design/Overview.md#north-star-the-movement-axis) — the three-way faction triangle
- [docs/Design/Age_0.md](docs/Design/Age_0.md) — Age 0 starting buildings / units
- [docs/Design/Age_1_*.md](docs/Design/) — per-culture full tech trees
- [docs/Design/Overview.md § Glow economy](docs/Design/Overview.md#the-glow-economy-cross-faction) — how Glow is created and dropped

---

## 2. Starting a Match

### Game Modes

| Mode | Description |
|---|---|
| **Free-For-All** | Standard skirmish, 2+ player factions, no shared teams. |
| **Solo vs. Border** | A single player against the The Border AI. |
| **Scenario** | Pre-built maps such as *LargeMelee*, *FourWayCultures*, *WallSiege*. |
| **Sandbox** | Unrestricted building and testing — no victory conditions. |
| **Battalion Test** | Minimal bootstrap for testing formations. |
| **Pathfinding Test** | A diagnostic mode for navigation. |

### Starting Conditions

Every faction begins identically, regardless of mode:

- **Supplies:** 400
- **Iron:** 150
- **Veilstone:** 0
- **Glow:** 0
- **Age:** 0 (pre-culture / neutral aesthetic)
- **Religion Points:** 0
- **Starting structures:** One Shelter (your capital), placed at your spawn position.
  At age-up it automatically becomes the **Fortress** for every culture — the
  same building renamed, with Fortress levels L1-L3. There is no Hall, King's
  Court or Town Hall.
- **Starting army:** **5 Spearmen, 1 Scout and 3 Workers** — no Archers;
  Age 0 is the melee age and the bow arrives with the Age 1 Archery Range.
  One finished **House** stands beside the Shelter.
- **Population cap:** the Shelter's housing plus the starting House's (both
  set on their SOs — see the calculator `tools/calculator/TechTree.html`).

The map will also have one or more **Veilstone Main Nodes** pre-placed and a
scatter of **Cadavers** (veilstone corpses) to mine.

For the full breakdown of what you can build / train / research in Age 0,
see [docs/Design/Age_0.md](docs/Design/Age_0.md).

---

## 3. Controls & Interface

**Walls (Palisade in Age 0, Stone Wall for Alanthor):** pick the wall in the worker palette, then **press and drag** on the ground to draw it — it follows the cursor as a curve and **retracing over the path erases it** back to that point. Release to build the whole line; a plain click still places a single hub. Right-click / Esc cancels. What the code does today:
- Hubs go at the two **ends** of the stroke; a run longer than **11 modules (33 m)** gets extra hubs at **equal intervals** along it (`WallDrawTool.asset`). At most **24 hubs** per stroke.
- The curtain is laid in **3 m modules** and you pay per hub **and** per module.
- A bend tighter than a **12 m radius**, or a path crossing itself, turns red and is refused.
- The start and end **snap** onto a friendly hub of the same kind within **about 4.2 m** (twice the hub's radius) or onto a friendly wall section within **3 m** (one module), which becomes a hub — that is how you join or branch walls. Palisades and stone walls never join each other.
- Hubs do **not** snap to the build grid; the wall runs exactly where you drew it, on ground you own along its whole length.

### Selection

| Action | Control |
|---|---|
| Select one entity | Left Click |
| Drag-select multiple | Left Click + Drag |
| Select all identical units (on screen) | Double-click a unit (the same unit type, e.g. every Spearman; not every infantry unit) |
| Select all identical units (map-wide) | Ctrl + Double-click |
| Select an entire battalion | Click any of its members |
| Clear selection | Esc, or left-click empty terrain |

**Smart Military Drag:** A box drag prefers units over buildings, and
military units over economy units when both are inside the box.

### Camera

| Action | Control |
|---|---|
| Pan | Hold **Middle Mouse** + drag, push the cursor to a **screen edge**, or hold the **arrow keys** |
| Zoom | **Mouse wheel** (range ~15–80 units) |
| Rotate | **Ctrl + Mouse wheel** |
| Centre here | **Left-click the minimap** |
| Centre on group | Double-tap a control group key |

> **Tilt is not a control.** The camera pitches automatically with zoom: close
> in it sits low and near-horizontal, zoomed out it rises toward top-down. There
> is no key for it.
>
> **The minimap turns with you.** Its "up" is always the direction you are
> facing, so a blip's position on the minimap matches where it is on screen
> without any mental rotation.
>
> **The arrow keys pan (2026-10-11); WASD does not.** WASD panning was removed
> (2026-08-28) so **A** stays unambiguously attack-move and **D** unambiguously the
> Standard stance; the arrow keys clash with neither. They pan relative to where the
> camera looks, also while paused, and not while you are typing in a text field.
> Speed is `keyPanSpeed` in `CameraController.asset`.
>
> Edge panning does **not** fire while the cursor is over the interface — the
> minimap sits in the bottom-left corner, which is inside the edge band, so
> reaching for it would otherwise scroll the view away from what you were about
> to click.

### Keyboard Hotkeys

These are the defaults. **Settings > Key Bindings** rebinds most of them; Esc, the control
group keys, F1-F6 and the modifiers are fixed.

| Key | Command |
|---|---|
| **A** | Enter Attack-Move mode — next right-click is an attack-move order. |
| **P** | Enter Patrol mode — next right-click sets a patrol endpoint. |
| **S** | Stop — clear all commands on selected units. |
| **H** | Stance: **Defensive** (called Hold Position until 2026-11-18) — stop, and from now on stay completely passive: never moves on its own and does not even return fire. Your orders still work. |
| **D** | Stance: **Standard** (called Defensive until 2026-11-18) — returns fire on whatever attacks it, if it can reach it from where it stands; never pursues. |
| **G** | Stance: **Aggressive** (the default for your units) — engages anything it can see and pursues it up to 30 m from its post, then walks back. |
| **F** | **Follow camera** on / off (rebindable): the camera stays centred on the selected unit; with several selected, on the army's leader (its hero if one is selected, otherwise the first unit of the selection). While it is on the screen edge does not scroll and the pan keys are ignored; zoom and rotation still work. |
| **F8** | **AI budget window** (observer mode only, rebindable): shows the budget of the AI whose unit or building is selected - plan, posture, the three wallets and what each owes, bank, income, savings, the army's reading and its last purchases. Nothing for a human player or in a replay. |
| **Ping buttons** (beside the minimap) | Three buttons: yellow (look here), red with swords (attack here), blue with a shield (defend here). Click one, then click the ground or the minimap: your team sees a marker over the spot and a flashing icon on the minimap for five seconds. Right-click or Esc cancels. |
| **X** | Cycle formation shape: Box → Line → Wedge → Staggered. Re-slots the current selection immediately (AoE4-style). |
| **Skill buttons** (units' panel, above the separator line; at most three a unit) | Every automatic skill of the selected units (Charge, Parry, Choreographed Volleys, War Horn, ...) with its cooldown. A gold frame and "AUTO" = the units use it by themselves (the default). **Right-click** a skill to switch that off or on; **left-click** a cast skill to use it now. With several unit types selected, click a portrait in the selection roster to see that type's skills alone; click it again for all of them. |
| **B** | Cycle through idle Workers and center the camera. The **Idle** button in the resource panel, under the housing count, does the same and shows how many stand idle. |
| **Z** | Enter / exit Planning Mode (queue commands visually, execute on confirm). |
| **Esc** | Cascading: close menu → exit mode → clear selection → open menu. |
| **L** | Select your Litharch nearest the middle of the view (the camera goes to it if it is off screen). Rebindable. |
| **M** | Select all your military units, anywhere on the map: every unit that can attack, except Workers and Litharchs. Rebindable. |
| **1–0** | Recall control group (ten groups: 1 to 9, then 0). |
| **1–0 (double-tap)** | Recall **and** center camera. |
| **Ctrl + 1–0** | Save selection as control group. |
| **Shift + 1–0** | Add selection to control group. |

### Right-Click — Context-Sensitive

Right-click does whatever makes sense for the target:

| Target | Result |
|---|---|
| Ground | Move (in formation: units hold their shape en route — melee front, ranged back — at the slowest member's speed, slows included, with a +40% catch-up boost for stragglers; workers and far-away outliers path independently). The rear ranks keep formation right up to their own slots after the front has arrived. On an attack-move a unit that steps out of rank to fight falls back in once its fight is over. Formations hold their shape in multiplayer too. |
| Your own / allied stone wall (any piece, foot units) | Climb onto its wall-walk at the spot nearest the click — they go up at the nearest hub, wall tower or gate on their side. |
| Your own Battle Tower (foot units) | Garrison: they walk there and go inside on arrival (up to 4). |
| Your own finished Farm (Workers, Alanthor) | Put them to work: they walk there and go inside on arrival (up to 5); each one inside pays supplies every minute. A damaged Farm is repaired instead. |
| Overpass bridge deck | Send the selection OVER the bridge — any unit type; they climb a ramp, cross the deck, and descend the far side. Units not ordered onto the deck simply walk UNDER the span. |
| Enemy unit / building | Attack. |
| Friendly damaged building | Repair (with workers). |
| Friendly under-construction building | Resume building (with workers). |
| Friendly unit (Litharch selected) | Heal. |
| Veilstone Main Node, active (Acolyte selected) | Begin Conversion ritual (Runai). |
| Your own finished Temple of Ridan, with the Shardroot's bearer selected | Enshrine the Shardroot: the bearer walks to the Temple and stows it there (see *Enshrining it yourself* below). |
| Ground or resource, with only buildings selected | Set Rally Point. |
| Enemy, with a shooting building selected (Shelter/Fortress, tower, Keep, wall tower) | Direct its fire: the enemy takes one of the building's target slots while in range; the rest keep auto-firing. The order holds if the target walks out of range, and ends when it dies or you press **Stop**. On an emplacement, its engine attacks. |
| Enemy wall piece, no siege selected | Nothing — "Only siege can damage walls". Only siege units (and siege-firing buildings) can damage walls. |

**Right-Drag — face the formation.** Press the right button on open ground
with units selected, drag, and release: the army forms up **centred on the
point you pressed**, **facing the way you dragged**. While the button is held a
ghost shows one marker per unit — exactly where each will stand — and an arrow
for the facing. The army still marches facing its route and turns to the
ordered facing as it settles at the destination. With **A** armed the drag
gives an attack-move. A press that barely moves (under about a dozen pixels) is
an ordinary right-click; so is any press on an enemy, a building, a wall top or
a resource, and Shift (queueing) ignores the drag. The camera never uses the
right button (pan is the middle button), so the two never compete.

**Right-Drag length — the formation's width.** A **short drag** (under about
5 m of ground) only turns the army: it keeps its usual layout and faces the
way you dragged. Drag **farther** and the width follows: just past the dead
zone the formation is at its **broadest** (at most a dozen men per rank, so
never one endless line), and the farther you drag the **thinner and deeper**
it stands, down to three per rank at about 30 m. The ghost follows as you
drag, so you see the width before you release. A plain right-click keeps the
usual two-rank layout. The Wedge keeps its point and ignores the width.

**Shift + Right-Click** — Add an order to the END of each selected unit's
queue instead of replacing what it is doing (up to **15** queued orders per
unit). The first order starts at once if the unit is idle; the rest run in
turn as each one finishes. What you click decides the order: an enemy is a
queued **attack**, your construction site a queued **build**, a damaged
building a queued **repair**, a wounded ally a queued **heal** (for units that
can), anything else a queued **move** — or, with **A** / **P** armed, a
queued attack-move / patrol. Queued moves, attack-moves and patrols are
marched **in formation**; attacks and work orders are per unit. A queued
attack is dropped if its target dies or leaves your (and your allies')
sight. While walking queued moves, units **hold fire** — waypoints outweigh
the Aggressive stance; queue an attack-move if the route should fight. The
queued route is drawn with the usual movement lines. Any ordinary order
clears the queue.

**Freshly trained soldiers form up; placed soldiers stay put.** Four or
more newly trained soldiers gathered at a rally point (and nowhere near a
fight) tidy themselves into ranks where they stand, once. Any soldier you
have given an order to — a move, an attack, a patrol, a stop — stays exactly
where it ends up, for the rest of the match: an army you line up along a
cliff edge is never re-arranged behind your back.

### Control Groups

Save groups with Ctrl+1..0, recall with 1..0, add to a group with
Shift+1..9. Double-tap a number within 0.3 seconds to recall **and** center
the camera.

### UI Panels

| Panel | Location | Contents |
|---|---|---|
| **Resource HUD** | Bottom-left | Housing (with the **Idle** builders button under it), then Supplies, Iron, Veilstone and Religion Points. Under each amount, in the same type, is its net income **per minute** (green rising, red draining, grey flat; Religion only while it flows — from a standing Temple, held monuments and held Sanctums). Hover anywhere on a row for where that income comes from, source by source. |
| **Religion Menu** | Right edge | Sects, powers and the Tithe (**R**). Locked in Age 0: the tab stands dimmed reading "Age 1" until you age up; from Age 1 it opens once a Temple of Ridan is finished. |
| **Match Clock** | Top-center | Match time (sim time). While a **timed victory** runs — **Sanctum dominion** (one side holds every Sanctum) or **Shardroot ascension** (a Temple enshrines the Shardroot) — its countdown sits beside the clock for every player and spectator: "Your dominion: 07:32" in green when your side is winning, "Blue — Shardroot ascension 07:32" in red when you stand to lose. Two countdowns sit either side of the clock. A warning notice comes at the start, every 2.5 minutes of time left, at 1:00 and 0:30, and when the countdown is broken. |
| **Game Stats** | Bottom-center | Population, unit count, building count, focus count. |
| **Entity Info Panel** | Left | Portrait, HP, stats; or multi-selection grid for big groups. |
| **Entity Action Panel** | Left | Build buttons, train queue, research. With a building selected: always a 4 x 4 grid — units it trains (or its own commands) on the top row, research below, the building's level-up in the bottom-right cell; a building with more than fits shows a page button at the start of the bottom row. With units selected: the four formation shapes (top row) and the three stances (second row). The stance the whole selection shares is lit gold; in a mixed selection every stance present is lit dimmer and its tooltip says how many units hold it. |
| **Spell Panel** | Left | Active sect abilities with cooldowns (only after adopting a sect). |
| **Minimap** | Corner | Terrain, fog of war, ally / enemy markers; click to pan. |

### World Overlays

- **Formation Preview** — Green chevrons mark each unit's destination slot and facing.
- **Rally Point Display** — Blue marker plus a path line from the source building.
- **Floating Health Bars** — Above every unit, colored by HP%.
- **Floating Income** — `+10/s` style readouts above Workers and supply buildings.
- **Formation Drag Preview** — Right-drag on the ground instead of clicking: a ghost marker per unit shows where each will stand, and an arrow shows the facing, before you release to commit.
- **Movement Lines** — A selected unit's order is drawn as a line to its destination (yellow move, red attack, green build / repair / heal), with its queued steps chained on. A formation draws **one** line for the whole army, from its centre to its destination; a unit that leaves the ranks (to fight, or because it was too far away to join) draws its own.

### Building Placement

When you queue a building it follows the cursor as a ghost:

- **Green** = valid placement; **Red** = blocked. Clicking a red ghost tells you
  **why** — not your territory, held by another player or the curse, this
  territory already has a capital, not adjacent, worker too far, no worker
  selected, unsuitable ground, something already built there, or the building's
  own rule (a free node, blood, a forest).
- **Claiming territory with a capital** (the Shelter in Age 0, the Fortress
  after age-up): the capital is buildable, locks the territory it stands in,
  and is the one building you may place outside your own ground, and only
  - in an unclaimed territory that **borders one you already hold** — no
    hopping across the map; and
  - while **one of your selected workers stands within 30 m** of the site.
    Walk a worker out first, then place. The worker is named in the order, so
    in multiplayer the claim is refused if that worker has died or wandered off
    by the time the order runs.
  One capital per territory. See [docs/Design/Regions.md §2](docs/Design/Regions.md).
- **Mouse Wheel** rotates non-wall buildings in 15° steps.
- **Wall hubs** snap to a friendly hub of the same kind within about 4.2 m, or onto a friendly wall section within 3 m (see Walls above); they are not grid-snapped.
- **Shift + Click** to place keeps you in placement mode — drop several in a row. Each one is **added to the selected workers' build queue**; a plain click (no Shift) replaces the queue instead.
- **A planned building belongs to the worker queued to build it.** Giving that worker any other order (move, attack, stop, patrol, repair, a plain-click build…) drops its queue and **cancels and refunds** every plan in it no other worker still holds; if the worker dies, the same happens. Sites that already broke ground stay. See [docs/Design/Planned_Buildings.md §6](docs/Design/Planned_Buildings.md).
- **Right-click or Esc** to leave placement mode.

---

## 4. Combat — Damage Math

> Full unit stats, costs, and roles live in [docs/Design/](docs/Design/). This
> section covers only the runtime math the player will see in tooltips.

### Targeting

Idle units pick their own targets by **stance** (see
[docs/Design/Stances.md](docs/Design/Stances.md)):

| Stance | Picks a fight with | Returns fire | Pursues (from its post) |
|---|---|---|---|
| **Aggressive** (G, everyone's default) | anything inside its line of sight | yes | up to 30 m, then walks back |
| **Standard** (D) | only an enemy attacking it, inside its reach | yes | never |
| **Defensive** (H) | nothing | no | never |

The stance buttons are the bottom row of a unit selection's actions panel,
under the formations. (Until 2026-11-18 Standard was called Defensive and
Defensive was called Hold Position; the keys did not change.)

- **Your orders always win.** An attack order is carried out on every
  stance — a unit on Defensive walks over and fights the target you gave it.
  Stances only decide what a unit does *on its own*.
- **Emplaced engines** (Ballista / Trebuchet emplacements) are fixed
  mounts: they always shoot whatever comes into range and never move.
- **Support units** (Litharch, Lorekeeper, Inquisitor) never go looking
  for a fight; once armed they only fight back, and never chase into
  melee. A Litharch heals from a few metres back, prefers patients who are
  not in melee, and steps away when an enemy gets close.

- A unit's **post** is where it was last sent: a finished move, its rally
  point, or where you put it on Defensive.
- A stance is a mode, not an order: it survives every order — including
  **Stop** — until you pick another.
- **Explicit player move orders pause auto-acquire** — a unit you sent
  somewhere will not break off on its own.
- **Your attack orders are never cut short** by the leash, the stance or
  stuck recovery; the unit keeps after the target you gave it.
- **Attack-move and patrol** fight their way along with the Aggressive rules,
  whatever the stance, and resume the march after each fight.
- **Soldiers stand by their neighbours.** When one of your units is hit,
  your idle soldiers standing right next to it (Aggressive or Standard,
  not Defensive) go for the attacker, then walk back to their post. Units that
  are fighting or that you sent somewhere carry on; workers, scouts and
  healers stay put; allies' units do not join in.
- **Shooting gives a shooter away.** When an arrow, bolt or siege shot hits
  one of your units, you see the shooter for a few seconds, even in the fog
  (stealthed units excepted). It works both ways.

### Damage Formula

`finalDamage = max(1, baseDamage − armor) + bonusVsTags`

- **Base damage** from the unit's damage component; **armor** is the target's
  defense for that kind of attack (melee / ranged / siege / magic), subtracted
  flat.
- **Bonus vs tags** — hard counters (e.g. Spearman vs Cavalry) add flat damage
  after armor; see [docs/Design/Combat_Pacing.md](docs/Design/Combat_Pacing.md).
- **Height modifier:** ±4% per unit of elevation difference, capped at ±20%.
- **Minimum damage 1** — every hit takes at least 1 HP.
- Every unit's numbers are on its SO; read them in `tools/calculator/TechTree.html`.
- Spell buffs (e.g., **Fortitude**) and debuffs (e.g., burning ground) multiply outgoing or reduce incoming.

### Melee

Engages at ~1.5 unit range. Melee chases targets that flee — always for a
target you ordered; for a target it picked itself only on Aggressive (and
attack-move / patrol), as far as the 30 m leash allows, then it returns to
its post and will not re-engage for a moment. A Standard unit lets a
fleeing attacker go.

**Flanking.** A melee blow that lands on a unit's side or back deals extra
damage (the multiplier is `flankDamageMultiplier` on
`MeleeCombatSystem.asset`). It works for everyone, the AI and the
curse included. Units turn to face what they fight and where they walk, so the
way to land it is to hit a unit that is already locked in front of someone
else, or one that is running away. Buildings have no sides and cannot be
flanked; arrows and spells never flank. See
[docs/Design/Combat_Pacing.md](docs/Design/Combat_Pacing.md) § Flanking.

### Ranged

Bow units have **no minimum range** (only siege engines keep a dead zone):

- **Inside range:** stops, aims (AimTime), fires.
- **Outside range:** chases until the target is in range — only for an ordered target, or on Aggressive / attack-move; a Defensive or Hold archer lets it go.
- Range never exceeds the unit's line of sight, and rises Archer → Crossbowman → Longbowman.

Projectiles travel at 30 units/sec (arrows) or 55 (siege bolts) and apply
damage on hit.

### Special Combat Mechanics

- **Healing** — Litharchs restore HP to allies in heal range. (Litharchs have **no attack** unless **Warrior Priests** is researched at the Temple of Ridan, per [Age_0.md](docs/Design/Age_0.md).)
- **Cleanse** — every Litharch's aimed spell: pick a point in reach and the Litharch plants a **Cleansing Ward** there. The ward clears the cursed ground in a 15 m wide circle at once, then **pulses every two seconds**, each pulse pushing the curse back a little farther (you see a ring and hear a burst with every pulse) until the circle reaches its full size. It stands until it is destroyed — and **the curse goes for wards first**, so defend it. A team keeps at most six wards standing, 15 m apart; a cast past that is refused and costs no cooldown. The Litharch is free as soon as the ward lands ([Territory_Claims.md §6.9.7](docs/Design/Territory_Claims.md)).
- **Cursed ground rots buildings** — a finished building standing on cursed ground loses HP every second, takes more damage from every hit and works at half speed (training, research, extraction). Cleanse the ground or lose the building ([Territory_Claims.md §6.9.9](docs/Design/Territory_Claims.md)).
- **A blocked claim shows what blocks it** — while your soldiers are taking a territory and the meter will not move because its owner's Fortress or node buildings lock it (or because the territory has cursed ground in it), those structures are revealed to you through the fog and marked with a diamond (an arrow on the screen edge when off screen), for as long as the block lasts. When it is the curse that blocks you, you also see **all the cursed ground in that territory** through the fog, so you know exactly what to cleanse, plus its curse nodes. Your team-mates see them too ([Territory_Claims.md §3.1](docs/Design/Territory_Claims.md)).
- **A Litharch serves one sect** (0.0.102). With a Litharch selected, its ability bar offers one **Serve <sect>** row for each sect you have adopted. Choosing is for that Litharch's life: it gains that sect's ward and can never plant another's, so train a second Litharch for a second kind of ward. No research is needed any more.
  - **Healing Ward** (Renewal) - slowly heals allied units around it.
  - **Celestar Lookout** (Antiquity) - now and then reveals enemy units in the territories that border the one it stands in.
  - **Bounty Ward** (Prosperity) - an allied unit that dies inside its circle pays its owner back part of its price.
  - **Repair Ward** (Fortitude) - slowly repairs allied buildings around it.
  Every ward is a small one-cell building placed like a building within the Litharch's reach; it stands until destroyed and one blow breaks it. A team may keep only a few of each kind standing, and not close together.
- **Battle Tower garrison** (Alanthor; called the Watch Tower until 2026-11-18) — up to 4 foot units inside a Battle Tower; each adds one target to its volley. Units ordered in from afar walk to the tower and go in on arrival; inside they leave the selection, and an **n/max** badge over the tower shows how many are in it. If the tower is destroyed they are put out alive around it.
- **Spell Buffs** — Temporary status effects from sect spells (damage, cooldown, invulnerability).
- **Mind Control** — Flips a unit's allegiance for a duration, then returns it.
- **Summons** — Spawned units expire on timer or when the summoner dies.
- **Burning Ground** — Damage-over-time zones; persistent until destroyed.
- **Shield Bars** — Some units carry shield HP that absorbs damage and regenerates out of combat.
- **Iconoclast aura** — Strips `NodeUntargetable` from veilstone nodes in a 12u radius, allowing other Feraldis units to damage them. The Iconoclast itself does not attack.

### Death

Dying units play a 2-second death animation; buildings collapse for 2
seconds. The death system cleans up dangling target references so no unit
shoots a corpse.

---

## 5. Victory Conditions

There are **three paths to victory**, plus the threat of being eliminated.

### Path 1 — Last Faction Standing

A faction is **eliminated** when it has **no Fortress, no military building
and no Worker**, or when it has held **no territory** for a short grace period
(docs/Design/Territory_Claims.md § 7). Everything an eliminated faction still
owns is destroyed. If only one player faction (or team) remains, it wins.

- If you are eliminated → **DEFEAT** screen.
- If you alone remain → **VICTORY** screen.

### Path 2 — Node Victory (Culture-Specific)

Each culture has its own win path against the The Border:

| Culture | Condition |
|---|---|
| **Alanthor** | All Veilstone Main Nodes must be **Cleansed by Alanthor** and held for **5 minutes**. |
| **Runai** | All Veilstone Main Nodes must be **Converted by Runai** and held for **5 minutes**. |
| **Feraldis** | **Destroy all** Veilstone Main Nodes — instant win, no hold time. |

When the condition is met the **Node Victory** banner fires and the match
ends.

### Path 3 — Surrender

The **End Game** button lets you concede the match (recorded as a defeat).

### After the Match — the Game Review

The victory / defeat screen has a **Game Review** button that opens the
post-game report: a **Standings** table (Score with its Units / Buildings /
Stockpile parts, K/D, kills, deaths, territories, Fortresses, techs) with the
score over time, **Charts** of every faction's banks, army, population,
buildings and territories over the match (click a faction in the legend to
hide or show it), and a **Map** that replays the whole match from above —
territories by owner, the cursed ground spreading and receding, buildings,
units and deaths — with Play / Pause, five
speeds, a timeline scrubber, mouse-wheel zoom and drag to pan. **Close**
returns to the victory screen; **Main Menu** leaves. Every match is recorded
for it automatically (docs/Design/Muster_Rolls_PostGame.md).

### Leaving a Match — Resign

The pause menu (**Esc**) has no quit. To leave a match you **Resign**: your
faction is out for good (its units and buildings fall, the others play on),
the defeat screen appears with **Game Review** and **Return to Main Menu**,
and the desktop is reached from the main menu's **Quit**. So every match you
leave has a review: match → post-game → main menu → desktop. In multiplayer
a resignation is an order like any other — the other players see your
faction fall. Where there is nothing to resign from (watching a replay,
observing, a sandbox or scenario) the entry reads **Leave Match** and opens
the review of what you watched, or the main menu when there is none.

### Saving, Loading and Replays

Single-player skirmishes can be saved and every one is recorded
(docs/Design/Replays_And_Saves.md):

- **Save Game** — pause menu (**Esc**). Saves go to the `Saves` folder next to
  the game.
- **Load Game** — main menu. The **Saved Games** tab resumes a save: every
  unit, building and order comes back exactly where it was and you are back in
  control. The AI picks up from the board as it stands.
- **Replays** — the same screen's **Replays** tab, or **Watch Replay** on the
  end-of-match screen. A replay shows the whole match with full vision; click a
  unit or building to see through that player's eyes. The bar at the top has
  pause (**Space**), four speeds (0.5x, 1x, 2x, 5x), skip ahead, and a timeline
  you can click to jump. The camera moves at its usual pace at every speed.
  It also says whether the replay is still *in sync* with the match that was
  played.
- Saves and replays only open on the game version that made them.
- Scenarios, the sandbox and the tutorial are not recorded and cannot be saved.

### Game Modes Without Victory

Sandbox and Battalion Test have no victory conditions — they exist for
testing and free play.

---

## 6. AI Opponents

Computer-controlled factions run on the **AIBrain** with two axes:

### Personality

The lobby's strategy dropdown (RANDOM / ECONOMIST / BALANCED / TECHNOLOGIST
/ AGGRESSOR / TURTLE / DEFENDER) picks one per AI slot; it is kept for the
whole match. RANDOM gives each colour its fixed personality (Red and Orange
rush, Yellow techs, Green booms, Blue turtles, White is Aggressive) and
rolls one for any other colour. A personality is a row of tuning numbers
(`Assets/Resources/AISettings.asset`) — which strategic plans it leans
toward, how big a standing army it keeps, how much risk it accepts, whether
it raids, how many huts it founds, when it pushes the age-up, how much it
fortifies — never a script.

- **BALANCED** — The reference. Mild lean to massing and teching, raids.
- **AGGRESSOR** (Rush) — The hardest lean in the table: constant pressure
  with cheap units, the least caution, fewest huts, most barracks, ages up
  last, almost no towers or walls.
- **DEFENDER** — Fortifies first, techs second; cautious, no raids, a big
  standing army, many towers and walls.
- **ECONOMIST** — Booms first, techs second; the smallest army, the most
  huts, ages up early, no raids.
- **TECHNOLOGIST** — Techs first; the earliest age-up push, spends its
  veilstone on role units rather than basics, no raids.
- **TURTLE** — Fortifies with a little massing; the most cautious, the
  biggest standing army and the most towers and walls.
- **Aggressive** (RANDOM only — White, or the roll) — Rushes and masses,
  accepts risk, raids, more barracks and fewer huts, ages up late (after
  its first wave), few towers or walls.

### Difficulty

**Easy / Normal / Hard / Expert.** Modeled on Age of Empires IV: difficulty
is pure behavior quality — **no AI tier ever cheats resources or vision**.
Beginner is the gentlest: it builds and defends but never attacks, for learning the game
(skirmish only). Cheating is the one tier that does cheat, and says so: it plays as Expert
with more income, population and stats (skirmish only). Easy plays badly: it researches and levels one thing at a time, sends small armies in
without scouting them and never retreats, and it wastes money on buildings it does not
need. Each tier is a data profile:

| Knob | Easy | Normal | Hard | Expert |
|---|---|---|---|---|
| Think tick (s) | 5.0 | 2.0 | 0.5 | 0.25 |
| Worker target (Age 0 → 1) | 8 → 12 | 12 → 18 | 16 → 24 | 20 → 30 |
| Earliest attack | 10:00 | 7:00 | 5:00 | 4:00 |
| Economy raids | — | ✓ | ✓ | ✓ |
| Counter-composition | — | — | ✓ | ✓ |
| Forward staging before attacks | — | — | ✓ | ✓ |
| Sustained army cap | 10 | 16 | 24 | 32 |

### The Curse, the Wells & the Shardroot

The map's **wells** (Border nodes) are the game's only veilstone source —
each is ringed by a guarded crystal field. Every culture has one **verb**:
**Feraldis destroys** (the well shatters into a lootable shard field),
**Runai pacifies** (a converted well trickles veilstone to its owner),
**Alanthor purifies** (a cleansed well generates veilstone). Every hold
lasts **10 minutes** — but applying your verb to another well **refreshes
all your holds** (stay active or the curse returns). Claimed wells can be
attacked to break the hold; destroyed wells are untouchable until they
respawn. **Hold every well on the map at once and you WIN** — reaching
all-but-one triggers a map-wide warning, so expect company.

The **SHARDROOT** lies hidden on the map. **Only a hero can take it**, and a hero
carrying it is **Ascended**: very hard to kill, cleaving, and hurling crowds of
enemies into the air by itself. Everyone can see the bearer, and the curse and
every rival come for it. If an Ascended hero is killed, **it explodes**, killing
everything nearby on either side, and the Shardroot drops where it fell.

**You can choose instead.** With the bearer selected:

- **Drop** sets the Shardroot on the ground safely. The hero loses its power, and any
  hero may take the artifact. The hero that dropped it must step away before retaking it.
- **Enshrine**, or **right-click your own finished Temple of Ridan**, walks the hero to
  the Temple to stow it there. Your army is empowered and a 10-minute countdown to
  victory starts for everyone to see. It is very expensive: if you cannot pay, the order
  is refused and the notice tells you the price. If the Temple falls, it detonates and
  the Shardroot drops.

### Heroes

Heroes are stronger than any other unit, trained at a building, one of each. They level
from kills, and their level and progress show on a small bar anyone can see. A fallen hero
trains again **at the same level**, for more money and time the higher it stood. **Every
ability below level 10 casts itself** within the hero's line of sight. The **level-10
ability is yours to cast**, on a very long cooldown, and can end the game.

**Where Religion Points come from.** Killing curse units (the bigger, the more), destroying
a curse node, a standing Temple, held monuments and Sanctums, the Tithe - and, since 0.0.101,
**cleansing** and **battle**: a Cleansing Ward or a Cleanse Pulse earns for every patch of
cursed ground it clears, including ground the curse keeps trying to retake, and every enemy
unit you kill earns a little. The curse always pays more than other players' units do.

**Sect units** are far stronger than normal units and cost **1 Religion Point each** on top
of their resources; cancelling one before it spawns refunds the point.

### Scout Vision

A Scout always sees its full line of sight (**40 m**), moving or standing
still. (The old perch-and-bloom vision, which shrank while moving and grew
while standing, was removed on 2026-09-29.)

**Scouting Celestarii (Alanthor, passive since 2026-10-19).** Once researched
at the Fortress, every idle Scout — standing still with no order — now and
then reveals a random patch somewhere on the map for a few seconds, then
waits out a cooldown. Each Scout does this on its own, so a few Scouts
parked at home keep flashing glimpses of the map. There is no button and no
hotkey: it is a passive (shown on the Scout's ability panel). Radius,
duration and cooldown are on the `UseCelestar` ability SO.

### How the AI lays out its base

Buildings may sit flush against each other, for you and for the AI. The AI
prefers a one-cell (2 m) lane and builds flush when its ground is full, but
it never seals its own base: every building keeps a free side, every
production building keeps its unit exit clear, gates and the way out stay
reachable, no open ground is walled off, and no more than a few buildings
stand in one flush row. Mines, veilstone mines and gatherer's huts stand on
their resource node wherever the map put it. An Alanthor AI that has planned
a perimeter wall builds everything inside it.

The AI develops every territory it holds in a fixed order: resource
buildings on its nodes first, then watch towers facing hostile or unclaimed
neighbours, then production buildings (so its armies are trained near the
front), then a Fortress. A spot for that Fortress is kept free from the
moment the territory is taken. See docs/Design/Game_AI.md §5g and §6b.

The AI claims territory under the same rules you do: only territories that
border ground it holds, and only once a worker has walked to the capital site —
you will see a lone worker head out to a neighbouring territory a little
before its capital foundation appears there.

### Observer Mode (AI vs AI)

Toggle **OBSERVER** in the Skirmish match options to spectate an AI-only
match: every slot — including yours — becomes an AI warband with its own
strategy and difficulty dropdowns (at least 2 AI required). As an observer
you have **full map vision**, free camera, and can select any unit or
building to inspect it (the resource bar follows whatever faction you have
selected), but you cannot issue commands. The match runs until one AI
faction remains and ends with a "&lt;faction&gt; WINS" banner.

### Strategic plans (what an AI is doing right now)

Beyond its opening build order, every AI holds a **plan** — a named
intention that decides how it spends, how big an army it wants, and how
much it needs before it will attack. The plan is announced in
`logs/<session>/AI_<colour>.log` as a `PLAN:` line with the reason, so you
can watch a match and know what each faction is up to.

| Plan | What you should see |
|---|---|
| **BOOMING** | Claiming territory twice as often, army kept deliberately thin. A bet that nobody punishes it. |
| **MASSING** | Most income into troops, army target well past its normal cap, and it *waits* — it will not attack until the force is big. |
| **RUSHING** | Same military spending, opposite trade: attacks with half the normal count, constantly. |
| **TECHING** | Advancement takes the lion's share while it races the age-up and the elite tier it unlocks. |
| **FORTIFYING** | Keeps a real standing army but will not go looking for a fight. |

A plan is **committed** for 90–140 seconds, so it lasts long enough to see
and to accomplish something. The one thing that breaks commitment early is
an enemy in the base — no personality gets a vote on that.

**Plans are chosen by reading the board, not just its own state.** An AI
that sees a rival holding more ground than it can defend will switch to
RUSHING to punish the greed; one facing an army twice its size will
FORTIFY; one that is ahead on army will MASS and commit. Personality biases
the choice, so on an even board four AIs will pick four different plans —
and on a decisive one (a deathball on the map, a base under attack) they
will correctly all reach the same conclusion.

The AI reads territory counts (public — they are on the map) and army
sizes (a human would have to scout for this; it is a deliberate difficulty
assist, like the AI knowing where the resource nodes are).

### How the AI plays its personality

There is no scripted opening: from the first second the AI runs an
AoE4-style maintenance brain steered by its personality's numbers and its
current plan. It keeps workers at its worker rule (three plus one per
territory it conquers), grows huts toward its personality's cap, keeps its
standing army at its personality's floor, trains a mixed army toward a
composition that counter-picks what it has scouted of yours, and launches
**missions** — armies that march in formation, stage near the target before
committing, raid your economy with fast parties (if its personality raids),
retreat when locally outmatched, and regroup at home. All of it is
fog-of-war honest: the AI only acts on what its own units have scouted.

---

## 7. Multiplayer

Multiplayer is implemented as **deterministic lockstep**:

- Every client runs the same game logic on the same tick.
- Commands (build, train, attack) are queued through `LockstepManager`,
  broadcast, and executed by all clients in identical order on the same
  tick.
- Random number generation is seeded from the current tick to stay
  synchronized.
- The host acts as tie-breaker; clients send their commands to the host,
  which echoes confirmed ticks.

The lobby (`LobbyUI`, `LobbyManager`) handles player setup, color
selection from the 12-color pool, and game-mode configuration before the
match starts.

---

## 8. Appendices

### A. Quick Reference Card

| Need to… | Do this |
|---|---|
| Get iron | Select a Worker, point at an iron node in ground you hold and click the Mine button that appears over it; it pays straight into your stockpile. Supply spots (Gatherer's Hut / Guild) and veilstone outcroppings (Veilstone Mine) work the same way — these buildings are not in the build palette. Workers only build and repair. |
| Build a wall | Pick the Palisade (every culture in Age 0; Alanthor and Feraldis after) or Stone Wall (Alanthor) and **drag** the line; hubs and sections are laid along it. |
| Build | Select a Worker: two build panels open. The left one is a fixed grid of rows — economy, military, defence (Palisade, **Watch Tower** — a cheap sight-only tower every culture builds — Wall, Battle Tower) and a reserved fourth row. The panel beside it holds the religion buildings: in Age 0 the three age-up landmarks and the Temple; after the age-up one column of sect buildings per culture (Alanthor, Feraldis, Runai), locked until you can build them. |
| Convert a wall section | Select the section: **Gate** (needs 4 clear sections; the gatehouse takes 3) or **Hub**; on a stone wall also **Tower** (3 clear sections), **Mount Ballista** (wall level 2+) or **Mount Trebuchet** (wall level 3) — emplacements are built by workers. |
| Raise the stone wall's level | Select any Wall Hub and research **Battlements**, then **Shielded Ramparts** — every wall you own is re-clad at once. |
| Garrison a Battle Tower (Alanthor) | Right-click it with **foot units** selected: they walk to it and up to **4** go inside on arrival; each one adds a target to the tower's volley. The **n/max** badge over the tower shows who is in it; **Empty** puts them out. A destroyed tower puts its men out alive. |
| Earn supplies without a node (Alanthor) | Build a **Farm** (up to 4, on your own ground, never on a resource node) and right-click it with **Workers** selected: up to **5** go inside, and each one pays supplies every minute — an empty Farm pays nothing. **Its pay is scaled by its crop ring**: the ground around it free of buildings, rough terrain, nodes and other Farms' rings (where two rings overlap, both Farms lose it). While placing, the cursor shows **Yield NN%** for a Farm and **Farm 84% → 71%** for each of your Farms a building would cut into; a Farm's badge shows its field. Farms level L1-L3 (more supplies per Worker). Workers inside still count against population. **Empty** puts them out; a destroyed Farm puts them out alive. |
| Trade at the Market (Alanthor) | Build the **Market** (one per player) and select it. Each resource has a column: **+** buys a lot of it with veilstone, **−** sells a lot for veilstone, and the number under the icon is what a lot costs now (Shift: five lots, Ctrl: twenty). **Every player shares the same prices**: buying pushes a price up, selling pushes it down, and it drifts back over time — so supplies somebody else dumped are cheap for you. A sale pays less than a purchase costs. |
| Man the battlements (Alanthor stone wall) | Right-click any part of your (or an ally's) stone wall with **foot units** selected: they climb at the nearest hub, wall tower or gate on their side and stand on the wall-walk, where you can see, select and move them. Up there they fight whatever is in reach and never chase off: troops on the wall deal +15% damage and have +15% of their armour on top (hover the stats panel to see it), and bowmen also shoot further from the height. Right-click the ground to bring them down. Palisades have no wall-walk. |
| Heal a friendly unit | Right-click it with a Litharch selected. |
| Convert a Veilstone Main Node | Channel **Acolyte** (Runai) on an active node. |
| Destroy a Veilstone Main Node | You need **Iconoclasts** (Feraldis) to bypass node invulnerability. |
| Save a control group | Select your units, press Ctrl+1 through Ctrl+0. |
| Repeat-place buildings | Hold Shift while placing — stay in placement mode. |
| Queue orders | Hold Shift and right-click along the path — targets, sites and ground (up to 15). |

### B. Faction Color Pool

Blue, Red, Green, Yellow, Purple, Orange, Teal, Silver, Pink, Brown,
Black, Maroon. Pool position determines `Faction` enum index (Blue = 0 …
White = 7+).

### C. Hard Caps & Limits

| Stat | Cap |
|---|---|
| Per-resource bank | 100,000 |
| Population | `FactionPopulation.AbsoluteMax` (300) (Runai and Feraldis are auto-set to the cap at age-up — see [docs/Design/Overview.md](docs/Design/Overview.md)) |
| Sects per faction | 6 of 12 |
| Control groups | 10 (digits 1–9, then 0) |
| Hold time for Alanthor / Runai node victory | 5 minutes |

### D. Spell / Ability Targeting

If a sect ability needs a target, clicking its Spell Panel button enters
**targeting mode** — the cursor changes, the next valid right-click
executes the spell. Esc cancels.

### E. Planning Mode (Z)

Press **Z** to enter Planning Mode. Queue moves, attacks, and other
commands visually without committing them. Press Z again or Enter to
execute the entire plan at once; Esc cancels.

---

*This manual reflects the source code in `Assets/Scripts/` on branch
`test/all-fixes-rolled-up`. Numbers, costs, and timings pulled from
`Core/Settings/`, `Economy/`, and the entity definitions in
`Entities/Units/` and `Entities/Buildings/` may diverge from the design
truth in [docs/Design/](docs/Design/) — when in doubt about gameplay
intent, the Design folder wins.*
