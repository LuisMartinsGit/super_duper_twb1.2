# The Curse & the Shardroot — Canonical Design

> **2026-11-05:** the Shardroot no longer descends on a religion-point counter. It descends in front of a randomly chosen monument when that monument's ruins are explored, once per match: [Monuments_And_Petriarchy.md](Monuments_And_Petriarchy.md) §3.

> **2026-09-29 — WELLS, VERBS AND WELL-DOMINATION VICTORY ARE REMOVED.**
> [Territory_Claims.md](Territory_Claims.md) is canon for curse territory,
> curse nodes, the Shardroot's source and who the curse hunts; elimination is
> the only victory. Still in force from this file: the hostile-ground effects
> (§2.5b, now on cursed ground — Territory_Claims.md §6.9), the army cadence and growth
> (§2.13 rules 1-3) and the Shardroot carry / store / detonate rules (§3.1,
> with Fortress in place of Hall). Rites, the Backlash (§2.9), the Waking and
> the Wrath are gone.

**This document COMPLETELY REPLACES the previous curse/Border design and
the Glow economy** (design decisions 2026-07-10/11). Where any other
document — including
[Complete.md § 1.11 The Glow economy](Complete.md#111-the-glow-economy),
the Age 1 culture docs' Glow references, or prior Border behavior
descriptions — disagrees with this file, **this file wins**. The code
(`Systems/Border/`, Glow costs in tech data) is aligned progressively;
see § Implementation phases.

**2026-07-11 revision — the curse is a FORCE, not a faction:** its combat
layer is removed and the crust becomes an **absolute wall**. See
**§2.5**, which supersedes the "spawns/guards/waves", "crust never blocks
pathing", and "dangerous, not lethal" behaviour described below.

**2026-08-31 revision — the curse is TERRITORIAL
([Regions.md §3](Regions.md) is the truth source for this layer):**

- **Wells are the PURE NODES.** They are indestructible-by-raze (verbs
  only), they are the verb-victory objectives and the Shardroot host —
  unchanged — and the territory a well stands in is **curse-owned from
  the first tick**. Maps may author any N. ~~Veilmarch authors exactly
  ONE pure node, in its centre territory.~~ **Superseded by §2.1
  (2026-09-24, "N = 1 is a bug"):** every well is a pure node, Veilmarch
  authors five (The Scar + the four far corners), and the Shardroot host is
  one of them, chosen from the seed (§3).
- **The curse expands like a player**: every conquest interval it takes
  one random ADJACENT territory that has **no Hall** and **at least one
  veilstone node** — instantly, whole territories at a time. A conquered
  territory gets a **destroyable anchor** (the small node); killing the
  anchor reverts the ground to Natural at once. Only pure nodes are
  beyond destruction.
- **Curse-held veilstone territories field WAVES** on the
  BorderSettings schedule, marching on the nearest player holdings. The
  curse has NO other player system — no economy, no tech, no brain: it
  takes ground and it spawns armies, nothing else.
- **There are no influence maps** (Regions.md §3b). §2.6 below ("how
  each culture engages the curse" via influence suppression) is
  superseded at the mechanic level: suppression now reads TERRITORY
  ownership, not a simulated field, and all territory visuals are
  event-driven. Implementation: `CurseTerritorySystem` at
  `TechTree/Border/`.

## 1. Vision

The Curse is the map's **third player, its veilstone economy, and its
alternative victory condition**. The map starts with **N Wells**. Each
culture has one **verb** it can apply to a well — Feraldis *destroys*,
Runai *pacifies*, Alanthor *purifies* — and **applying your verb to all
N wells simultaneously wins the match**. Buried in one well is the
**Shardroot**, a One-Ring-style artifact of power (BFME2 reference)
discovered through normal verb play.

Three perception rules (hard requirements):

- The curse is **collective pressure**, never a private nuisance — the
  well count is a shared, legible clock every player reads.
- The curse is never **purposeless** (no AoE-wolf): every well is income,
  a victory objective, and a Shardroot candidate at once.
- No match can be played without weighing **curse × culture × map**:
  your culture choice IS your verb.

## 2. Wells

### 2.1 Setup & Age 0

**Default: N = 4, one well per map corner (2026-08-11).** Wells spawn at
the four corners of the playable bounds (12% inset, slid toward the map
centre until the ground fits) — the curse presses in from the edges and
every spawn reads its nearest corner as "its" well. The old
always-centre-of-map well is gone: it sat in everyone's lap and nobody's
territory. Scene `BorderNodeMarker`s are the per-map on/off lever for the
Border faction; by default their positions are unused
(`BorderNodeBootstrap.SpawnCornerNodes`).

**Per-map override: the map may author its own well set (2026-08-12).**
Ticking `BorderNodeMarker.AuthoredPosition` on one marker hands the whole
well list to that map — one well per ticked marker, where it stands, and
**N is whatever the map placed** (`BorderNodeBootstrap.SpawnAuthoredNodes`;
un-ticked markers are then ignored, because a half-authored well set would
be a silent balance change). Corner wells are the right default and a poor
fit whenever the well layout *is* the map:

**N = 1 IS A BUG, NOT A LAYOUT (2026-09-24).** Domination is "all N wells
at once", so a map with a single well ends the moment anyone finishes their
first verb on it — no defending N−1 holds, no match point, no climax, and
the "holds all but ONE well" broadcast cannot fire because it self-disables
below N = 2. **Every shipping map authors at least TWO wells**, and the
audit belongs in the map's own validator.

**A well is never inside an opening.** The corner-well default at a 12 %
inset put one 31 m from every start on Sundered Crown — each player woke
up with a well, and its 22 m of haze, in their own base. A well should be
ground you march to: the shipping maps sit between 70 m (a 192 m duel map)
and 250 m (a 1024 m field) from the nearest start.

| Map | Wells | Where, and why |
|---|---|---|
| Hollow Table (1v1) | **N = 2**, north and south | The middle stays OPEN — it is the map's veilsteel table and the thing the duel is actually about. The two wells flank it on the axis perpendicular to the players, so each is exactly as far from Blue as from Red |
| Sundered Crown (4P) | **N = 4**, one per map edge | Homes are on the diagonals, so an edge well sits midway between two neighbours and is contested by both from the first minute. The Crown at the centre carries no curse |
| Sundered Reach (3P) | **N = 4**, spread wide | 704 m of ground: no player can cover two of them without giving up a third |
| Twin Spans (3v3) | **N = 4**, one per bridgehead | The map is about its two crossings; corner wells would put every objective as far from the river as the map allows |
| Veilmarch (8P) | **N = 5**, The Scar + the four far corners | The dead centre is the curse's own territory and keeps its well; the other four are the map's extremes, so domination means holding the middle AND all four corners |

Nothing downstream needs a special case: `NodeVictorySystem` scores well
domination against the **live node count**, so any N works.
> **REVERTED (2026-08-03, playtest):** mining the Veil directly is
> retired — the reforming crust stranded diggers, output was a trickle,
> and crust spawns killed them. **Veilstone now comes from discrete
> crystal deposits** placed near every base and scattered across the map
> (curse-independent, iron-style gathering, credited straight to the
> bank — `VeilstoneMiningSystem`). The Veil itself is **influence only**:
> a spreading ground texture with no physical crust — it never blocks
> pathing, never harms units, and cannot be dug
> (`VeilCrustConstants.CrustPhysical = false`). The original
> mine-the-sheet design below is kept for reference.
>
> **AMENDED same day (§2.5b):** the influence-only Veil regained teeth —
> walkable **hostile ground** (exposure + travel cost), and veilstone
> deposits are no longer curse-independent: they **precipitate from the
> Veil itself** (blight-pocket residue, recede-residue, frontier
> eruptions). See §2.5b for the current model. Pre-culture players
sneak-mine the crust under harassment threat: early interaction is
guaranteed but survivable. Verbs unlock at age-up with the culture
choice. Wells themselves **look like giant veilstone formations** (the
same gem-cluster mesh the crust uses, at landmark scale) — the well is
an eruption of the very material you mine, and the Shardroot hides
inside one of them.

### 2.2 The well state machine

A well is always in exactly one state:

| State | Applied by | While active | Ends |
|---|---|---|---|
| **Wild** | — (default) | Spreads blight, matures (**no spawns/guards** — §2.5) | When a verb lands |
| **Destroyed** | Feraldis (army kills it) | Well is GONE; its crust **COLLAPSES violently (~25 s, 2026-08-04)**. **The death pays no veilstone (2026-09-11):** no loot ring, and the collapsing crust precipitates nothing — killing a blight source is never a mining act; untouchable by anyone | Respawns Wild after the hold timer — and every regrowth is harder than the last (escalation) |
| **Pacified** | Runai (Acolyte ritual + **Tether** structure) | Veilstone trickle to the owner; no spreading | Reverts Wild on expiry, or when the Tether is razed |
| **Purified** | Alanthor (Scholar ritual → **Sanctified Font**) | Veilstone generation + influence projection (build space) + sect-power discounts nearby | Reverts Wild on expiry, or when the Font is razed |

**Hold timer & tempo rule:** every non-Wild state lasts **10 minutes**
(TBD). Applying your verb to *any* well **refreshes all of that player's
existing holds to full**. Activity is map control; ten minutes of
inactivity and the curse returns everywhere at once.

**Break matrix (confirmed):**

- A **Destroyed** well cannot be interacted with by anyone until it
  respawns. Ritual cultures cannot contest a Feraldis sweep directly —
  only militarily (intercept the army, defend living wells).
- **Feraldis can destroy any living well**, including Pacified and
  Purified ones (razing the Tether/Font is part of the assault).
- **Rituals never overwrite rituals**: Runai/Alanthor can claim only
  Wild wells; breaking a rival ritual means razing its structure
  (reverting the well to Wild), then claiming it.
- Holds are **per-player**, not per-culture (mirrors race each other).

### 2.3 THE VEIL — the curse as a continuous sheet (book canon)

The curse is not the nodes: it is **the world slowly turning to
veilstone**. A map-wide **saturation field** (the Veil) makes it terrain:

- **Wells are eruption points inside the sheet.** Matches start with
  established crust around every well (*the world is already sick*);
  Active wells feed the field and the crust **creeps outward
  cell-by-cell** — a fully neglected map is overrun in ~20–30 minutes.
- **Verbs starve the sheet.** Crust whose nearest well is not Active
  **decays** — the front visibly recedes; a Purified Font additionally
  holds a **sanctified circle** clear. The state of the war against the
  curse is readable terrain: purple ground IS the scoreboard.
- **Mineable — and the curse's visible BODY**: the sheet is **ONE
  continuous crystalline mesh**, not scattered rocks: a faceted veilstone
  crust (with sparse crystal spikes) that procedurally **grows where the
  field advances and recedes where it drains**. It is an **infinite
  veilstone source dug DIRECTLY, Astroneer-style (2D)**: right-click the
  crust and the worker walks to the **closest crusted vertex** of the
  field grid and picks at it — every swing banks veilstone AND drains the
  field under the pick, so **the mesh visibly recedes exactly where that
  villager is digging**; when the vertex breaks through, the digger
  auto-advances to the next crusted vertex nearby, eating the front
  edge-inward. **Hardness scales with proximity to the wells**: the far
  frontier is soft and fast to break, crust near a well is dense and slow
  — digging close pays more in time and danger. There are no veilstone
  deposit entities anywhere; ~~the crust never blocks pathing~~
  (**superseded — the crust is now an absolute impassable wall, §2.5**);
  ground paint is a muted corrupted-soil underlay beneath the crust. A destroyed
  well's crust decays only slowly — an undefended loot window (Feraldis'
  burst income) until the well respawns.
- **Dangerous, not lethal** [**SUPERSEDED by §2.5** — crust is now an
  impassable wall with telegraphed catch-death; the reduced-speed/stat
  debuff no longer applies because units can't stand on crust at all]:
  ~~units on crust suffer reduced speed and combat stats~~.
  Crust is **unbuildable**, and iron deposits under deep veil are
  **swallowed** (unusable until the ground is reclaimed). **Curse nodes
  never attack (2026-08-11)** — no well turret, no turret sub-nodes; the
  curse's teeth are its ground, its creatures, and the Backlash. Border
  *creatures* guarding a well ignore harvesters outside close range
  (guard, don't hunt) so sneak-mining stays survivable.

The Well→Fissure→Maw maturity ladder is superseded by the Veil (the
sheet IS the maturity); the guard-not-hunt rule, budget caps and
telegraphed waves keep the curse dangerous exactly in proportion to the
map's collective neglect.

### 2.4 Victory by domination

**A player wins when all N wells are simultaneously in their verb-state.**
Well states are public; approaching match point is visible to everyone,
and the leader must defend N−1 holds while taking the last well — the
designed set-piece climax (and, in FFA, the natural dogpile trigger).

### 2.5 The curse is a FORCE, not a faction (2026-07-11 revision)

Latest decision. The curse's **combat layer is removed** — it is pure
environmental pressure, not a third army. This **supersedes** the "spawns
/ guards / telegraphed waves" behaviour in §2.2–2.3, the "crust never
blocks pathing" and "dangerous, not lethal / no DoT" lines in §2.3, and
the curse-unit / well-army / ritual-defence content in the code
(`Crystalling` / `Veilstinger` / `Godsplinter`, `BorderSettings` army
tiers, wave + ritual-defence spawners). Wells become **neutral
objectives**; the conflict is **player vs player** on ground the curse
keeps eating. It keeps the challenge while letting players focus on each
other.

- **Absolute wall.** Crusted cells (the crystal field) are **impassable** —
  units cannot enter or path through the curse. It is a spreading wall
  that severs supply lines and isolates expansions. (The crystals are a
  physical barrier; it made no sense for units to weave between them.)
- **Mining is the only way through.** Digging an edge cell clears it
  (**1 veilstone per cell dug through**, §2.3) and *opens* it — so mining
  a corridor is how you tunnel to a cut-off ally, flank a rival, or
  reconnect severed territory. **Economy and mobility are the same act.**
- **Catch-death, always telegraphed.** The **tendril heartbeat** is the
  warning: the front sits dormant for minutes (safe to work beside), then
  bursts. Cells about to be crusted flash a ~1 s tell; a unit still there
  when the crust solidifies takes **rapid lethal damage (~2 s)** — time to
  react, fatal if ignored. **Workers auto-flee** the advancing front.
  The threat is instant but never unwarned.
- **Buildings block the curse** (structures are anchors of order — you can
  wall the curse off with your base). A building the curse *does* engulf
  **corrupts and crumbles over ~15–20 s**, savable by clearing the crust
  around it — never a silent instant loss.

**Faction stances (with the absolute wall):**

- **Alanthor — hold it back.** Purify wells clamp sanctified safe circles;
  walls and buildings stop the crust cold. Carve out order and defend it.
- **Runai — live with it.** Fastest, most efficient diggers; trade lanes
  reroute around new crust automatically, and when the curse **severs** a
  lane they **dig to reconnect** it — their arteries are the pressure
  point. Pacified wells persist as infrastructure.
- **Feraldis — devour it.** They do **not** walk the crust (nobody does):
  they **destroy and loot** it. Fastest, most violent diggers — they punch
  raid-corridors through the wall where enemies expect no threat. Their
  profit is the GROUND a destroyed well frees, not a loot field: since
  2026-09-11 destroying a well pays no veilstone. "Negating the curse" =
  clearing it and building on what it held, never traversing it.

**Pathfinding & AI.** Crust stamps **impassable** into the nav cost field;
armies and caravans **path around it for free** (the flow-field stack
handles dynamic obstacles — no AI code). Isolation is a real, legible
consequence: a sealed unit needs a **worker to dig it out** or dies
(telegraphed). AI is staged so the design ships without heroic AI:

- **AI v1** — treat crust as impassable, path around, and **retarget to a
  reachable objective** when the curse cuts one off (graceful, not dumb).
- **AI v2 (later)** — a directional **"dig toward X"** order to reconnect
  a severed lane or reclaim isolated ground.

### 2.5b The curse as HOSTILE GROUND — the exposure model (2026-08-03 rev.2, CURRENT)

> **2026-10-16 — WHERE it applies:** on **cursed ground** as defined by
> [Territory_Claims.md](Territory_Claims.md) §6.9 — a field that starts as
> each node's circle and creeps, is stained by curse units and spread by
> sacrifices — not within a fixed radius of each node. What the effect DOES
> (below) is unchanged.

**Latest decision — supersedes both extremes tested before it:** the
§2.5 absolute wall (falsified in playtests: the reforming crust stranded
and killed diggers, and worker-spam trivialised the threat) and the
same-morning influence-only revert (no pressure at all — the theme
"players must address the curse to progress" had no mechanical body).
Both poles failed for the same two reasons: the threat was aimed at
**workers in the phase where losing one costs the most**, and the counter
was an **economy check** the richest player wins. The exposure model
redirects the threat at **map control** and the counter at **strategic
actions** (influence, verbs, military), keeping the actor-less
determinism of terrain.

**Retained from §2.5:** no curse faction or army
(`CurseFieldsArmies = false` stays), buildings block spread (rule G),
wells as neutral verb objectives, the influence interaction (§2.6), the
tendril heartbeat, victory by domination.
**Retired:** catch-death, worker ward, worker infection eruptions (may
return as a late-game knob — open item), dig-the-sheet mining, and the
impassable nav stamp.

**Core rules:**

1. **Walkable, hostile.** Crusted cells are passable. The Veil's body is
   the purple-rock ground texture; nothing invisible blocks anything.
2. **Exposure (the DOT).** Units on crust accrue exposure; after a grace
   window it becomes damage-over-time, scaling with saturation depth —
   crossing a thin finger is free, marching an army through deep crust
   is a real toll, camping in it is lethal. Exposure recovers off-crust.
   The grace window + thin-haze scaling means base-ring haze essentially
   cannot kill a worker — early neglect costs tempo, not corpses.
3. **Travel cost.** Crusted cells stamp a **finite, saturation-scaled**
   cost into the nav field (not impassable): pathing automatically
   prefers clean ground and cuts through only when it is worth the
   exposure. Deep crust is a soft wall; the map's topology degrades as
   the curse spreads.
4. **Stat debuff** on crust stays (speed/att/def, depth-scaled).
5. **Buildings.** Spread still stops at structures; a completed building
   standing in DEEP crust (engulfed by later growth) slowly **crumbles**
   — loud, slow, savable by reclaiming the ground. Local backstop for
   total neglect; no global punisher.
6. **Escalation.** The tendril heartbeat's dormant windows shorten over
   match time — the same curse that was a nuisance in Age 0 is a
   dominant terrain force by the late game.
7. **Hearth & Ward (Age 0 securing).** Age 0 projects no influence, so:
   every **Hall radiates a small fixed suppression circle** (the curse
   cannot grow there and decays there — same effect as influence,
   veil-only, no territory claim), and a cheap **Ward** building
   (suppression-only, small radius) lets Age 0 players extend that
   protection deliberately. *(Ward = planned follow-up; hearth ships
   first.)* At age-up, culture influence supersedes both.
8. **Mining corruption (the Age 0 curse — 2026-08-03 rev.3).** *(Replaces
   the pre-placed near-spawn blight pockets of rev.2 — playtest: a pocket
   at the base ring was deleted in seconds by the starting army.)* The
   curse invades **through the economy itself**: mining out a veilstone
   node has a **15 % chance** (`CorruptionChance`) of waking the curse in
   it — the node transforms into a **resistant curse node** (Sporeling,
   deliberately tough — a real military investment to kill, not a
   starting-army snack) that immediately spreads haze over the whole
   patch, **invalidating it** (exposure taxes any further mining there).
   Your choices: kill it (collapse reclaims the patch — **no residue
   payout since 2026-09-11**), starve it under hearth/ward/influence
   suppression (slower), or abandon
   the patch and find a safer one. **Nodes on suppressed ground never
   corrupt at all** (2026-08-03): the universal curse-immunity rule
   (§2.6 — "the curse can never expand into your influence") applies to
   corruption too, and the Age 0 hearth counts. Mining from secured
   ground is guaranteed safe; corruption only strikes frontier mining —
   pushing influence/wards over a patch is how you tame it. Every player mines, so everyone
   rolls the same dice: pressure stays symmetric and attributable.
   Authored `BlightPocketMarker`s remain available to map designers; the
   procedural near-spawn placement is gone. **Starting armies lose the
   Catapult** (it trivialised every early curse anchor).

**Blood and the curse (2026-08-03 rev.3):**

- **Blood inside influence fades** (tended ground is cleaned); **blood
  outside influence is ETERNAL** — the stain stays until something uses
  it. Old battlefields in the wilds are permanent marks on the map.
- **Blood + curse = spawner.** Where an eternal pool soaks CURSED
  ground, the curse quickens: the site births crystal creatures — size
  and tier scale with the pool (small → Crystalling, large →
  Veilstinger, massive → Godsplinter) — and the birth **consumes the
  pool**. Waves are a **mix**, never a monotier burst: always mostly
  Crystallings, Veilstingers only from sizeable pools, and **at most ONE
  Godsplinter per wave, only where a large battle occurred** (2026-08-04
  tuning: a first wave of 6 Godsplinters was a table-flip). Single unit
  deaths leave **small local puddles** (tight splat, visible from one
  death) rather than blobbing into one large pool. Fighting battles in the haze has consequences; leaving your
  dead on cursed ground arms it. This is the creatures' return, but as
  an emergent, player-caused, fully attributable source — never an
  aggro-driven faction.
- **Loop damping (2026-08-03 playtest: exposure deaths fed the spawner
  which killed the responders, which fed the spawner…):** (a) units
  killed **by exposure itself shed no blood** — the curse never farms
  its own spawner; only real combat feeds it; (b) blood-curse births
  are **off for the first 5 minutes** — the opening beat is securing,
  not fighting spawners; (c) **workers auto-flee** toward their Hall at
  ~3 s of exposure, before damage starts; (d) **auto-assignment never
  targets hazed nodes** — neither the AI's worker allocator nor the
  depletion auto-find will send a worker onto crusted ground (a manual
  player order still can — explicit greed); (e) the AI's dig-the-sheet
  fallback is retired with the wall model (it marched workers into the
  crust).

**The veilstone economy — the Veil precipitates veilstone:**

Veilstone deposits are ordinary iron-style outcropping nodes, but they
only exist where the curse touched ground:

| Tier | Source | Risk |
|---|---|---|
| **Recede residue** | A crusted cell reclaimed by suppression or a verb leaves occasional small nodes on clean ground. **Never from a kill (2026-09-11):** crust collapsing under a destroyed well or a broken pocket pays nothing | Safe — behind your own front |
| **Frontier eruptions** | The advancing front occasionally erupts nodes in the haze, richer with depth | Opt-in exposure tax (greed tier) |
| **Held wells** | Pacified / Cleansed trickle income | Top of the ladder — verb game |

> **Retired 2026-09-11 — killing a blight source spawns no veilstone.** The
> *corruption residue* tier (5 x 40 nodes scattered when a pocket's anchor
> died) and the *well loot field* (8 x 50 nodes burst around a dead well, plus
> the dense residue its collapsing crust used to precipitate) are gone. A kill
> reclaims ground; it does not mine it. Veilstone still comes only from the
> curse — through the ground you reclaim, the front you dare, and the wells you
> hold.

Throughput is capped by node count and spacing, not worker count —
worker spam buys nothing. Curse-independent free deposits (the morning's
stopgap) are **removed**; a player who never engages the curse has no
veilstone income, by design.

**Influence is the war (2026-08-04):** suppression is now CONTESTED — a
cell is curse-immune only while the player's influence there is at/over
the threshold AND at least as strong as the curse's own influence at
that cell. Curse influence gains a **very small per-minute growth**
(`CurseInfluenceGrowthPerMinute`), so a thin influence rim that was
"just enough" in minute 10 is overrun by minute 30 — weak patches fall,
anchored cores hold. Building influence-heavy structures (watch towers
above all) over your resources is THE way to defeat the curse; the AI
biases its tower placement toward unprotected resource clusters for the
same reason.

**Fairness contract (multiplayer):** every pressure source is anchored
(wells, pockets, sporelings) at authored, symmetric positions; every
punishment lands on the neglecting player's own ground; there is no
target selection anywhere in the curse. "I addressed it" and "I didn't"
are visibly different positions by age-up.

**The sustain tether (2026-08-04 rev.4 — "the curse still does not
recede"):** an Active feeder (well or sporeling) holds crust only within
its **sustain radius** (`SustainRadiusBase` 55 m, growing to
`SustainRadiusEscalated` 85 m across the escalation ramp). Beyond the
tether, crust starves at the normal decay rate even while the feeder
lives, and tendrils refuse to extend. Kill the feeder and everything it
held collapses violently (`DestroyedDecayPerTick`); if no feeder remains
anywhere, ALL crust collapses — the curse is a territory anchored on its
wells and pockets, never one-way map paint. Corollary: destroying a
well now visibly frees the ground it projected onto.

**Leveling claims ground (2026-08-04):** each applied building upgrade
level widens and strengthens the building's influence deposit (+35%
rate, +15% radius per level). A leveled core visibly pushes the curse
where a fresh one merely holds it — upgrading is a territorial verb.

**One influence rule for every curse node (2026-08-04, "the curse
lingers even if no nodes are near"):** only a node still feeding the
curse — Active and awake — projects curse influence. Cleansed,
Converted, Destroyed, and dormant nodes deposit nothing; their old
purple footprint self-decays with the map (before this, every well kept
depositing forever regardless of state — the lingering bleed). Verb
wells cannot be removed, so while Active their influence rightly never
fades; that is the same rule, not a special one.

**The Holy Scholar (2026-08-04 — the player-facing purify flow):**
Alanthor's well ritualist (`Alanthor_Scholar`, display "Holy Scholar")
trains at the **Temple of Ridan at level 3+** (2026-08-11: gate aligned
to the shipped `minBuildingLevel: 3` — requiring max level 4 pushed the
first ritual past most matches' end) — the flow is: level
the Temple → train the Holy Scholar → send it to a well →
it channels Purification while the node births defenders at it → the
escort screens the channel. The Scholar is a **walking font**: a wide
cleanse circle (26 m vs the hero aura's 12 m) that burns crust AND
drains blood pools, so the escort fights on clean ground. The AI levels
its Temple, trains the Scholar, and escorts it (6 bodyguards since
2026-09-26, was 10 — see [Game_AI.md § 7c](Game_AI.md#7c-alanthor-well-purification)).
Rubble (Destroyed) wells are purifiable — consecrating a broken well
before it rebuilds is the cheapest hold there is.

**AI pursues the curse (2026-08-04):** when the corridor between an AI
army and its target is buried under deep crust, the wave is rerouted
onto the nearest curse anchor it can actually kill instead of suiciding
through the field — a Sporeling for Age 0 / Alanthor / Runai, the
nearest Active well for Feraldis. Killing the anchor collapses its
crust (tether), and the NEXT wave marches clean. The AI also refuses to
place buildings on crusted ground.

**Wells are FERALDIS-ONLY attack targets (2026-08-04 rev.2, supersedes
the "anyone can break a well" break matrix):** Age 0 and Alanthor/Runai
factions can never attack a verb well — not by order (CommandRouter
rejects it, with a notification), not by auto-acquire (wells are
excluded from target acquisition for everyone; even Feraldis breaks
wells only by deliberate order), and in a match with no Feraldis
faction wells are flatly untargetable node-side (towers and auto-fire
included). Their influence therefore persists while Active — removed
only by the verbs. Only the Feraldis culture breaks wells by force.

### 2.6 Influence — how each culture engages the curse

Post-culture, every player projects an **influence field** from culture
**anchors**. The field is the unifying mechanic: it buffs your army,
shelters you from the curse, and acts on the crust — differently per
culture. Mining stays the **universal baseline / fallback** (early game,
and when your engine is disrupted); each culture's engine is stronger.

**Anchors (the influence source, per culture):**

| Culture | Anchor | Grows influence by |
|---|---|---|
| **Alanthor** | **Forts / buildings** | Building outward (more influence → more guild slots) |
| **Runai** | **Traders** (mobile) | Trade-warriors carry influence along the lanes |
| **Feraldis** | **War Totems** (blood totems) | **Placed on a blood pool ≥ min size** (normal build flow, blood-gated placement — the "planted by a military unit" flavor is relaxed per the 2026-08-05 Feraldis pass); **feedable** (the totem drinks nearby blood into permanent **Fervor** — more blood → stronger influence); **non-decaying** (Fervor is permanent); killable. See [Age_1_Feraldis.md](Age_1_Feraldis.md) § Blood, Frenzy & War Totems |

**The field does three things:**

1. **Combat aura** for your military units inside it:
   - **Alanthor** — +defense / +HP.
   - **Feraldis** — **superseded 2026-08-05:** the Feraldis combat buff is keyed to **blood, not influence** — units frenzy on bloodsoaked ground (+attack damage / +attack speed; [Age_1_Feraldis.md](Age_1_Feraldis.md) § Blood, Frenzy & War Totems). Last-stand became the Berserker's unit mechanic. |
   - **Runai** — stealth + move speed.
2. **Curse immunity (universal):** the curse can **never expand into your
   influence**. This is *the* safe-zone mechanic — the same for everyone;
   the curse flows around influence pockets and owns the neutral middle.
3. **Effect on existing crust the field reaches** (per culture — *design
   target*; see the 2026-07-12 note below for what currently ships):
   - **Alanthor** — crust **decays** (slow recede — reclaim; not an instant
     clear, so mining stays faster for urgent passage).
   - **Runai** — crust **decays** (clears their corridors).
   - **Feraldis** — crust **corrupts** → mineable for **bonus veilstone**
     (they *keep* the wall and get rich off it, rather than clearing it).

> **Implemented 2026-07-12 (supersedes the per-culture split above for now).**
> The crust↔influence loop currently ships **culture-agnostic**:
> - **Any player's** influence ≥ `InfluenceThreshold` (0.5) marks a cell
>   curse-immune — the curse can't grow there **and existing crust decays**
>   (`VeilFieldSystem.SampleInfluence` → `VeilSpreadJob`). Feraldis's distinct
>   *corrupt-and-mine* variant is **deferred** to the Feraldis pass; today
>   Feraldis influence decays crust like everyone else.
> - **Curse influence tracks the crust footprint** (not just discs around
>   wells): `VeilFieldSystem.DepositCurseInfluence` feeds
>   `PlayerInfluenceMap.CurseChannel` from crusted cells each pulse, so the
>   curse's influence area grows and recedes with the actual crystal growth.
> - **Neutral corridors** between curse and player influence are **emergent**:
>   the influence map self-decays, so between a receding crust edge (its curse
>   influence fading) and the player's still-warded 0.5 boundary there is a band
>   that reads as neither — the required buffer, no explicit corridor code.

**Consequences (design intent):**

- **Safe zone = your influence footprint.** You are safe only where you
  hold sway; the curse owns everything else and compresses players
  together (the storm).
- **Raze the anchor → the safe zone collapses → the curse reclaims the
  ground.** Killing a fort / trader / totem removes the immunity and the
  crust floods back. **Hurting an opponent and unleashing the curse on
  them are the same action** — the curse is wired into PvP.
- **Clear vs corrupt splits the factions' relationship to the wall:**
  Alanthor & Runai influence **dissolves** the wall around them (decay),
  so they rarely mine for passage and their economies (guilds / trade)
  don't touch the curse. **Feraldis keep the wall and make it rich** —
  they don't clear it, they corrupt and mine it (or **blast it with
  Veilstone Charges**). Feraldis is the **only** culture that earns
  veilstone *from* influence.

**Feraldis specifics (curse-exploiters; economy runs on violence):**

- **Influence source = the blood map** — combat deaths on walkable ground
  build blood pools; totems anchor and are fed by them. A peaceful
  Feraldis is a broke Feraldis.
- **Veilstone boost = aggression, two loops:** (a) mine **corrupted** crust
  (the blood-fed influence edge) for a bonus; (b) **raid / pillage** enemy
  economy buildings & caravans for veilstone (`PillageSystem`).
- **Strategic quirk = Veilstone Charges:** spend veilstone to **instantly
  blast** a corridor through the wall or demolish an enemy structure — the
  violent, instant counterpart to slow mining.
- **Well-killing stays the HARD end-game win** (§2.2 / §2.4), never the economy.

Nothing here puts a unit *on* the crust: fighting, dying, and influence
sources are all on walkable ground; the field only *reaches* onto the
adjacent wall.

### 2.7 Worker infection — the curse's only creatures (implemented 2026-07-12)

The curse is a **force, not a faction**, so it fields no armies (§2.5, F2).
Its *one* source of hostile creatures is **neglect**: a worker left working
the veil edge too long is taken by it.

- **Exposure, not standing on crust.** The crust is impassable — workers can't
  stand on it. Infection reads the **haze** just outside the wall
  (`InfectionNearThreshold` = 30, below `CrustThreshold` = 80) where workers
  actually dig. Exposure (`InfectionState.Progress`, in seconds) climbs while a
  worker is in haze and **recovers while it's clear** — pull a worker out in time
  and it's saved.
- **Eruption at ~2 minutes.** At `InfectionSeconds` (120 s) of cumulative
  exposure the worker is consumed and a **hostile curse creature erupts in its
  place** (`Faction.Border`).
- **Tier scales with the match clock** — the map left to rot spawns worse
  things: **Crystalling** (< 15 min) → **Veilstinger** (< 30 min) →
  **Godsplinter** (late game, the terror).
- **Behaviour.** Eruptions rely on the standard combat targeting (they lurk and
  strike anything non-`Border` within guard range) — a local menace near the
  wall, not a coordinated army. No curse brain is revived.
- **Creatures of a kind link up (2026-12-27).** A lone straggler is a weak
  thing; the threat is that they stay together — which is why waves march in
  formation (below) instead of spilling out one at a time to be picked off.
  See "Links between the curse's creatures" below. (Replaces the Crystallings'
  packs of 2026-09-07.)
- **Waves march in formation (2026-09-07).** A territory wave is issued as one
  formation attack-move — Crystallings in the front rank, Veilstingers behind,
  Godsplinters last, the standard rank layering — and is re-formed toward the
  nearest threat every few seconds: a defending army within reach outranks
  the building it was sent at, so the curse fights what stands in its way
  instead of walking past the defenders to gnaw on a Hall.

This makes working the veil a **risk/reward** you manage, and it is the reason
the Crystalling/Veilstinger/Godsplinter factories survive F2. It is **not**
gated by `CurseFieldsArmies` — it is always on.

**Catch rules (2026-07-12 — supersedes §2.5's "catch-death" for units):**

- **Workers are warded.** The veil never *grows* into cells within
  `WorkerWardRadius` (8 m) of a worker, and enclosure snap-fill never fills a
  pocket a worker stands in — a digger cannot be sealed inside the wall. The
  ward blocks **growth only**: existing haze stays, so infection (above) still
  ticks on a neglected worker. Refreshed from live positions before every CA
  step, including mid-burst substeps.
- **Military units get no ward — the wall takes them.** Any non-worker unit
  standing on a cell that reaches crust (the wall grew over it) is consumed
  **immediately** and erupts as a hostile curse creature — same
  Crystalling → Veilstinger → Godsplinter match-clock ladder as infection.
  Getting caught by a burst doesn't just kill you; it recruits you.

#### Links between the curse's creatures (2026-12-27)

Developer: *"Crystallings get 3% more attack damage for each crystallings within 5m
range. They also divide received damage between themselves. This has a maximum of 5
crystallings connected for a 3% bonus. And damage reduction caps at 50%. Veilstingers -
these can also link up. Linked veilstingers constantly shoot at a single point in space
above them. This point then shoots the combined strength of all veilstingers at a target
for an increased damage (up to 50% more). This damage also chains to up to 10 targets."*

They are one will in many bodies; where the bodies stand close, it runs between them, and
one sees it: threads of light between Crystallings, beams from the Veilstingers' lances to
one point over their heads. Every number is on `BorderSettings.asset`
(`crystallingLink*`, `veilstinger*`).

**Crystallings.** Each is linked to the nearest others within `crystallingLinkRadius`, at
most `crystallingLinkMax` of them.

- Each link adds `crystallingLinkDamage` to what its blows do.
- **A hit is divided.** The linked ones take even parts of it and the one that was struck
  keeps the rest, never less than what `crystallingLinkShare` leaves it. Nothing is lost on
  the way: the swarm as a whole takes the full damage. What changes is that picking off
  one at a time no longer thins it out. A blast that catches many of them at once does,
  and so does catching one that has strayed.
- What was passed on is not passed on again. It can kill, and whoever struck has the kill.

**Veilstingers.** One and the others within `veilstingerLinkRadius` of it form a group, at
most `veilstingerLinkMax` others.

- **While linked they do not shoot at anybody themselves.** All of them shoot at one point
  above the middle of the group without a break. The point fills, and when it is full it
  shoots at one target, and starts again.
- **The shot has the strength of all of them**: everything they have shot at the point since
  it shot last, that is, what all their own darts would have done in that time, and
  `veilstingerLinkDamage` more for every other one in the group, at most
  `veilstingerLinkDamageMax`. So linking never costs them anything, not even against a
  single target.
- **Then it leaps** from whom it hit to the nearest enemy within `veilstingerChainReach` that
  it has not hit yet. A full group's shot hits `veilstingerChainTargets` in all, a smaller
  one's fewer by as much as it is smaller (a pair's three, where six reach ten). Each takes
  the full hit. It leaps to units only; the first target may be a building
  (`veilstingerChainToBuildings` would let it go on to others, but then a group takes a
  village apart, and that is the Godsplinter's work).
- **How often**: every `veilstingerPointSeconds`, whatever the size of the group. More seconds
  make fewer and harder blows, not more damage. With nobody in reach the point stays at
  `veilstingerPointIdle`: whoever comes near sees it fill first.
- **Why it gathers so long**: a point that shot as often as one of them alone was tried. A hit
  like that kills a soldier, so ten fell with every shot, and an army was gone before anybody
  could answer. While it gathers one can do something about it, and what a hit does beyond a
  soldier's health is lost.
- It shoots at what one of them can reach. If the first of the group dies, the next one
  takes its place and the point keeps what it has.
- **What to do about it**: the point can be seen from far off, and it says how long there is
  left. They are frail, and with every one that falls the shot is weaker and reaches fewer.
  The leaps are short: men who stand apart end it.

A Veilstinger that stands alone shoots two darts, at two targets, or both at one. It
stops to shoot, like every shooter.

**What it is worth** (measured 2026-12-28 on open ground, the same fights with and without
links, against Militia and Archers). Crystallings are worth about a tenth more. Veilstingers
are another matter: five or six in a group hold their own against three to four times as many
soldiers as apart, a pair against half as many again. Six of them killed 32 Militia who ran at
them and lost nobody. So the game reckons with it, by one number for each of the two
(`crystallingLinkWorth`, `veilstingerLinkWorth`: how many times as strong one is in a full
group, fewer count for less): an attack wave is only as large as makes it as strong as it is
meant to be ([Territory_Claims.md](Territory_Claims.md) §6.8), and the computer players bring
an army that is large enough ([Game_AI.md](Game_AI.md)). Whoever changes the links' numbers
measures again (`duel` of the Curse Look Probe) and sets these two.

#### The Godsplinter (2026-12-27)

Developer: *"Godsplinter - one long range AOE attack, and another brutal close range
attack. both for buildings. it can still attack 5 different targets with the same
projectile as the veilstinger."*

It is the curse's answer to a base (Combat_Pacing.md: siege class, the only thing it has
that hurts a wall), and it is slow, so there is time to answer it. Its numbers are on
`Godsplinter.asset`; its darts are the Veilstinger's, down to the numbers
(`multishotOf`).

- **The bombardment.** From afar it gathers a ball of light on its back and lobs it at a
  building. It is a lobbed stone (Combat_Pacing.md): it comes down where it was aimed and
  hurts everything there, whoever that is by then.
- **The ram.** At the wall it drives its horn in, and then comes down with its whole weight:
  two blows, on that one building.
- **Both are for buildings only.** It goes for a building in its reach before anything else,
  for a Cleansing Ward before any other, and walks up to it. If it is busy with soldiers it
  still throws and rams at whatever building it can reach.
- **It stands still for both**, turns slowly, and does not strike at what it does not face.
- **The five prisms** on its back shoot meanwhile, while it walks as well, at five different
  targets: soldiers before buildings, the nearest first. With fewer targets the darts go
  round again.
- Against a Fortress it is siege, but no engine (decision 69): the Fortress falls to it as
  slowly as to anything that is not one.

**Its one flight (2026-12-28).** Developer: *"When at 15m from a building, the godsplinter
can fly forward at great speed and smash against a building for huge damage. The godsplinter
dies in the process. Units that stand in the way take heavy damage and are knocked out of the
way (1s stun)."* The numbers are on `BorderSettings.asset` (`godsplinterFlight*`).

- **When.** Once it is wounded, down to `godsplinterFlightBelow` of its health, and a building
  is within `godsplinterFlightRange`. A whole one goes on bombarding and ramming, which costs it
  nothing; one that is going to be brought down anyway spends what is left of it. (At 1 it would
  fly as soon as it is near enough, whole or not.) It goes for the building it is after, or for
  the nearest if that one is too far.
- **How.** It throws its wing cases open, unfolds its wings and hangs in the air for about a
  second, its horn on the building, and a lane of light on the ground shows where it will pass.
  Then it goes, straight and faster than anything else on the field. It is siege, one hit, on one
  building: the first of its enemies' that it meets, so a wall takes it for what stands behind.
  It breaks to pieces there, and that is the end of it.
- **Whoever stands in the way** (`godsplinterFlightWidth` to either side of it) takes
  `godsplinterFlightUnitDamage`, is thrown aside and can do nothing for `godsplinterFlightStun`
  seconds. Each only once. Its own side it lets through; an emplaced engine and an Ascended hero
  take the hit where they stand.
- **What to do about it.** Kill it while it hangs there: it can be struck until the moment it
  goes, and then nothing flies. Or step out of the lane. And do not wound one and leave it
  standing beside a house.
- The kill belongs to whoever hurt it last.

#### They break out of the ground (2026-12-27)

Wherever one of them is made, crystal shoots up and it climbs out from between: a Crystalling
in about a second, a Veilstinger in two, a Godsplinter in almost three (`CurseRisingSystem`,
as long as the motion of it). Until it is out it stays where it is, strikes nobody and feeds
no point. It can be struck. So one sees what is coming, and has that long to answer.

### 2.8 The Waking — well dormancy and the three-phase match (2026-08-07, CURRENT)

**This section governs when the curse exists at all, and supersedes any
earlier reading in which wells spread from match start.**

Wells enter play **dormant**. A dormant well pumps nothing — it is excluded
from the veil field's feeder set outright — so the sheet has no source and
every cell starves at `DecayPerTick`. The map does not creep. A well wakes
**permanently** the instant any ritualist begins a verb channel on it, and
waking is **per-well**, not global.

That produces three phases, each with a different relationship to the curse:

| Phase | Curse present | Who caused it | Player question |
|---|---|---|---|
| **Early** | None. Wells dormant, map still. | Nobody | "Where is the map's value?" |
| **Mid** | Blight pockets only — local, killable, farmable | The players, by mining patches dry (§2.7) | "Is this patch worth the pocket it wakes?" |
| **Late** | Real spread, one well at a time | Whoever reaches for the verb victory | "Which well do I dare touch first?" |

**Why per-well and not a global switch.** Two properties fall out of it that a
global flag cannot give:

- **Order becomes a decision.** Every well you touch arms *that region* for
  the rest of the match. Claiming the well nearest your own base is safe
  progress that pollutes your own ground; claiming the far one first is
  greedier and leaves a woken well you don't control.
- **The curse becomes weaponisable.** Waking the well on a rival's doorstep
  costs them ground whether or not you ever finish the verb there. Starting a
  channel you fully intend to abandon is a legitimate play. This is the first
  mechanic in the design that lets one player point the curse at another.

**Trigger is channel START, not completion.** An attempt that gets interrupted
has still woken the well. There is no safe probe and no take-backs — reaching
for a well is a commitment, and it is legible to everyone the moment it
happens (banner + minimap ping naming the waker).

**Respawns wake nothing.** A well respawned by the extinction system comes back
dormant: nobody has touched it yet.

**Consequence — veilstone supply.** Precipitation only pays out on cells that
just changed state (recede-residue, frontier eruptions), so a still map earns
almost none. In the early phase veilstone comes from the seeded patches alone.
This is deliberate: it is what pushes players to mine patches dry (buying a
farmable pocket) and eventually to wake wells (buying the big supply). The
curse stops being weather and becomes something players switch on for profit.
See §9 for the open balance item this creates.

### 2.7 amendment — corruption is certain, and lands on the last bud (2026-08-07)

The **15 % roll per depletion is retired.** Mining out a veilstone node no
longer rolls dice. Instead:

> The **last live bud of a patch** corrupts with **certainty**. Every other
> node in the patch mines out clean.

Same expected number of pockets per patch — one — with a completely different
feel. The old roll fired on a node the player had no reason to treat as
special, often several nodes before the patch was spent, with no tell. The new
rule makes **the patch itself the telegraph**: you can see it thinning, you
know the last node wakes something, and you choose when to take that last
bite — now while your army is home, later on your terms, or never. A dice roll
becomes a scheduling decision.

- **Detection is by proximity** (`PatchCohesionRadius`, 18 m): no other live
  outcropping nearby means this was the last of its patch. Patches are a
  spawn-time concept with no runtime identity, and proximity matches what the
  player sees — empty ground around the node.
- **Suppressed ground stays immune** (hearth ring / player influence), per the
  universal "the curse cannot expand into your influence" rule. With
  `HallHearthRadius` at 34 m the starter patch (spawned 22–30 m out) sits
  inside the ring, so **a home patch never wakes a pocket**. The opening does
  not punish you; the guaranteed pocket lives out on the **contested** patches
  you have to leave home for.
- **An isolated node is trivially "last"** and always corrupts. Intended —
  mining a lone bud in the wild wakes something — and it makes precipitation
  nodes self-limiting: farm the residue and you re-seed the pocket that made
  it.

### 2.9 The Backlash — the price of a failed rite (2026-08-07)

**A ritual that starts and does not finish wakes the well's fury.** Break a
channel — the ritualist killed, dragged off, or interrupted for any reason —
and the curse answers with **five escalating waves of crystal creatures**
erupting from the well.

| Wave | Units | Crystallings | Veilstingers | Godsplinters |
|---|---|---|---|---|
| 1 | 10 | 10 | – | – |
| 2 | 20 | 15 | 5 | – |
| 3 | 30 | 20 | 9 | 1 |
| 4 | 40 | 24 | 14 | 2 |
| 5 | 50 | 30 | 17 | 3 |
| **Total** | **150** | 99 | 45 | 6 |

This is deliberately **endgame-scale**. The verbs sit behind Temple L3/L4 and
decide the match, so reaching for one is a commitment; the Backlash is what
makes it a commitment rather than a free retry. Fail with an army at your
back and you fight through it. Fail with a lone ritualist and you lose the
ground around the well, probably the well, and possibly the game.

**Godsplinters are rationed to 3 per wave, and never before wave 3.** The
Godsplinter is magic-siege-tank class even after its nerf (420 HP / 34 dmg /
26 range / 5 m AoE); a wave built out of them is a table-flip rather than a
fight. The same restraint `CorruptionDefenseSystem` applies for the same
reason — the difference is that the Backlash is a *punishment*, so it gets
them at all.

**Rules:**

- **Only a broken CHANNEL triggers it.** An approach that was cancelled
  before channelling began — the well already claimed, already cracked,
  already destroyed — costs nothing. You are punished for a rite you began,
  not for walking up and finding the door taken.
- **One Backlash per well at a time.** A well already erupting does not stack
  a second series; a fresh failure re-arms the sequence from wave 1 instead.
- **It outlives the ritualist.** The waves keep coming once started, whether
  or not anyone is still standing at the well. Running away does not stop it.
- **The creatures are ordinary `Faction.Border` hostiles** under normal target
  acquisition, exactly like blight-pocket eruptions (§2.7) and corruption
  defenders. No revived curse brain, no `CurseFieldsArmies` dependency.

**Why it exists.** The well's own turret used to punish a ritual by simply
killing the channeler (20.8 DPS inside 18 m against a 90 HP Scholar), which
is not counterplay, it is a locked door. The turret is now **removed
entirely — curse nodes never attack (2026-08-11)**, and the Backlash is
what restores the risk: the well no longer stops you from *trying*, it
makes *failing* expensive.

### 2.10 The Wrath — the curse answers provocation, not the clock (2026-09-08, CURRENT)

**This section governs when the curse SPREADS and when it FIELDS ARMIES, and
supersedes the wall-clock escalation the territorial layer shipped with.**

§2.8 established the Waking: wells start dormant and the veil sheet has no
source until somebody reaches for one. The territorial layer added later
(`CurseTerritorySystem`, Regions.md §3) never honoured it. It conquered one
adjacent territory every 150 s and fielded waves on a tier chosen purely from
elapsed match time, from every curse territory, regardless of whether any well
had ever been touched. Nothing a player did was an input.

The observed result, across three logged four-AI matches, was a map where the
curse fought everyone and the players never reached each other. Nobody was
punished for provoking the curse, because provoking it was not a thing anyone
could do. It was weather with a clock.

**The rule now: the curse is dormant ground until you reach into it.** Take
what is free, and the map stays still. Reach for a well, and what answers is
aimed at *you*, and scales with how far you reached.

**1. A dormant well fields nothing.** A curse territory whose well is still
dormant neither conquers nor spawns waves. This is §2.8 applied to the
territorial layer, which is where it should always have applied. The curse
holds its starting ground and sits there. **Once awake, the well's own
territory always fields** (2026-09-11): a well *is* the veilstone ground of
its territory, whether or not an outcropping was authored beside it — Hollow
Table's single well stands alone on the Table and must still be able to answer.

**2. Provocation is per-faction, and is an act of reaching in.** Three things
raise the acting faction's **wrath**:

| act | why it counts |
|---|---|
| Starting a verb channel on a well | already the Waking trigger (§2.8) — a commitment, not a probe |
| Damaging a well | the Feraldis crack is a reach, not a defence |
| Destroying a curse anchor | taking back conquered ground is deliberate |

Two things deliberately do **not** count:

- **Killing curse wave units.** Defending your own walls must never escalate,
  or the model is a death spiral that punishes the victim of someone else's
  provocation.
- **Building near curse ground.** If proximity provoked, expansion would be
  impossible and we would have rebuilt the problem this section removes.

**3. Wrath sets the tier, and wrath cools.** The wave tier is the provoking
faction's wrath level, replacing the wall clock. Wrath decays one step per
cooling period in which that faction commits no fresh provocation.

**A provocation is not forgotten before it has been answered (2026-09-11).**
The first wave a territory fields waits out the opening grace
(`firstWaveDelaySeconds`, 150 s, plus up to 80 s of per-territory stagger),
which is longer than the cooling period (`wrathCoolSeconds`, 180 s) — so a
single waking cooled back to nothing before the wave it had earned was ever
due, and a one-well map produced one conquest and no wave at all. Wrath now
holds until a wave has marched on the provoking faction, and the cooling
period is counted from that answer. One reach earns at least one answer.

This is the "back off" valve, and it is deliberately split from §2.8's
permanence rule so both survive intact:

> **The well stays awake forever. The armies stand down.**

Waking is still a one-way commitment and still poisons the ground around it —
terrain consequences are permanent, exactly as §2.8 requires, and there are
still no take-backs on the veil. What cools is the *military* answer. Stop
reaching in and the waves thin out; the crust you already earned is yours to
live with.

**4. The waves go for whoever provoked them.** A wave marches on the highest
wrath faction it can reach, falling back to the nearest hostile building when
no one has provoked anything. This is the half that makes reaching in a real
decision rather than a shared tax: the consequence lands on the player who
took the well, not on their quietest neighbour.

**What this preserves.** The curse does not become optional content, because
veilstone still comes only from the curse (§2.8). Anyone who wants the top of
the tech tree has to reach in eventually. The pressure becomes opt-in without
becoming skippable, and *when* to take that first well becomes the central
scheduling decision of the match — which is what §2.8 already wanted the
Waking to be.

**What this does not fix.** A faction that cannot afford its verb unit is
still in trouble the moment it takes a well; the punishment becomes expensive
rather than unsurvivable, but the ritualist ladder is a separate balance item
(§9).

### 2.11 The Living Curse — active from the start, defended ground, node takeover (2026-09-13, CURRENT)

**This section supersedes §2.8 (the Waking) and the army half of §2.10 (the
Wrath).** Both were written when the AI could not survive an unprovoked curse:
across three logged matches the curse fought everyone and the players never
reached each other. The AI now snowballs, wins matches and eliminates rivals
(Game_AI.md 6c), so the curse can be a live opponent from the first minute.
Terrain rules (§2.5b), wells as verb objectives, victory by domination and
the influence interaction (§2.6) are unchanged.

**1. The curse is active from match start.** Wells pump from tick 0. There is
no dormant phase and no waking trigger; the early game has a curse in it.

**2. Every curse territory garrisons itself.** Each curse-held territory
fields its garrison as ONE ARMY, spawned all at once on a cadence (2.13
supersedes the trickle this rule shipped with). These are DEFENDERS, not
waves: they stay inside the territory they spawned in.

**3. Intrusion is answered, and pursued.** Any hostile unit entering a curse
territory is attacked by its garrison. Defenders CHASE: they pursue until they
have no target, and a defender that finds itself outside its home territory
returns after a leash period with nothing to fight. Retaliation is not a
warning shot -- an intruder is attacked until it or the defenders are dead.

**4. The curse expands on a timer, and expansion is done by units.** On each
expansion period the curse picks an adjacent player- or neutral-held
territory. Wells (verb nodes) and ordinary node territories are both eligible.

   - **A territory with veilstone or veilsteel nodes is taken by MERGING.**
     Curse units march to a node and merge into it, filling a progress bar
     over time. While merging, the units are a GARRISON inside the node: a
     hostile unit approaching the node summons them out to defend it and
     PAUSES the progress. Kill the garrison and the takeover stops. Let the
     bar fill and the node turns to the curse -- and with it, the territory.
   - **A territory with no such node is IMMUNE to takeover** but not to
     harm: it is subject to attack waves of curse units, which raid it and
     return.

**5. The counter is military.** Under §2.10 the way to halt spread was to hold
influence over the ground. Under this section the merge is stopped by killing
the garrison; influence still governs where crust may grow (§2.6) but does not
by itself prevent a node from being taken. This is deliberate: the curse is an
opponent to be fought, not weather to be zoned out.

**Why this is a reversal, and why now.** §2.8 and §2.10 made the curse opt-in
because an always-on curse used to end matches in a three-way stalemate. That
was a symptom of an AI that could not raise an army, not of the curse being
too strong. With armies of 100+ and matches that resolve, the always-on curse
is the experiment worth re-running -- and if the old stalemate returns, the
first suspect is the garrison cap and the expansion period, not the model.

**Superseded by this section:** §2.8 (dormancy, per-well waking, "respawns
wake nothing"), §2.10 rules 1-3 (dormant wells field nothing, wrath tiers,
wrath cooling). §2.10 rule 4 (waves aim at the highest-wrath faction) is
replaced by rule 3 above: the target is whoever is standing on curse ground.

### 2.12 What the AI owes the rite (2026-09-13)

**Observed, Hollow Table 1v1, 2026-09-13:** the Alanthor AI dispatched a
Scholar with three escorts against a well garrisoned by eight curse units
**51 times** in one match. Every rite broke, every break armed a Backlash
(§2.9), and the thirteen Backlashes it provoked put roughly 650 extra curse
creatures on a two-player map. Both bases were razed by waves the AI had
summoned itself; 776 of the 844 units the curse killed died at the well.
No node was ever taken. The rules below make a rite the commitment §2.9
says it is.

1. **A rite starts only at a clear well.** Before the ritualist moves, the
   AI counts curse units within `wellDefenceRadius` of the well. If there
   are any, no ritualist goes. Instead the AI **assaults** the well with a
   force of `assaultOdds` times the defenders (never fewer than
   `assaultMinUnits`), and only once that many idle soldiers exist —
   otherwise it holds and logs what it is short. The rite follows on a
   later think, once the ground is clear.
2. **Never unescorted, never short.** The ritualist is dispatched only when
   the full escort is idle and available. The Feraldis fallback that sent a
   Corruptor alone after a patience timer ("an unescorted try beats never
   trying") is retired: since the Backlash a failed rite costs 150 curse
   creatures, so an unescorted try is worse than not trying.
3. **A failed rite is remembered.** A well carrying `RitualBacklash` is
   off-limits while it erupts, and a well whose Backlash THIS faction
   provoked stays off-limits for `riteRetrySeconds` afterwards. The AI
   never re-arms a Backlash it is still fighting.

The numbers live in `AIEndgameCommon.asset` (`wellDefenceRadius`,
`assaultOdds`, `assaultMinUnits`, `riteRetrySeconds`) and apply to both
cultures' verb systems.

**Loosened 2026-09-26** (the gate held too often — the AI all but never
purified): `wellDefenceRadius` 45 → **25 m** (the well's own garrison
area, just past its 22 m spread radius — not every roaming curse unit in
the region), `assaultMinUnits` 8 → **6**, `riteRetrySeconds` 600 →
**240 s**; the Alanthor escort 10 → **6**. And the Alanthor AI now ranks
every purifiable well instead of trying only the one nearest its Hall
([Game_AI.md § 7c](Game_AI.md#7c-alanthor-well-purification)).

### 2.13 The curse army — one spawn, one window, one growing number (2026-09-13, CURRENT)

**Supersedes the garrison cadence of 2.11 rule 2** (one unit every
`garrisonSpawnSeconds` up to `garrisonCap`, which made a well defended at
every instant and a rite a coin flip -- see 2.12).

1. **The garrison is spawned whole.** Every `armySpawnSeconds` each
   curse-held territory brings its garrison up to the army size in ONE
   spawn at its anchor (the well for the curse's own ground). Survivors
   count toward the size; nothing regrows between spawns.
2. **Defeat the army and the territory is vulnerable** until the next
   spawn. That window is the only time a well can be verbed or a taken
   territory's anchor broken without fighting the garrison -- it is a
   state the world reaches, not one you have to hold by force.
3. **The army grows: size = `garrisonCap` x `armyGrowth`^n**, n = spawns
   this territory has made, compounding (`armyGrowth` = 1.12: 8 -> 9 ->
   10 -> 11 -> 13 -> 14 -> 16 -> 18 -> 20 at the ninth spawn, 25 by the
   eleventh, 56 by the eighteenth). Tier composition (`minutesPerTier`)
   still decides what it is made of.
4. **The harassment army is a second, separate force.** Every
   `expansionSeconds` the curse dispatches a party of `mergePartySize`
   from a held territory at an adjacent one it does not hold. It is a
   HINDRANCE, not a conquering force: in a territory it cannot take it
   goes for the player's RESOURCE buildings first (mines, veilstone
   mines, gatherer's huts), then any building, and walks home after
   `raidSeconds`; in a Hall-less territory with a veilstone or veilsteel
   node it is the merge party of 2.11 rule 5 and converts the territory.
   The home garrison never leaves.
5. **The Shardroot rides out with the curse.** On every spawn (garrison or
   harassment party) there is a `shardrootChance` (4%) roll that ONE unit
   of that spawn carries the Shardroot. Once it is out, the wells no
   longer hold it -- the "first verb on the host well claims it" path of
   section 3 is closed, and the section 3 backstop does not fire. The
   bearer is an ordinary curse unit under the section 3.1 carry rules:
   visible to every player on the minimap, drops the artifact in place
   when killed, never teleports. Exactly one Shardroot exists per match:
   no roll once it is out or already claimed through a well.

Numbers live in `BorderSettings.asset`: `armySpawnSeconds`, `armyGrowth`,
`garrisonCap` (the base size), `expansionSeconds`, `mergePartySize`,
`raidSeconds`, `shardrootChance`.

## 3. The Shardroot

One well per match — chosen **deterministically from the match seed**,
unknowable to players — hosts the Shardroot. **The first player to apply
their verb to the host well receives it**, and the artifact mechanic
begins. Since every well eventually gets verbed in normal play, the
Shardroot is guaranteed to surface; backstop: if the host well reaches
**Maw** maturity unverbed, the Shardroot becomes visibly embedded in it
(map ping) — still claimed by verbing that Maw.

**The host is ONE of the N wells (2026-09-26).** Every well is a pure node
(§2.1, Regions.md §3) and any of them can host; the seed picks one per
match (`ShardrootSystem`, wells sorted by position so every peer agrees).
Nothing assumes a single-well map.

**The Maw backstop as implemented (2026-09-26).** The Well→Fissure→Maw
ladder is superseded by the Veil (§2.3), so "Maw maturity" is measured as
**time the host well has spent Wild** (`NodeState.Active`, unverbed) with
the artifact still inside: `BorderSettings.shardrootMawSeconds`, default
**720 s (12 min)**; 0 turns the backstop off. **Reduced 2026-09-27** from
1500 s and a 1 % spawn roll: playtest matches ran about 10 minutes with
roughly 14 curse spawns, so the artifact surfaced in almost none of them.
At 4 % a 14-spawn match has about a 44 % chance of a curse-borne
Shardroot, and the Maw guarantees one by minute 12 at the latest. The Maw needs no map data: it
IS the host well, wherever the map placed it. When it fires:

- a display-only artifact (`ShardrootEmbedded`, PresentationID 383 — the
  veilstone gem at the top `EmissiveLadder.Shardroot` rung, cyan, lit)
  appears floating in the well;
- every player gets a notification, a big ping, a repeating minimap beacon
  and a permanent gold minimap blip, fog-ignorant;
- nobody can pick it up. Verbing the well (`TryAward`) removes it and drops
  the real pickup, exactly as for an un-matured host.

The backstop never fires once the artifact is out (§2.13 rule 5: it rode
out with a curse unit, or it was awarded/surfaced). Time spent in a verb
state does not count toward maturity; a re-chosen host starts from zero.

**A broken host drops it, whoever broke it (2026-09-26).** Destroyed counts
as claimed. The death intercept used to award the artifact only to a
Feraldis killing blow, so a host brought to 0 HP by anyone else (a tower,
a Border-credited death) held it inside a dormant husk until regrowth. The
vessel broke; the artifact drops at the rubble, up for grabs, the same way
it drops from a detonated holder (§3.1).

### What the curse is (canon, 2026-11-07)

The curse is **the moment the Old Empire stopped**: a frozen instant that is still spreading,
turning living ground to crystal. Veilstone is that frozen time. The Shardroot is where it
began. No culture knows this at the start of a match.

**Why it stopped (canon, 2026-12-27).** There was an emperor who was the source of magic. A
religious organisation deceived him and tried to separate him from it. The magic tried to
protect itself: it crystallised everything, and time stopped. The emperor was caught in it.
He is still alive in there, outside time, and he has gone mad. **The curse's creatures are
manifestations of his will to be set free.** The organisation has no name yet in this
document; do not read one into it.

### 3.0 Superseded for carrying and the Hall road (2026-11-07)

**[Heroes.md](Heroes.md) §4 is canon for who takes the Shardroot and what carrying it
does:** only heroes capture it, any hero is Ascended while it carries it, a hero killed
with it explodes, and the owner may drop it safely or stow it in the Temple for the Temple
victory (§3.1c stands). The Hall road, the binding price, couriers, the placeholder
champion and the "one choice, no backsies" text below are history.

### 3.1 Lifecycle (power, not victory)

- **Drop & carry**: a physical, **persistent** pickup; any unit carries
  it; the carrier is **visible to every player on the minimap**; carrier
  dies → drops in place; it walks, never teleports. **Taking it is
  instant** (2026-10-06): the first unit to reach it carries it, with no
  channel. A hero in reach wins over other units, and a hero ordered onto
  it has right of way over his own side's units (enemies can still snatch
  it first). The pickup is selectable (info panel) and a right-click on it
  orders the selection onto it.
- **Always in sight (2026-10-11)**: every player has line of sight in a
  small radius around the artifact at all times — on the ground, carried,
  inside a wall or watch tower with its garrisoned carrier (the circle
  stands on the building), enshrined in a Temple, or embedded in its host
  well. The radius is `shardrootRevealRadius` in `BorderSettings.asset`.
  Taking it, losing it and its descent are announced to every player at
  the top of the screen (who took it, who dropped it, who seized it from
  whom).
- **Store — one choice, no backsies** per holding-cycle:
  - **Hall** → awaken the culture's **Shardbound Hero** (three unique
    heroes): **Feraldis — Shardbound Warlord** *(name TBD)*, melee
    juggernaut, shard-burst magic; **Runai — Shardbound Seer** *(name
    TBD)*, mobility/economy caster, curse-sight, tether amplification;
    **Alanthor — Shardbound Hierarch** *(name TBD)*, defensive caster,
    sanctification aura, sect synergy. The hero wields it on their body.
  - **Temple** → **enshrine**: all adopted sect powers amplified while
    enshrined — **all sect power cooldowns reduced by 30%** (2026-09-01).
    The amplification is a COOLDOWN cut, not a power increase: it raises
    how often a sect answers, which is what an artifact of tempo should
    buy, and it cannot make an already-strong power stronger.
- **Volatile**: the holder — hero or Temple — **detonates on death /
  destruction**: a massive veilstone explosion damaging *everyone* in
  range (attacker included); the Shardroot drops intact from the crater.
- **The Shardbound King (Alanthor, 2026-09-15).** For Alanthor the
  Shardbound Hero is not a new body: it is **King Lexor carrying the
  artifact**. The moment he bears it he is empowered, and the moment he
  loses it (drops it, hands it to the Temple) the power leaves him:
  - **Cleaving blows** — every strike of his also hits every enemy within
    `CleaveRadius` of the target for `CleaveFraction` of the damage.
  - **Shardbound Fury** (active, long cooldown `FuryCooldown`) — every
    enemy within a **large** radius around him is hurled **4-10 m into
    the air** (higher the nearer to him) and thrown down, taking
    `FurySlamDamage` on landing; enemy **buildings** in the radius take
    `FuryBuildingDamage`. Launched units cannot move, attack or be
    ordered while airborne.
  - **Death detonation** — if he is killed while bearing it, everything
    within `DetonationRadius` is launched skyward and killed on landing,
    friend and foe alike, and buildings in the radius take
    `DetonationBuildingDamage`. The artifact drops in the crater.
  - **Very hard to kill, not unkillable (2026-11-06)** (§ 3.1b) — he takes only a
    fraction of every hit, regenerates only out of combat, and cannot be thrown or
    disabled, though slows work on him; the numbers are on `AscendedHero.asset`
    beside `AscendedHero.cs`. Developer: losing the king and the Shardroot is a risk
    every tier takes, and in Hard and Expert matches he should be seen to die. Committing
    enough troops must visibly work: while hit he does not regenerate, and only
    `damageCapPerSecondOfMax` limits how fast he falls.
  - The **Hall choice** for Alanthor therefore routes the artifact to the
    king: a courier reaching the Hall hands it to a living King Lexor;
    only if he is dead does the Hall awaken the placeholder champion.
  The numbers live in `ShardboundFury.cs` beside the ability.
- **The curse wants it back**: Border aggression **prioritizes the
  holder** — the anti-snowball valve. *Implemented 2026-09-26 in the
  living curse (§2.11/§2.13):* when a player holds the Shardroot (carrier,
  hero or enshrining Temple) in a territory ADJACENT to the curse, the next
  harassment dispatch goes there as a **hunt** — a raid whose objective is
  the holder, never a merge — and it keeps re-pressing the holder while
  they stay in that territory; a garrison whose territory the holder
  enters goes for the holder before any other intruder. A curse unit
  carrying it, or the artifact lying on the ground, is no holder: the curse
  does not hunt itself. The per-spawn `shardrootChance` (4 %, §2.13 rule 5)
  is unchanged.
  *Revised 2026-10-07 ([Territory_Claims.md §6.6](Territory_Claims.md),
  which is canonical):* the hunt no longer takes the harassment/expansion
  dispatch — it runs on its own clock (`shardrootHuntSeconds`), drafting
  hunt parties of `shardrootHuntPartySize` at the holder wherever they are,
  at most `shardrootMaxHunts` at once, while the curse keeps claiming
  ground. A garrison goes for the holder first when the holder comes within
  `shardrootHolderAggroRadius` of its node, and attack waves come faster
  (`shardrootHolderWaveIntervalMult`). **The curse defends the Shardroot:**
  while the artifact lies on the ground it keeps a guard of
  `shardrootGuardPartySize` on it (engaging within `shardrootGuardRadius`,
  leashed at `shardrootGuardLeashRadius`) that denies the pickup by
  fighting — curse units still never pick it up — and that guard becomes a
  hunt party the moment a player takes it. A curse unit bearing the
  artifact is never drafted away from its garrison.
- The Shardroot **does not win the game by itself** — it is the power
  that helps you take or defend wells. Victory is § 2.4 (or conquest).

### 3.1b The Shardroot is the tiebreaker (2026-10-07, CURRENT — supersedes the Store bullets above where they differ)

Developer: "The Shardroot should be the tiebreaker. King Lexor becomes
nearly invincible with it, and holding it in the Temple empowers all
civilization units — that's the choice the player makes. Everyone targets
the bearer."

Eight-player test matches ended with three to six equal factions at the
population cap and the artifact a hot potato that weakened whoever held it:
the only beneficiary was one hero, and holding it made you everyone's
target. The artifact is now the asymmetry that decides a match.

- **The choice.** A courier carrying the Shardroot home picks one:
  - **The King (Hall).** A living King Lexor takes it and becomes the
    **Shardbound King**, now **very hard to kill**: he takes only a small
    fraction of all damage, regenerates out of combat, and cannot be thrown or disabled,
    on top of his cleave, Shardbound Fury and death detonation (above). He
    is an army in one body, and the war goes where he goes.
    **He cannot be swarmed (2026-10-09).** Developer: "King Lexor needs to
    be stronger when holding the shardroot, he is easily overwhelmed." A
    damage fraction alone scales with the number of attackers: a big enough
    blob still melts him in seconds. So he also loses **at most a fixed share
    of his max HP per second**, however many strike him; the cap sits just
    above his regeneration, so an army that surrounds him wears him down
    slowly — a minute and more — and he survives anything he can walk away
    from.
  - **The Temple (enshrine).** The artifact rests in the faction's Temple
    of Ridan and **empowers every unit of the civilization** — they deal
    more damage and take less — on top of the sect-cooldown cut. The power
    is spread over the whole army instead of one hero.
  The choice holds until the holder falls: the king dies, or the Temple is
  destroyed (it detonates, above), and the artifact drops for anyone to
  take. A player may also choose to walk a carrier to the other building
  before delivering it.
- **Everyone targets the bearer.** The holder — carrier, Shardbound King
  or enshrining Temple — is the target of the curse's hunt (§3.1 "The
  curse wants it back") AND of every rival: the AI's war and strike
  logic goes for the holder (Game_AI.md § 6l). Power and exposure are the
  same thing.
- **The AI chooses** by its personality and its king: aggressive
  personalities take the King road when he is alive; defensive and
  economic ones enshrine (Game_AI.md § 6l).
- The numbers — the king's damage fraction, regeneration and per-second
  damage cap, the civilization's damage and protection bonuses — live in their config
  assets (`AscendedHero.asset` beside King Lexor's Shardbound Fury,
  `ShardrootEmpowerment.asset` beside the Temple of Ridan), never here.

### 3.1c The Wonder and the Ring-lord (2026-10-09, CURRENT — supersedes §3's host well / Maw / spawn roll, and §3.1b where they differ)

**Why.** The 2026-10-09 eight-player batch (three matches, v8): two of three
matches hit the 90-minute cap; the artifact was enshrined four times and every
enshrining Temple was destroyed (enshrining was a pure liability), and King
Lexor took it twice, both after minute 90. Developer: "I want the shardroot to
mimic what the One Ring represents in Battle for Middle-earth 2. A player who
owns it is almost unstoppable, and that makes the reward from stopping Sauron
or Galadriel very good to experience. I also like Age of Empires' wonder
system, as a dynamic point defence that awards you the game."

The two roads of §3.1b keep their shape and gain an end state each:

| Road | Model | How it wins |
|---|---|---|
| **The King** (Hall) | the Ring-lord of BFME2 | **Conquest only.** He is almost unstoppable; his army ends players. No clock. |
| **The Temple** (enshrine) | the Age of Empires Wonder | **A 10-minute ascension countdown.** If the enshrining Temple still stands when it runs out, that faction **wins the match**. |

#### The Shardroot descends (replaces the host well, the Maw and the spawn roll)

- **A global counter, shown to every player:** "religion points until the
  Shardroot descends". Every religion point any player earns
  ([Religion.md](Religion.md)) counts it down — the artifact answers the
  world's faith, not one player's. The threshold is a config value on the
  curse settings asset, never here.
- **It descends into one living curse node, chosen at random** from the
  match's seeded random stream (so every peer and every replay picks the
  same node), among the curse nodes standing at that moment. Every player is
  told and the node is pinged on the minimap, fog-ignorant.
- **Taking it is a fight with the curse:** the node's garrison guards it as
  the curse already guards a dropped artifact (§3.1 "The curse defends the
  Shardroot"); clearing the node frees it for the first unit to reach it.
- **Almost random:** WHEN depends on how much faith the whole map makes,
  WHERE on which curse nodes still live — nobody can plan to be next to it,
  and a player who cleared the curse near home has made it descend
  elsewhere.
- After a holder falls the artifact drops where it fell, as today; it does
  not return to the counter.

#### Both roads are insanely expensive

Developer: "Both roads should be insanely expensive, so players can't contend
with only having the shardroot." Delivering the artifact is a **price**, not
a free upgrade:

- **Binding the King** (Hall road) and **enshrining** (Temple road) each cost
  a very large price, paid when the courier delivers. The price is a config
  value beside each road (`AscendedHero.asset`, `ShardrootEmpowerment.asset`),
  never here.
- **A faction that cannot pay cannot deliver:** its courier waits at the
  building, carrying the artifact and hunted by everyone, until the bank
  covers it or the courier dies. Taking the Shardroot is therefore a
  commitment a weak faction cannot make: you need the economy AND the army.

#### The Wonder road: enshrine and hold for 10 minutes

- Enshrining starts the **ascension countdown — 10 minutes**
  (`ascensionSeconds` on `ShardrootEmpowerment.asset`), visible to every
  player (2026-10-19, developer: "Both timed victories (shardroot and
  sanctum) should present a timer to all players so that they know how long
  until they win/lose the game. Issue a warning message every 2.5 minutes."):
  - **a HUD timer** beside the match clock for everyone, spectators and
    replays included — "Your ascension: 07:32" in the allied tint for the
    enshrining side, "Purple — Shardroot ascension 07:32" in the hostile tint
    for the factions it would eliminate. It shares the clock row with the
    Sanctum dominion timer ([Territory_Claims.md § 11.4](Territory_Claims.md))
    and disappears when the countdown stops;
  - **warning notices** at the start, every `countdownWarningSeconds` of time
    left (2.5 minutes: 7:30, 5:00, 2:30) and at the final marks in
    `countdownFinalWarnings` (1:00, 0:30), each with a minimap ping on the
    Temple — "Keep the enshrining Temple standing for 7:30 more to ascend" for
    the enshrining side, "Purple's Shardroot ascension: 7:30 remaining —
    destroy their Temple to stop it" for the rest — and a notice when it is
    broken.
- **The clock runs regardless**, as an Age of Empires Wonder's does: enemies
  standing at the Temple do not pause it; only destroying the Temple stops it.
- **The Temple destroyed** — it detonates and the artifact drops in the crater
  (§3.1, unchanged); the countdown is gone. A re-enshrine (paying again)
  starts a fresh full countdown.
- The enshrining civilization keeps its damage and protection bonus (§3.1b),
  so the defence of the Wonder is a real fight at one point — the dynamic
  point defence the developer wants.
- Victory by ascension is the one exception to "elimination is the only
  victory" ([Territory_Claims.md §7](Territory_Claims.md)); see §5.

#### The Ring-lord road: the King is the One Ring

- The Shardbound King stays **almost unstoppable** (§3.1b: damage fraction,
  regeneration, the per-second damage cap so no swarm can delete him — it
  takes a sustained, deliberate effort).
- **Conquest is his only victory**: no clock.
- **Stopping him must feel great** (the "stop Sauron" moment): killing the
  Shardbound King pays a **bounty** to the faction that lands the killing blow
  — a config value beside `AscendedHero.asset`, in addition to the artifact
  dropping where he falls for the taking. Open: what the bounty is (resources,
  religion points, a temporary army-wide rally) — see §9.

#### Everyone gangs up on the holder — whichever road

Developer: "Definitely join, and also gang up on the player who has the
Shardroot regardless of road chosen."

- **The curse joins:** while any player holds the Shardroot (carrier,
  Shardbound King or enshrining Temple), the curse's hunt goes for the holder
  first, and while an ascension countdown runs it throws its attack waves at
  the enshrining Temple instead of anyone else.
- **Every rival joins:** the holder becomes every AI's war victim, ahead of
  any war, hunt or pile-on already on (Game_AI.md § 6p). A Shardroot holder
  fights the world — which is why it must be insanely expensive and why
  holding it is the match's decisive moment, not a side bonus.

### 3.1d The player's enshrine order (2026-10-20, CURRENT)

Developer: "When playing, it is impossible for a human player to store the
shardroot on the temple (should be: select the hero who has it -> right click
to stow away the shardroot. Hero needs to be next to the building)."

The AI always could: it walks its courier to its Temple marked for the Temple
road, and the delivery enshrines it on arrival. A player had no such order —
a right-click on the Temple was a plain move that stopped wherever the
formation slot fell, a carrier walking past its own Hall had the artifact
bound there first, and a faction short of the price was told nothing. So:

- **Select the unit carrying the Shardroot and right-click your own finished
  Temple of Ridan**: the bearer walks to the Temple's wall and, once within
  the deposit reach (`ShardrootDepositRadius` in `BorderConstants`), enshrines
  it — the same delivery, price and effect as the AI's (§3.1b, §3.1c). Any
  other selected units follow to the Temple. The cursor over the Temple reads
  **"Enshrine the Shardroot"**, or why it cannot be.
- **While the order runs the bearer is on the Temple road**: passing its own
  Hall does not bind the artifact on the way.
- **Refused, with a notice**: someone else's Temple, an unfinished one, a
  faction that cannot pay the enshrine price (the notice states the price), and
  the **Shardbound Hero** — the King road's choice still holds until he falls
  (§3.1b). A King Lexor who picked the artifact up himself is not yet bound —
  he is bound only when he delivers it at the Hall — so he can enshrine it.
- **If the bank runs short between the order and the arrival**, the bearer
  waits at the Temple with the order kept (the §3.1c rule) and is told the
  price once; it enshrines the moment the bank covers it.
- **The order ends** when the bearer is ordered elsewhere, stands still short
  of the Temple for a few seconds (stuck), loses the artifact, or the Temple
  can no longer take it.
- **An action-panel button, Enshrine**, sends the selected bearer to the
  nearest own finished Temple — the same order.

Code: `ShardrootEnshrine.cs` (beside `ShardrootComponents.cs`; the check, the
executor and the per-tick arrival, run by `ShardrootCarrySystem`), the
`ShardrootEnshrineOrder` component, `CommandRouter.IssueEnshrineShardroot` —
one lockstep command, `EnshrineShardroot` (opcode 56).

### 3.2 Discovery aids

A fully-bloomed perched scout (expanding-vision design, [Game_AI.md § 7](Game_AI.md))
near the host well senses a **shimmer** — a soft hint rewarding scouting
presence in cursed ground.

## 4. Matchup dynamics (design targets)

| Matchup | Shape | Flashpoints | Key tuning lever |
|---|---|---|---|
| **Fer v Fer** | Demolition race; a well you destroy is dead ground for the rival | Respawn-window camping, army clashes | Revenge waves on respawn |
| **Runai v Runai** | Claim war over exclusive tethers | Acolyte assassination, tether raids | Tether HP; feral leaks unless upgraded |
| **Alan v Alan** | Fortress crawl; fonts = territorial front line; tempo rule forces expansion | Scholar sniping, frontier-font razing | Frontier refresh/cost scaling |
| **Fer v Runai** | Wolf in the pasture: every Feraldis victory step attacks Runai's income AND win | Tether sieges, raider supply lines | **Tether durability** (matchup-defining) |
| **Fer v Alan** | Siege ladder; Feraldis destroys Wild wells first to deny claim targets | Font sieges through tower chokepoints | Font+tower defense budget; Alanthor must militarize |
| **Runai v Alan** | Ritual race decided at expiry windows and unclaimed wells | Escort skirmishes, expiry camping | Map-wide expiry announcements; Wild spread punishes stalemate |

FFA: the shared well count creates implicit truces against the leader
and mercenary hold-breaking — the "collective pressure" requirement,
emergent.

## 5. Victory conditions (summary)

1. **Conquest** — eliminate all rivals (unchanged).
2. ~~**Well domination**~~ — removed with the wells (Territory_Claims.md §7).
3. **Ascension** (2026-10-09, §3.1c) — enshrine the Shardroot and keep the
   Temple standing through the 10-minute countdown.

## 6. Glow removal — role reassignment

**Glow is removed as a resource.** Its former roles:

| Old Glow role | New owner |
|---|---|
| High-tier victory/power fantasy | **The Shardroot** artifact |
| T4 weapon/arrow upgrade fuel ("Glow-infused / Glow-tipped") | **REMOVED — there is no tier above Veilsteel** (2026-09-01). The ladder is Base → Iron → Veilstone → **Veilsteel**, full stop. An earlier revision of this row renamed the T4 tier to Shard-infused/Shard-tipped on Veilsteel; that was wrong — the tier does not exist, so the revive-on-death effect and the equipment DROP that only Glow-tier gear triggered go with it. |
| Religious units as "Glow-generators" | Religious units are the **verb carriers** (Acolyte pacifies, Scholar purifies; the Iconoclast enables/leads Feraldis well-assaults) |
| "Drop Glow" UI / drop rules | Deleted; the Shardroot's carry/drop rules replace them |

All Glow rows in the Age 1 culture docs and
[Complete.md § 1.11](Complete.md#111-the-glow-economy) are **superseded**.

## 7. Lobby / map knobs

- **Curse intensity**: Sparse / Normal / Infested (N, maturity speed).
- **Hold duration** (default 10 min) and N are the pacing dials: small N
  = short violent races; large N = long positional games.

## 8. Implementation phases (code alignment)

Skeleton: existing `Systems/Border/` (nodes, spread, armies, escalation,
extinction, drops), Purify/Convert rituals, `NodeVictorySystem`.

**§2.5 revision reshapes this roadmap.** The Veil field + crystal renderer
(saturation grid, tendril-heartbeat spread, mining-per-cell-dug-through,
GPU-instanced crystals) are **already built** (`Components/VeilField`,
`Systems/Border/VeilFieldSystem`, `Systems/Border/Jobs/*`,
`Presentation/VeilCrystal*`). Remaining "curse as a force" work, in order:

- **F1 — Absolute wall:** stamp crusted cells impassable into the nav cost
  field (`NavCostField`); units path around; mining an edge cell re-opens
  it. Load-bearing change. **DONE 2026-07-12** — `VeilNavStampSystem` mirrors
  crust (saturation ≥ `CrustThreshold`) → `CostImpassable` using a distinct
  `NavCostField.FlagCrust` bit so cells revert cleanly to the terrain baseline
  as the crust recedes; runs after `CostFieldStampSystem` and self-heals after
  its restamps. **Companion rule G (DONE):** the CA (`VeilSpreadJob`) no longer
  grows into cells that are nav-impassable for a non-crust reason (cliffs /
  deep water / building footprints) — `VeilFieldSystem.SampleBlocked` feeds
  nav-passability into the job each pulse. **Impassable terrain stops growth.**
- **F2 — Retire the curse combat layer AS A FACTION:** no well armies, wave
  spawners, ritual-defence spawns, or `BorderAISystem` brain (all gated off by
  `BorderConstants.CurseFieldsArmies = false`); wells become passive
  spread-drivers + neutral verb objectives. **REVISED 2026-07-12 — curse
  creatures are RETAINED, but only as WORKER-INFECTION eruptions** (see §2.7),
  not faction-spawned armies. The Crystalling/Veilstinger/Godsplinter factories
  stay for that one source.
- **F3 — Catch-death + telegraph:** pre-burst tell on cells about to crust;
  rapid lethal damage to engulfed units; worker auto-flee; buildings block
  spread and crumble (~15–20 s) if engulfed.
- **~~F4 — Directional dig order~~ — DROPPED 2026-07-12.** No manual
  "dig toward X" order. Each culture negates crystals its own way (Runai
  caravans reroute, Feraldis blight-diggers, Alanthor defences / decay), so
  units never *have* to dig through the wall to reach anywhere. Hand-mining the
  veil (`GatherVeilCommand`/`VeilMiningSystem`) still exists as the universal
  baseline economy — it is just no longer a *pathing* requirement.
- **AI:** v1 (path-around + retarget-to-reachable) per §2.5. (v2 directional
  digging removed with F4.)

**§2.5b (exposure model) slice list — 2026-08-03:**

- **X1 — Exposure DOT + debuff** (`VeilExposureSystem`, new): grace-gated
  depth-scaled damage + the existing BorderDebuff on crust; building
  crumble in deep crust. Gated `VeilCrustConstants.ExposureEnabled`.
- **X2 — Travel cost**: `VeilNavStampSystem` stamps finite
  saturation-scaled costs (`TravelCostEnabled`) instead of impassable;
  the old wall mode remains behind `CrustPhysical`.
- **X3 — Escalation**: dormant windows scale down with match time.
- **X4 — Hearth suppression**: Halls stamp a veil-only suppression disc
  into the CA's influence array. (Ward building: follow-up.)
- **X5 — Blight pockets**: `BlightPocketMarker` + registry + fallback
  placement near Halls; Sporeling entity feeds its patch through the CA
  well array; kill/starve → collapse → residue payout
  (`BlightPocketSystem`, new).
- **X6 — Precipitation**: crust transition tracking in `VeilFieldSystem`
  spawns recede-residue and frontier-eruption outcroppings on a budget;
  curse-independent fallback deposits near Halls removed.

1. **Veilstone rewiring** — no deposit entities on cursed maps; the Veil
   sheet is the infinite source, dug directly at field vertices
   (GatherVeilCommand), hardness scaling with well proximity.
2. **Well state machine** — the four states, hold timers, tempo-refresh
   rule, break matrix, per-player attribution; Wild maturity + blight
   ring effects; respawn revenge waves.
3. **Verb content** — Feraldis shatter→lingering slow-decay loot crust;
   Runai Tether structure + income; Alanthor Font (extend Purify) +
   influence projection; religious-unit rework.
4. **Domination victory** — win check, public well-state UI, match-point
   broadcasts (extend `NodeVictorySystem`).
5. **Shardroot** — seeded host; first-verb award; carry/beacon; Hall→hero
   (×3) / Temple→amplification, lock-in; detonation + drop;
   curse-targets-holder; scout shimmer.
6. **Glow purge** — remove Glow from tech data + code; T4 tiers →
   Shard-infused / Shard-tipped consuming Veilsteel. Low-risk,
   independent — can run first.
7. **AI** — mine crystal fields, apply the culture verb, defend holds,
   break rival holds, hunt/hold the Shardroot, dogpile a match-point
   leader.

## 9. Open items

- Hero names + kits; blight speeds; budgets; explosion damage; tether/
  font durability (the Fer-vs-ritual balance lever); hold duration; N per
  map — all TBD in balance passes.
- Whether an enshrined Temple can voluntarily eject the Shardroot
  (current canon: no — it leaves only via the vessel's destruction).

- **Early-phase veilstone supply (§2.8, opened 2026-08-07).** Dormant wells
  mean a still map, and a still map earns almost no precipitation, so the early
  economy runs on seeded patches alone. Measured against the procedural
  fallback (1 home patch/player + 6 scattered, 5 nodes × 200 = 1 000 each):

  | Critical path to your verb | Veilstone |
  |---|---|
  | Choice building (Shrine / Vault / Keep) | 70 |
  | Age up to Era 2 | 105 |
  | Temple of Ridan | 70 |
  | Temple L1→L2→L3 | 400 |
  | **Feraldis total (verb at Temple L3)** | **645** |
  | Temple L3→L4 | 400 |
  | **Alanthor total (verb at Temple L4)** | **1 045** |
  | Ritualist unit (Scholar / Iconoclast) | 0 — costs supplies + iron only |

  A home patch is 1 000. So a player who never leaves home can just reach the
  Feraldis verb (645, leaving ~355 for every building and tech that also costs
  veilstone) and **cannot reach the Alanthor verb at all** (1 045 > 1 000).
  Contesting scattered patches is mandatory, which is good — but it is the
  *only* source, and losing those fights is unrecoverable.

  Compounding it: under the §2.7 amendment every scattered patch now
  **guarantees** a Sporeling (1 800 HP, "a real military investment") and pays
  only `PocketResidueNodes × PocketResiduePerNode` = 5 × 40 = **200** veilstone
  on collapse. Spending an army to earn 200 was a marginal trade when pockets
  were a 15 % surprise; as a guaranteed cost on the supply you must contest, it
  is a bad one.

  **Recommendation (not yet applied — needs a call):** keep the scarcity, fix
  the payout. Raise `PocketResiduePerNode` 40 → **120** (600 per pocket) so the
  loop reads "mine the patch dry, clear the pocket it wakes, bank ~1 600" and
  taking a contested patch funds the Alanthor path with room to spare, while a
  stay-at-home player still stalls at 1 000. A dormant-well veilstone trickle
  was the alternative and is worse — it props up the early economy while
  removing the reason to ever wake a well.
