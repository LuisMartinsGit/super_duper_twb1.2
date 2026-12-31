# The Waning Border — Player Manual

A real-time strategy game of territory, the curse, and the cultures that rise
against it.

> **For game-design content** (resources, buildings, units, techs, factions,
> sects, ages), see **[docs/Design/](docs/Design/Overview.md)** — the canonical
> truth source — and for numbers the SO assets or the calculator
> `tools/calculator/TechTree.html`. This manual covers what a **player** sees and
> does: controls, interface, the rules of play, victory, AI opponents and
> multiplayer. It states rules, not balance numbers; where a number appears it
> names the asset that holds it.

---

## Table of Contents

1. [Overview](#1-overview)
2. [Starting a Match](#2-starting-a-match)
3. [Controls & Interface](#3-controls--interface)
4. [Economy & Territory](#4-economy--territory)
5. [Combat](#5-combat)
6. [The Curse, Religion & Heroes](#6-the-curse-religion--heroes)
7. [Victory & Defeat](#7-victory--defeat)
8. [AI Opponents](#8-ai-opponents)
9. [Multiplayer](#9-multiplayer)
10. [Appendices](#10-appendices)

---

## 1. Overview

You lead a people on a map partly held by **the curse**. You start in a
neutral **Age 0** with a Shelter, a few Workers and a small band of Spearmen.
Building a culture's **landmark** ages you up into that culture: the Shelter
becomes the **Fortress**, every Age 0 unit turns into the culture's own unit
with the same numbers, and every building gets its first level free.

- **Alanthor** (landmark: the Vault of Almiérra)
- **Feraldis** (Fiendstone Keep)
- **Runai** (Thessara's Crossing)

**Nobody gathers.** Your income is the ground you hold: each territory's
resource nodes pay you, and more with an extractor built on them. Ground is
taken by **standing soldiers on it**, and lost the same way. The curse holds
its own ground, spreads cursed earth, sends waves, and hunts whoever carries
the **Shardroot**, the one artifact on the map.

You win by being the last side standing, or by holding a **timed victory** to
its end: the Shardroot enshrined in your Temple, or every Sanctum held
([§7](#7-victory--defeat)).

Design references: [Overview.md](docs/Design/Overview.md),
[Age_0.md](docs/Design/Age_0.md), [Age_1_Alanthor.md](docs/Design/Age_1_Alanthor.md),
[Territory_Claims.md](docs/Design/Territory_Claims.md),
[Curse_And_Shardroot.md](docs/Design/Curse_And_Shardroot.md).

---

## 2. Starting a Match

### Game Modes

| Mode | Description |
|---|---|
| **Skirmish** | Free-for-all or teams against AI and / or human players. The main mode. |
| **Tutorial** | Scripted missions on their own small maps ([Tutorial_Missions.md](docs/Design/Tutorial_Missions.md)). |
| **Scenario** | Pre-built test maps. Hidden in the alpha build. |
| **Sandbox** | Free building and testing, no victory conditions. |
| **Observer** | A skirmish option: every slot is an AI and you watch ([§8](#observer-mode-ai-vs-ai)). |

The alpha build also hides Campaign on the main menu
([Alpha_Build.md](docs/Design/Alpha_Build.md)).

### Starting Conditions

Every faction starts the same way:

- **Resources:** the starting supplies and iron set by the lobby's **Starting
  resources** option (no veilstone, no religion points).
- **Age:** 0 — no culture yet.
- **Capital:** one **Shelter**, which becomes the **Fortress** at age-up.
- **Army:** **5 Spearmen, 1 Scout and 3 Workers**. Age 0 is the melee age;
  the bow arrives with the Alanthor Archery Range.
- **Ground:** your start territory only. Claiming outward opens at age-up.

The lobby also sets the map, colours and start positions
([Lobby_Setup.md](docs/Design/Lobby_Setup.md)), teams
([Teams.md](docs/Design/Teams.md)), fog of war, the starting age and culture,
and the AI's personality and difficulty.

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
> The very edge of the screen always scrolls, also where a panel lies over it.

### Keyboard Hotkeys

These are the defaults. **Settings > Keys** rebinds most of them; Esc, the control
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
| **Skill buttons** (the dock's middle tray; at most three a unit) | Every kind of unit you have selected stands over its own skills and abilities (Charge, Parry, Choreographed Volleys, War Horn, ...). A dark dial sweeps over one that recharges, and it burns gold while it runs. **The small switch under a skill is its automatic use**, on by default: click the switch, or right-click the skill, to turn it off or on. **Left-click** a cast skill to use it now. Click a unit's coin to read that kind on the left; click it again to let go. |
| **B** | Cycle through idle Workers and center the camera. The **Idle** button at the left end of the dock, under the housing count, does the same and shows how many stand idle. |
| **Z** | Enter / exit Planning Mode (queue commands visually, execute on confirm). |
| **R** | Show / hide the religion menu (from Age 1, once a Temple of Ridan stands). |
| **F1–F6** | Cast the first power of that sect row in the power column; **Shift + F1–F6** the second, **Ctrl + F1–F6** the third. |
| **Delete** | Cancel the selected plan or construction site (full refund), demolish the selected building, or kill the selected units. |
| **Esc** | Cascading: close menu → exit mode → clear selection → open menu. |
| **L** | Select your Litharch nearest the middle of the view (the camera goes to it if it is off screen). Rebindable. |
| **M** | Select all your military units, anywhere on the map: every unit that can attack, except Workers and Litharchs. Rebindable. |
| **1–0** | Recall control group (ten groups: 1 to 9, then 0). |
| **1–0 (double-tap)** | Recall **and** center camera. |
| **Ctrl + 1–0** | Save selection as control group. |
| **Shift + 1–0** | Add selection to control group. |

**The thing under the cursor is drawn lighter** — a unit or a building — so you
see what a click will land on. A building is clicked by its footprint, the
rectangle its selection outline draws.

### Right-Click — Context-Sensitive

Right-click does whatever makes sense for the target:

| Target | Result |
|---|---|
| Ground | Move (in formation: units hold their shape en route — melee front, ranged back — at the slowest member's speed, slows included, with a +40% catch-up boost for stragglers; workers and far-away outliers path independently). The rear ranks keep formation right up to their own slots after the front has arrived. On an attack-move a unit that steps out of rank to fight falls back in once its fight is over. Formations hold their shape in multiplayer too. |
| Your own / allied Shielded Wall (level 3; any piece, foot units) | Go up onto its wall-walk at the spot nearest the click — by the lift in the hub, tower, emplacement or gate that is nearest on their way. Walls of level 1 and 2 cannot be walked on. |
| Your own Battle Tower (foot units) | Garrison: they walk there and go inside on arrival (up to 4). |
| Your own finished Farm (Workers, Alanthor) | Put them to work: they walk there and go inside on arrival (up to 5); each one inside pays supplies every minute. A damaged Farm is repaired instead. |
| Overpass bridge deck | Send the selection OVER the bridge — any unit type; they climb a ramp, cross the deck, and descend the far side. Units not ordered onto the deck simply walk UNDER the span. |
| Your own Trading Post, Mine or Sanctuary, with caravans selected | Drive there from now on. The Crossing: choose your own roads again. |
| Enemy unit / building | Attack. |
| Friendly damaged building | Repair (with workers). |
| Friendly under-construction building | Resume building (with workers). |
| Friendly unit (Litharch selected) | Heal. |
| Friendly unit, units selected and no Litharch among them | Ignored: the click goes through your own and allied units to the enemy behind them (attack) or the ground (move), so a friendly body in a melee never takes an attack click. |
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
| **Religion Menu** | Right edge | Where you stand (**R**): how far the next point is, how many sects share it, and for every sect its five steps, what comes next and in how many points. The button on a row is the one thing to do now: build, rebuild, recruit or revive. **Buy a point** trades resources for one; **Adopt a sect** opens the choice of a sect. Locked in Age 0: the tab stands dimmed reading "Age 1" until you age up; from Age 1 it opens once a Temple of Ridan is finished. |
| **Match Clock** | Top-center | Match time (sim time). While a **timed victory** runs — **Sanctum dominion** (one side holds every Sanctum) or **Shardroot ascension** (a Temple enshrines the Shardroot) — its countdown sits beside the clock for every player and spectator: "Your dominion: 07:32" in green when your side is winning, "Blue — Shardroot ascension 07:32" in red when you stand to lose. Two countdowns sit either side of the clock. A warning notice comes at the start, every 2.5 minutes of time left, at 1:00 and 0:30, and when the countdown is broken. |
| **Scores** | Top-right | Every player and their score. They step aside for the religion menu. |
| **The dock: who is selected** | Bottom-left, beside the stores | To be read, nothing to press: portrait (the light running round it is the next blow, or a building's work), name, how many of how many, health, attack, range, speed, sight and the four armours. Green is better than what the unit is trained with, red worse. |
| **The dock: middle tray** | Beside it | What the selection does of its own. **Units:** their skills. **A building:** what it is making, in a column (a click takes the last one out and gives its price back; the skull below demolishes the building), beside a 4 x 4 grid: units it trains (or its own commands) on the top row, research below, the building's level-up in the bottom-right cell; a page button at the start of the bottom row when there is more. **Workers:** the build menu. |
| **The dock: right tray** | Beside it | What every unit can be told: **orders** (attack-move, patrol, stop, delete), **formation** and **stance**, with their keys. The one that is on is lit and named; "mixed" means the units do not agree, and each hint counts them. **Workers:** the landmarks, and later the Temple's and the sects' buildings. **The Vault:** its four bars. |
| **Power column** | Left edge | One row per adopted sect: its powers with their cooldown time in large type, flashing twice when ready. Click a power, or use **F1–F6** (Shift / Ctrl for the second and third). While you aim the Sect of Renewal's **Revive**, green on the ground and on the minimap shows where your dead of the whole match lie: the lighter, the more. |
| **Minimap** | Bottom-right | Terrain, fog of war, ally / enemy markers; click to pan. The three ping buttons stand in its ring. |

**The interface wears your side's look**: hide and scratched stone in Age 0, your
culture's own metalwork from your age-up on. Every button stays where it was. The thin
line in the edge of every panel is your colour
([UI_Skins.md](docs/Design/UI_Skins.md)). **Settings > Interface size** makes it larger or
smaller.


### World Overlays

- **Formation Preview** — Green chevrons mark each unit's destination slot and facing.
- **Rally Point Display** — Blue marker plus a path line from the source building.
- **Floating Health Bars** — In the owner's colour, as long as the health that is left; a cyan part is a shield. Under a building's bar a white one shows what it is making. **Settings** says whose are always shown.
- **Floating Income** — a `+N` readout rises over a building each time it pays you.
- **Formation Drag Preview** — Right-drag on the ground instead of clicking: a ghost marker per unit shows where each will stand, and an arrow shows the facing, before you release to commit.
- **Movement Lines** — A selected unit's order is drawn as a line to its destination (yellow move, red attack, green build / repair / heal), with its queued steps chained on. A formation draws **one** line for the whole army, from its centre to its destination; a unit that leaves the ranks (to fight, or because it was too far away to join) draws its own.

### Day, Night and Weather

A day lasts fifteen minutes, and every map has its own chances of a clear, cloudy, overcast or
rainy sky (snow on Broken Oath). It is a look and nothing more: at night or in rain nobody sees
less far, walks slower or shoots worse. **Settings** can switch off **Mist** and **Weather effects**
if they cost your computer too much ([Sky_And_Weather.md](docs/Design/Sky_And_Weather.md)).

### Building Placement

When you queue a building it follows the cursor as a ghost:

- **Green** = valid placement; **Red** = blocked. Clicking a red ghost tells you
  **why** — not your territory, held by another player or the curse, this
  territory already has a capital, not adjacent, worker too far, no worker
  selected, unsuitable ground, something already built there, or the building's
  own rule (a free node, blood, a forest).
- **You build only on ground you own.** Territory is taken by standing soldiers on it, not by placing a building (see [§4 Territory](#territory)). Each player has **one Fortress, ever**: the Shelter you start with, which becomes the Fortress at age-up.
- **Resource nodes take their extractor from a button over the node, not from the build menu.** Select a Worker and point at a free node: a six-sided button appears over it. On a supply node it raises the Gatherer's Hut (Alanthor: Guild, Runai: Trading Post, Feraldis: Work Camp), on iron a Mine, on veilstone a Veilstone Mine (Runai: Sanctuary). Each node takes exactly one extractor and nothing else can be built on it.
- **Rubble is rebuilt from a button over it.** A fallen Fortress, Temple or landmark leaves rubble; select Workers and use the button that appears over it (not the build palette). It costs part of the building's price.
- **Mouse Wheel** rotates non-wall buildings in 15° steps.
- **Wall hubs** snap to a friendly hub of the same kind within about 4.2 m, or onto a friendly wall section within 3 m (see Walls above); they are not grid-snapped.
- **Shift + Click** to place keeps you in placement mode — drop several in a row. Each one is **added to the selected workers' build queue**; a plain click (no Shift) replaces the queue instead.
- **A planned building belongs to the worker queued to build it.** Giving that worker any other order (move, attack, stop, patrol, repair, a plain-click build…) drops its queue and **cancels and refunds** every plan in it no other worker still holds; if the worker dies, the same happens. Sites that already broke ground stay. See [docs/Design/Planned_Buildings.md §6](docs/Design/Planned_Buildings.md).
- **Right-click or Esc** to leave placement mode.

---

## 4. Economy & Territory

### Income

- **Workers only build and repair.** Once a job is done they move on by
  themselves to unfinished buildings in their sight. **B**, or the **Idle**
  button under your housing, finds the next idle Worker.
- **Income is credited straight to your bank** by the ground you hold: every
  held resource node pays a trickle, an extractor on it pays its own rate, and
  the Fortress pays its own income. Hover a resource in the bottom-left panel
  for where every part of it comes from.
- **Nodes are finite.** Each shows a bar with what is left. A spent node
  collapses together with its extractor, except a **Mine**, which stays
  standing as *Depleted* and keeps paying a small share, and a **Gatherer's
  Hut**, which stays standing but pays nothing. A notice warns you when a node
  runs low.
- **Supplies, iron and veilstone** are the three resources; **religion
  points** are the fourth ([§6](#religion)).

### Building

- **Orders create plans.** A building you place is paid for at once and shows as
  a **white plan** only you can see; it does nothing and blocks no one. It
  becomes a real construction site when a Worker breaks ground. **Delete**
  cancels a plan or site for a full refund. A plan belongs to the Worker
  queued to build it: giving that Worker another order, or losing it, cancels
  and refunds the plans no other Worker holds ([Planned_Buildings.md](docs/Design/Planned_Buildings.md)).
- **Building levels belong to the faction.** Finishing a level-up on one
  building levels every building of that type you own, and new ones are built
  at that level. Only one level-up per building type runs at a time.
- **Houses** raise your population cap.
- **The Watch Tower** (every culture, every age) is a cheap tower that only
  sees. The **Battle Tower** (Alanthor) shoots. Alanthor can upgrade a Watch
  Tower into a Battle Tower in territory they own, for the difference in price:
  select it and press the button at the bottom right.

### The Runai's caravans

A Runai's Trading Posts and Mines pay it as an Alanthor's Guild and Mine do. **The
rest of its income drives on the road.** Thessara's Crossing keeps a fleet of
**caravans**, free: slow, tough carts that go back and forth between the Crossing
and your Trading Posts, Mines and Sanctuaries, and pay you every time they arrive.

- **The longer the road, the more a trip pays**, and the more it pays by the
  minute, up to about 300 m. Longer roads are also easier to cut off.
- **You choose the cargo**: supplies, iron or veilstone. Select a caravan and press
  one of the three, or use the plus and minus of the three columns at Thessara's
  Crossing. It counts from the next loading. The cargo shows on the cart.
- **You may choose the road**: with caravans selected, right-click a Trading Post, a
  Mine or a Sanctuary. Right-click the Crossing and they look for their own again.
- **Every caravan has its own soldiers.** They go for enemy soldiers who come close,
  follow whoever attacked them a little way, and come back. The fallen are replaced
  at the Crossing.
- **The Call** makes those soldiers yours for a minute. On a caravan's panel it takes
  that caravan's own; on a hero, those of every caravan in the hero's territory and
  the ones around it, and they appear at the hero. The caravans drive on alone
  meanwhile. **Return to Wagons** ends it early.
- **A lost caravan** comes back free after a minute, and whoever destroyed it keeps
  half of what it carried.
- More caravans, bigger loads, faster wheels and more soldiers are researched at
  Thessara's Crossing. If it falls, the caravans use your Fortress until it stands
  again.

Rules in full: [Age_1_Runai.md § 3](docs/Design/Age_1_Runai.md).

### Alanthor buildings with their own rules

- **Farm** — right-click it with Workers to put them to work inside; each one
  pays supplies, and an empty Farm pays nothing. Its yield depends on its
  **crop ring**, the free ground around it (the cursor shows **Yield NN%**
  while placing). A Farm that is not full slowly gains a Worker of its own.
  **Empty** puts them out; a destroyed Farm puts them out alive. The Farm cap
  is on `Farm.asset`.
- **Market** — one per player. Buy or sell supplies and iron **for
  veilstone**, a lot at a time (Shift: five lots, Ctrl: twenty). **Every
  player shares the same prices**: buying pushes a price up, selling pushes it
  down, and prices drift back over time. A sale pays less than a purchase
  costs.
- **Vault of Almiérra** — the Alanthor landmark. Each bar stores **iron or
  veilstone**, whichever is paid in first; only the last bar also takes
  supplies. A bar is cut into **five parts**, and every part you fill pays you a
  fifth of the bar's income of that resource, every minute.
- **Stone Wall** — replaces the Palisade for Alanthor; its level is raised by
  research at any Wall Hub (**Battlements**, then **Shielded Ramparts**),
  re-cladding every wall you own.

### Territory

- **Soldiers take ground.** Each territory has an ownership meter, filled by
  your military units standing in it (weighted by population). When hostile
  soldiers share it, the stronger side (allies counted together) pushes the
  meter by the difference.
- **Claims open at age-up**, and only into territory that borders ground
  connected to your Fortress.
- **Buildings hold ground**, and a Fortress or a building on a resource node
  **locks** it. When your claim is blocked, the buildings blocking it are shown
  to you through the fog.
- **Held ground stays yours** after your soldiers leave. It only slips away
  while the curse holds two or more of its nodes.
- **Lose a territory and everything you built in it collapses.**
- **Territory types** decide what nodes a territory has: start, normal, extra
  iron, extra veilstone, empty, cursed veilstone-rich, iron-rich, and
  **Sanctums** ([§7](#7-victory--defeat)).
- **Field Intelligence** (Fortress research) marks every hostile soldier,
  building and Worker in each territory your soldiers stand in, on explored
  ground — the end of the hunt for a hidden last base.

Rules in full: [Territory_Claims.md](docs/Design/Territory_Claims.md),
[Veilstone_Economy.md](docs/Design/Veilstone_Economy.md).

---

## 5. Combat

> Full unit stats, costs, and roles live in the unit SOs and the calculator
> `tools/calculator/TechTree.html`. This section covers the rules you will see
> in play.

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
- **Emplaced engines** (Ballista / Cannon emplacements) are fixed
  mounts: they always shoot whatever comes into range and never move. An engine
  can be destroyed while its tower stands: select the tower and press **Replace
  Equipment** for a new one.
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
- **Workers do not fight, except the Runai's after Desert Trials**
  (Fortress research): those have a sling. Right-click an enemy and they shoot
  it. With nothing to build they also shoot whatever comes within their reach, but
  they never run after it and never leave their work for it.
- **Shooting gives a shooter away.** When an arrow, bolt or siege shot hits
  one of your units, you see the shooter for a few seconds, even in the fog
  (stealthed units excepted). It works both ways.


### Damage Formula

`finalDamage = max(1, baseDamage − armor) + bonusVsTags`

- **Base damage** from the unit; **armor** is the target's defense for that
  kind of attack (melee / ranged / siege / magic), subtracted flat.
- **Bonus vs tags** — hard counters (e.g. Spearman vs Cavalry) add flat damage
  after armor; see [docs/Design/Combat_Pacing.md](docs/Design/Combat_Pacing.md).
- **Height advantage** scales damage with the difference in elevation, capped
  both ways. Troops on a wall-walk get the wall bonus instead.
- **Minimum damage 1** — every hit takes at least 1 HP.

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
- **Outside range:** chases until the target is in range — only for an ordered target, or on Aggressive / attack-move; a Standard or Defensive archer lets it go.
- Range never exceeds the unit's line of sight, and rises Archer → Crossbowman → Longbowman.

Projectiles fly at each unit's own projectile speed (on its SO) and apply
damage on hit.


### Skills

Many units have **skills** of their own, unlocked by research (each archery
unit has two: Archer — Double Shot and Arrow Shower; Crossbowman — Pavise and
Charged Shot; Longbowman — Deploy Stakes and Choreographed Volleys). They are
buttons in the dock's middle tray, with a dial while they recharge. **The small
switch under a skill** means the units use it by themselves (the default); click it,
or right-click the skill, to turn that off or on per unit type. **Left-click** uses
the skill now. One cast puts every
unit it reaches on the same cooldown.

- **Full Gallop** (cavalry) lasts a few seconds and ends after a few tramples.
  **Spearmen cannot be trampled**: a galloping rider that reaches one stops
  at once and takes a heavy blow back.
- **Deploy Stakes** plants real stakes on the ground that hurt whoever runs
  into them — the faster the victim, the more.
- **Arrow Shower gives a second's warning.** A blue circle fills on the ground;
  the arrows fall when it is full. Whoever has left it by then is not hit.

**Skills are neon blue.** Whatever a soldier or an engine does beyond its normal
attack shows as light of that colour, your enemy's skills as well as your own: a
wall of tiles in front of a charge, a ball of hexagons round a man who is ready to
parry, shining arrows with a trail for a skilled shot. Normal attacks have no such
light.

### Buildings, Walls and Siege

- **The Siege Yard builds three engines.** The **Battering Ram** attacks buildings
  only. The **Catapult** lobs its stones in an arc, with a wide blast for enemies who
  stand together. The **Cannon** needs a Siege Yard of level 3; it reaches farthest,
  and its flat, fast shots are for walls and buildings. The light in an engine shows
  how far it has reloaded. Neither the Catapult nor the Cannon can hit anything close
  with its ordinary shot. Each engine has two
  skills, researched at the Yard and used by themselves. Ram: **Siege Screens** (less
  damage from ranged attacks while it stands still) and **Iron-Shod Ram** (it rolls up
  faster and its first blow hits twice as hard). Catapult: **Ranging Shot** (double
  damage) and **Incendiary Shot** (burning ground, which burns your own soldiers too).
  Cannon: **Shrapnel**, a cone of splinters into a formation that came close, and **Rapid
  Fire**, a warning everybody can see and then a few shots in quick succession.
- **A loaded Cannon shoots at once** at a target in the narrow cone before its muzzle, and
  turns to a target beside it first. It reloads once after each shot, also while it drives or
  when you give it another target: move it between two shots if you like. Raised barrel: loaded.
- **Only siege damages walls.** Ordering anything else onto a wall piece does
  nothing ("Only siege can damage walls").
- **Melee soldiers throw torches** at other buildings from a short distance,
  and their torches land in full on the **Fortress** too. Plain arrows barely
  scratch it; with **Fire Arrows** researched, Archers and Longbowmen hit
  buildings as siege does.
- **Shooting buildings** (Shelter / Fortress, towers, wall towers) fire by
  themselves; select one and right-click an enemy to direct its fire.
- **Battle Tower garrison** (Alanthor) — up to 4 foot units inside; each adds
  one target to its volley. An **n/max** badge shows who is in it; **Empty**
  puts them out; a destroyed tower puts them out alive.
- **Wall-walks** (Alanthor's Shielded Wall, level 3) — right-click any part of your
  or an ally's wall with foot units: they go up by the lift in the nearest hub,
  tower or gate and stand on the wall-walk, fighting what is in reach with a damage and
  armour bonus (bowmen also shoot further). Right-click the ground to bring
  them down. Where a section has fallen, anyone can climb the rubble, the enemy
  too. Palisades and walls of level 1 and 2 have no wall-walk.
- **Cursed ground rots buildings** ([§6](#the-curse)).

### What you see of the enemy

- **Other players' buildings show as you last saw them**: nothing appears,
  changes or disappears without direct vision, on screen or on the minimap.
  Your own and allied buildings are always live
  ([Last_Seen_Buildings.md](docs/Design/Last_Seen_Buildings.md)).
- **The alarm horn sounds only on an enemy weapon hit.** Buildings decaying on
  cursed ground make no sound ([Alert_Sounds.md](docs/Design/Alert_Sounds.md)).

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

**Balloons (Runai).** Every Runai Scout can **Send a Balloon**: press the skill
and click where it should fly. It goes that way in a straight line, over walls,
cliffs and water, sees whatever it passes, and is gone at the edge of the map.
The click only gives the direction, so it may lie in the dark. Once **Scouting
Balloons** is researched at the Fortress, a Scout on its way also leaves a balloon
behind every few seconds, which hangs there and keeps watch for a while. **Ranged
units, ballistas and buildings that shoot can bring a balloon down**; melee units
cannot reach it. A building goes for it last, when nobody else is in reach, or at
once when you tell it to: select the building and right-click the balloon
([Age_1_Runai.md § 6.7](docs/Design/Age_1_Runai.md)).

### Death

Dying units play a short death animation; buildings collapse. The death
system cleans up dangling target references so no unit shoots a corpse.

---

## 6. The Curse, Religion & Heroes

### The Curse

The curse is a hostile force on every map, not a player. It holds its own
territories, builds **curse nodes** on resource nodes, and spreads **cursed
ground** around them. It claims ground at double weight while its units
stand on it, sends **waves**, and hunts only the Shardroot's bearer
([Curse_And_Shardroot.md](docs/Design/Curse_And_Shardroot.md),
[Territory_Claims.md](docs/Design/Territory_Claims.md)).

- **A curse node is the resource node it grew on, turned to purple crystal**,
  with a glowing heart over it and a beam of light above that. Destroy it and the
  resource node stands there again.
- **Its creatures are crystal, and stronger together.** They break out of the
  ground and cannot strike until they are out. What to know of each:
  - **Crystallings** (small and fast, two scythes) are linked by threads of light
    when they stand close: each hits harder, and a blow on one is shared. Hit many
    at once, or catch one that has strayed.
  - **Veilstingers** (one long lance on thin legs) outrange every archer and break
    easily. Several close together fill a star above their heads, and its shot leaps
    through up to ten of your units. Send your men in apart from each other, or
    bring engines, which reach farther. With every one you kill the shot is weaker.
  - **The Godsplinter** (a great beetle with a horn) goes for buildings, from afar
    and by ramming. Once badly wounded, with a building near, it opens its wings,
    hangs in the air for a second and flies into it: that is enough for a House.
    Kill it while it hangs there, or get out of the lane of light on the ground.
- **Cursed ground rots buildings** — a finished building on it loses HP every
  second, takes more damage from every hit and works more slowly (training,
  research, extraction). Wards are exempt.
- **Cleanse** — every Litharch's aimed spell plants a **Cleansing Ward** at a
  point in reach. The ward clears the cursed ground in a circle at once, then
  **pulses** every few seconds, each pulse pushing the curse back further
  until the circle reaches its full size, with the fifth or sixth pulse. It
  stands until destroyed — and
  **the curse goes for wards first**, so defend it. A team keeps only a few
  wards standing, spaced apart; a cast past that is refused and costs no
  cooldown.
- **Cursed ground fades by itself** from the edge inside territory an
  Alanthor faction owns, never inside a living curse node's circle.
- **A blocked claim shows what blocks it** — when the curse blocks your claim
  you also see all the cursed ground in that territory through the fog, and its
  curse nodes, so you know what to cleanse.

### Religion

- **The Temple of Ridan** is an Age 0 building; the Litharch trains there and
  it heals units near it. From Age 1 it opens the **religion menu** (**R**).
- **Adopting a sect** is free, instant and final, and needs a standing Temple
  and a free slot (six).
- **Sects progress by themselves.** Every religion point you **earn** is
  shared equally between your adopted sects that are not yet complete, and
  each one unlocks its powers, levels and hero as it climbs. Points are not
  spent on progress; your balance is spent on sect units, heroes and the
  Temple's trades. One sect climbs at full speed, three at a third.
- **Where points come from:** killing curse units (the bigger, the more;
  the last hit is paid), destroying a curse node, clearing cursed ground with a
  Cleansing Ward or a Cleanse Pulse, killing other players' units (less than
  curse units), a standing Temple, held monuments and Sanctums, damage dealt by
  sect units, and **Buy a point** in the religion menu (the Tithe).
- **Powers** are cast from the **power column** on the left edge or with
  **F1–F6** (Shift / Ctrl for the second and third power).
- **A Litharch serves one sect for life.** With a Litharch selected, the
  skills tray offers one **Serve &lt;sect&gt;** button per adopted sect. The
  choice is permanent: it gains that sect's ward and can never plant
  another's.
  - **Healing Ward** (Renewal) — slowly heals allied units around it.
  - **Celestar Lookout** (Antiquity) — now and then reveals enemy units in the
    territories that border the one it stands in.
  - **Bounty Ward** (Prosperity) — an allied unit that dies inside it pays its
    owner back part of its price.
  - **Repair Ward** (Fortitude) — slowly repairs allied buildings around it.
  - **War Drum** (War) — allied units around it attack faster.
  - **Ember Ward** (Ash) — enemy units around it slowly lose health.
  - **Rust Ward** (Ruin) — enemy buildings around it cannot be repaired.
  - **Grudge Ward** (Wrath) — an enemy unit that kills one of yours near it is
    hurt.
- **Sect units** are far stronger than normal units and cost a religion point
  each on top of their resources; cancelling one before it spawns refunds the
  point.
- **Litharchs** have no attack unless **Warrior Priests** is researched at the
  Temple of Ridan.

Rules: [Religion.md](docs/Design/Religion.md),
[Religion_Menu.md](docs/Design/Religion_Menu.md), [Sects.md](docs/Design/Sects.md).

### Monuments

One conquerable **monument** stands in each starting curse territory and pays
religion points while you hold it. Its holder may pay to **explore its ruins**,
once per player per monument, for one random blessing. One hidden monument
reveals the Shardroot's hiding place to whoever explores it
([Monuments_And_Petriarchy.md](docs/Design/Monuments_And_Petriarchy.md)).

### The Shardroot

The **Shardroot** lies hidden on the map from the start and is public only
once picked up. **Only a hero can take it**, and a hero carrying it is
**Ascended**: very hard to kill, cleaving, and hurling crowds of enemies into
the air by itself. Everyone can see the bearer, and the curse and every rival
come for it. If an Ascended hero is killed, **it explodes**, killing
everything nearby on either side, and the Shardroot drops where it fell.

With the bearer selected:

- **Drop** sets the Shardroot on the ground safely. The hero loses its power,
  and any hero may take the artifact. The hero that dropped it must step away
  before retaking it.
- **Enshrine**, or **right-click your own finished Temple of Ridan**, walks
  the hero to the Temple to stow it there. Your army is empowered and a
  countdown to victory starts for everyone to see. It is very expensive: if you
  cannot pay, the order is refused and the notice tells you the price. If the
  Temple falls, it detonates and the Shardroot drops.

### Heroes

Heroes are stronger than any other unit, trained at a building, one of each.
They level from kills, and their level and progress show on a small bar anyone
can see; each level adds health and damage. A fallen hero trains again **at
the same level**, for more money and time the higher it stood. **Every ability
below level 10 casts itself** within the hero's line of sight, except the Runai
heroes' **The Call** ([§4](#the-runais-caravans)), which is yours to press. The **level-10
ability is yours to cast**, on a very long cooldown, and can end the game
([Heroes.md](docs/Design/Heroes.md)).

---

## 7. Victory & Defeat

### Last Side Standing

The last player — or team — standing wins. The curse cannot win; if the last
players fall together the match is a draw.

**Keystones.** Your **Fortress**, **Temple of Ridan**, **landmark** and every
**sect building** are your keystones — one of each, ever. Once you have had a
Fortress, you are **eliminated the moment the last of them falls**. A fallen
keystone leaves **rubble**, the only place it can be built again: select
Workers and use the button over it. Rebuilding costs part of its price and is
possible while another keystone still stands
([Territory_Claims.md §7](docs/Design/Territory_Claims.md)).

A faction that never had a Fortress falls by the older rules instead: no
Fortress, military building or Worker left, or no territory held for a while.
Everything an eliminated faction still owns is destroyed.

### Timed Victories

Two victories run on a public countdown, shown beside the match clock for
every player and spectator, with warning notices along the way:

- **Shardroot ascension** — keep the Shardroot enshrined in your Temple until
  its countdown ends ([§6](#the-shardroot)).
- **Sanctum dominion** — hold **every Sanctum** on the map at once (on a map
  with three or more, all but one is enough) until the countdown ends. Losing
  one cancels it; taking them back starts it over. Each held Sanctum also pays
  religion points.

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

### The Field Guide

The pause menu (**Esc**) opens the **Field Guide**: the rules of the game in short
pages, from the controls to the ways to win, with the keys as you have set them,
every sect, and the tech tree of the version you play. It is there in every match,
in the tutorials and while you watch a replay.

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


---

## 8. AI Opponents

Computer-controlled factions have two settings: **personality** and
**difficulty**.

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

**Beginner / Easy / Normal / Hard / Expert / Cheating.** Difficulty is
behaviour quality — **no tier below Cheating gets extra resources or
vision**.

- **Beginner** builds and defends but never attacks — for learning the game
  (skirmish only).
- **Easy** plays badly: it researches and levels one thing at a time, sends
  armies in without scouting and never retreats, builds fewer extractors, and
  wastes money on buildings it does not need.
- **Normal** and **Hard** close the gap step by step: faster thinking, fresher
  scouting, earlier attacks, armies that move together and retreat.
- **Expert** plays its best: it thinks fastest, attacks earliest, chases every
  victory path at once and picks its targets.
- **Cheating** plays as Expert with more income, population and stats, and
  says so (skirmish only).

Each tier is a data profile:
`Assets/GameSystems/AI/AISimpleDifficulty/Profiles/{Easy,Normal,Hard,Expert}.asset`.
The AI follows the same rules you do: it claims ground with soldiers, builds
only on ground it holds, and has one Fortress.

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

## 9. Multiplayer

Multiplayer is **deterministic lockstep**: every client runs the same
simulation on the same tick. Orders travel as commands, are relayed by the
host, and are executed by every client in the same order on the same tick
(`LockstepManager`). Single-player skirmishes run through the same machinery
with no network, which is what makes saves and replays exact.

Players find each other on the local network or connect directly from the
**Multiplayer** menu. The lobby sets colours (a 12-colour pool, taken colours
locked out), start positions, teams and match options. Both players need the
same game version.

**Teams** share line of sight, cannot damage each other, and receive each
other's heals and buffs (which never stack); the last team standing wins
([Teams.md](docs/Design/Teams.md)). **Pings** beside the minimap mark a spot
for your team.

---

## 10. Appendices

### A. Quick Reference Card

| Need to… | Do this |
|---|---|
| Get income | Hold territory and build on its nodes: select a Worker, pick **Mine**, and click a node — the node decides whether a Gatherer's Hut, Mine or Veilstone Mine rises. |
| Take ground | Stand soldiers in a territory that borders your Fortress-connected ground (from Age 1). |
| Age up | Build your culture's landmark (Alanthor: the Vault of Almiérra) from the Worker's build palette. |
| Build a wall | Pick the Palisade (Age 0) or Stone Wall (Alanthor) and **drag** the line; hubs and sections are laid along it. |
| Convert a wall section | Select the section: **Gate** or **Hub**; on a stone wall also **Tower**, **Mount Ballista** (wall level 2+) or **Mount Cannon** (wall level 3). |
| Garrison a Battle Tower | Right-click it with foot units selected. |
| Man the battlements | Right-click your Shielded Wall (wall level 3) with foot units selected. |
| Put Workers in a Farm | Right-click it with Workers selected. |
| Heal a friendly unit | Right-click it with a Litharch selected. |
| Push back the curse | Cast a Litharch's Cleanse to plant a Cleansing Ward. |
| Rebuild a keystone | Select Workers and use the button over its rubble. |
| Save a control group | Select units, press Ctrl+1 through Ctrl+0. |
| Repeat-place buildings | Hold Shift while placing. |
| Queue orders | Hold Shift and right-click (up to 15). |
| Cancel / refund a plan | Select it and press **Delete**. |

### B. Faction Color Pool

Blue, Red, Green, Yellow, Purple, Orange, Teal, Silver, Pink, Brown,
Black, Maroon.

### C. Hard Caps & Limits

| Stat | Cap |
|---|---|
| Population | `FactionPopulation.AbsoluteMax` |
| Sects per faction | 6 adopted |
| Fortresses per player | 1, ever |
| Control groups | 10 (digits 1–9, then 0) |
| Queued orders per unit | 15 |

### D. Spell / Ability Targeting

An aimed power or ability enters **targeting mode** when you pick it: the
cursor shows its reach and area, and the next valid click casts it. Esc or
right-click cancels.

### E. Planning Mode (Z)

Press **Z** to enter Planning Mode. Queue moves, attacks, and other
commands visually without committing them. Press Z again or Enter to
execute the entire plan at once; Esc cancels.

---

*Rules here follow [docs/Design/](docs/Design/Overview.md); when this manual
and the Design folder disagree, the Design folder wins. Numbers live in the
SO assets.*
