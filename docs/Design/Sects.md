# Sects

> **2026-10-15:** §1's slots are now three powers, a **sect building** (its
> standing effect is the passive), a research, a trainable **unit (limit
> 20)** and a unique **hero** (Religion.md §3-§4). The Alanthor cluster (§4)
> is rewritten and Reclamation is replaced by Prosperity; set passives are §6b.

Canonical design for the 12-sect religion layer. Supersedes the sect sections of
`.deft/tasks/task-sect-system-redesign-063/task.md` where they disagree, and
supersedes the shipped `SectLeverEffects` numbers (the code is being aligned to
this document, not the other way round).

Companion visualization: [`docs/SectReference.jsx`](../SectReference.jsx) — open
[`docs/SectReference.html`](../SectReference.html) to read it.

---

## 1. What a sect grants

> **Superseded in part 2026-09-29 by [Religion.md](Religion.md):** the sect
> building IS its chapel (max six, bought with RP), and the sect unit is a
> **hero** (limit one, levels per Heroes.md) instead of a unit capped at 5.

Every sect grants exactly five things. **There is no chapel aura** — a sect
projects no passive area effect unless its Passive or its Research explicitly
says so. (This removes the old `SectLeverEffects.AuraOf` table.)

| Slot | Count | Notes |
|---|---|---|
| **Active powers** | 3 | Each has levels I / II / III |
| **Passive** | 1 | Live only while the Temple stands |
| **Building** | 1 | **Limit 5 per faction.** Authored mesh. It is where the sect's unit is trained and its research is bought |
| **Unit** | 1 | Trained at the sect building; capped at 5. Authored mesh |
| **Research** | 1 | Bought at the sect building; one faction-wide effect |

The building is the sect's footprint on the map: adopting a sect unlocks it,
and everything else the sect sells — its unit, its research — is bought there.
Five is a real cap, not a soft one; the placement panel greys out at five.
Each of Alanthor's four carries a crystal sculpture in the colour of its sect
(2026-12-26, [Art_Direction.md § 6.8](Art_Direction.md)).

## 1b. The Litharch's ward (2026-11-29, decision 125)

**Every house empowers its Litharchs with a ward.** A Litharch **serves one
sect**, and may then plant that sect's ward:

| Sect | Ward | What it does |
|------|------|--------------|
| Renewal | **Healing Ward** | pulses heals over allied units in its circle |
| Antiquity | **Celestar Lookout** | each pulse, every hostile unit standing in a territory that **borders** the one the lookout stands in has a chance to be revealed to the lookout's owner (for as long as a shot's reveal lasts) |
| Prosperity | **Bounty Ward** | an allied unit that dies inside its circle pays **its owner** back a share of its price |
| Fortitude | **Repair Ward** | pulses repairs over damaged, finished allied buildings in its circle |
| War | **War Drum** | allied units in its circle attack faster |
| Ash | **Ember Ward** | each pulse, enemy units in its circle lose health |
| Ruin | **Rust Ward** | enemy buildings in its circle cannot be repaired |
| Wrath | **Grudge Ward** | an enemy unit that kills one of your side's in its circle is hurt |

**Serving.** Each Litharch chooses, once, one of the sects **its player has
adopted**. The choice is **for that Litharch's life**: it unlocks that sect's
ward and locks the others. A player who wants two kinds of ward trains two
Litharchs. Serving is all a ward needs - there is no research (the Sect of
Renewal's old Healing Ward research is retired). A Litharch that serves no
sect has no ward at all.

**Every ward** is a one-cell building the Litharch places like a building,
within its card's reach, on any buildable ground (no territory gate); it stands
finished at once and until destroyed (fragile, as the Healing Ward is). A team
may keep a capped number of each KIND standing, a least distance apart.

**How they look and sound** (2026-12-26, developer). Each ward is a statue of
crystal in its sect's colour — Renewal green, Antiquity blue, Prosperity gold,
Fortitude steel, and the Cleansing Ward, of no sect, clear — that fills its cell
and stands square to the grid. Each pulses in a way of its own, with a sound of
its own: [Art_Direction.md § 6.8](Art_Direction.md),
[Sound_Effects.md](Sound_Effects.md). Looks and sounds only; what a ward does and
when is as above.

**Where the numbers are.** The circle, reach and cooldown are each ward's
ability card (`Sects/<Sect>/Abilities/<Ward>/`); its HP, armour and sight its
building SO beside the card; the pulse, the caps, the repair amount, the bounty
share and the lookout's chance are on `SectWardSystem.asset`
(`Sects/Shared/LitharchWards/`); the Healing Ward keeps `HealingWardSystem.asset`.

**The AI** gives each of its Litharchs a sect as soon as one is adopted
(Renewal first). It places Healing Wards as before; it does not yet place the
other three.

Code: `LitharchService` / `LitharchServiceRules`, `SectWards`, `SectWardSystem`
(`Sects/Shared/LitharchWards/`), lockstep `LitharchServe`
(`CommandRouter.IssueLitharchServe`), the choice rows in `UI/Ingame/Dock/UnitAbilityRows.cs`;
what is seen and heard of a ward: `WardPulseVfx` (beside the systems, told by `SimSignals.Ward`).

## 2. Casting radii — exactly four

Every targeted effect uses one of these four. No other radius exists; do not
author a bespoke number.

| Name | Radius | Use for |
|---|---|---|
| **Single Target** | one entity | surgical effects, execute-style damage, building shutdown |

**A Single Target power is cast by clicking the unit or building itself**
(2026-10-18, [Spells.md](Spells.md) §6): the cursor picks the entity under it,
the power names which kind it may be cast on (enemy unit, own building,
friendly building, ...), and a click on the ground or on the wrong kind is
refused with a message and costs no cooldown. "Own" is the caster's faction;
team allies count only where a power says *friendly*. The effect lands on that
entity after the wind-up; if it is gone by then, nothing happens and the
cooldown is refunded. The per-power target list is in Spells.md §2.
| **Small** | 8 m | a squad, one building cluster |
| **Medium** | 15 m | an engagement, a base district |
| **Large** | 25 m | an army, a whole base |

**Line of sight (2026-10-19, [Spells.md](Spells.md) §6.1):** a power is cast
only where its caster (or a team ally) can see right now — the aimed centre of
an area power, the target of a single-target enemy power. Own / allied targets
are always seen; Plenty, Nowhere to Hide and reveals are exempt. A refused
cast spends nothing; the AI aims only at what it sees.

## 2b. Cooldowns, damage and wind-ups

Every sect power's numbers are set by the balance ladder in
[Spells.md](Spells.md) §8, and the full table of every power is Spells.md
§9. The short version:

- **A power's cooldown is flat across its levels.** The level buys reach,
  magnitude or duration, never tempo. Bands: tactical and economy 60 s,
  damage 75 s, wildcard 120 s, map-wide 150 s. Two powers rise with the level
  because the level changes what they are: Raise Anew (120 / 150 / 180 s) and
  Immovable (60 / 60 / 120 s).
- **Damage per victim falls with reach**: Single 120, Small 60, Medium 40,
  Large 30, map-wide 20 at level I, times 1 / 1.5 / 2 for level I / II / III.
  A power whose reach grows each level keeps its per-victim number.
- **Wind-ups**: 3 s for a power that deals damage, 1.5 s for a hostile power
  that does not, 1 s for a friendly one.
- The cooldown written here is the one a player waits. There is no hidden
  global scale; only the Shrine of Ridan and the Shardroot shorten it.

## 3. Power levels come from adoption timing

> **SUPERSEDED 2026-09-29 by [Religion.md](Religion.md) §3.1:** a power's
> level is its chapel's level, bought with RP. Early adoption is no longer
> rewarded.

A power's level is **how many Temple upgrades happened while the sect was
already adopted**, capped at III.

- Adopt a sect, then upgrade the Temple → that sect's powers go I → II.
- Upgrade again → II → III.
- Adopt a sect *after* the Temple is already maxed → its powers stay at I.

**Early adoption is the reward.** A sect taken at the first opportunity reaches
III; a late pick-up is a level-I sect for the rest of the match. This replaces
the old model where power tier tracked a purchasable Active-Power lever.

Implementation note: the level must be *stored per adopted sect at adoption
time* (an adoption-epoch or a level counter incremented by the Temple upgrade
for every already-adopted sect) — it cannot be derived from the current Temple
level alone, because that would retroactively reward late adopters.

---

## 3a. Unlock order (2026-11-15, [Unification decision 63](Unification_Decisions_2026-10-03.md))

Developer: "some reordering is due, since some powers are too powerful to be a starting
power". A sect's powers unlock one at a time as it earns its share of religion points
(Religion.md, top block), **in slot order: slot 1, slot 2, then the wildcard**. The rule:
**a sect's first power is never a damage power, and the wildcard is always last.** So slot 1
is the pair-B power (buff or debuff) wherever pair A is damage, and stays the heal where pair
A is a heal:

| Sect | Slot 1 (first) | Slot 2 | Slot 3 (wildcard) |
|---|---|---|---|
| Antiquity | Embargo | Trespass | Friendly Fire |
| Renewal | Heal | Lifeline | Revive |
| Fortitude | Emergency Repairs | Ward Discharge | Fortify |
| Prosperity | Overtime | Bounty | Plenty |
| War | Bloodfury | Blood Levy | Blood Rain |
| Ash | Ashen Veil | Pyre | Walk the Pyre |
| Ruin | Sunder | Unmake | Seizure |
| Wrath | Final Hour | Spite | One Chain |

The **[A] / [B] / [★]** labels in the kits below name the counterpart PAIR (§3b), not the
slot. The casting hotkeys follow the slot. Runai sects are not reordered yet.

## 3b. The three actives are not three of anything — counterparts + a wildcard

**Every sect's kit is one power from each counterpart pair, plus a wildcard.**

| | Pair | Take exactly one |
|---|---|---|
| **A** | damage ↔ heal | an area that hurts, or an area that mends |
| **B** | buff ↔ debuff | an area that strengthens yours, or one that weakens theirs |
| **★** | wildcard | a PIVOT — see below |

No sect gets two heals, or two buffs, or a damage and a heal. The pairs exist so
that every sect answers a different half of the same question, and so that
reading one sect's kit tells you what it cannot do.

**The wildcard is the important slot.** It is not "the level III version of the
other two" and it is not a bigger number — it is the moment a match turns. Sew
Disorder turning a defence into an attacking mob, a fortress appearing where
there was open ground, an army that cannot be seen walking through a battle
line. If the third power could be described as "more of slot 1", it is not a
wildcard and the sect has effectively two powers.

A wildcard that merely restates a counterpart is the common failure: an
army-wide invulnerability in a sect whose Pair B is already an armour buff adds
nothing but magnitude.

### Why this pass exists

**Feraldis overruns Alanthor.** Aggression is Feraldis's whole identity and it
was winning uncontested, because the four Alanthor sects were built almost
entirely out of buffs and utility — Fortitude ran three buffs and no answer at
all. Alanthor is the defensive culture; defensive is not the same as passive,
and a sect that can only make its own units slightly better cannot punish an
attack that has already begun. The Alanthor kits below are meant to BITE BACK.

## 4. Alanthor cluster — the House of Vaelith

> **Named 2026-10-15:** in game text the four Alanthor sects are the
> **House of Vaelith** (`SectConfig.ClusterDisplayName`).

> **Rewritten 2026-10-15** (developer-agreed; mockup and lore in the
> "Alanthor Sect Codex"). **Reclamation is retired and replaced by
> Prosperity**; the Lorekeeper, Stone Warden, Golem Autark and Tinker are
> retired.
>
> **The magic is time.** Glow is condensed time, veilsteel stores it,
> veilstone is time frozen. Alanthor's sects work in the *past*: the record,
> rewind, stored charge, accelerated work. Player-facing text names what is on
> the map — no trade jargon, no places beyond the map.
>
> Each sect: three powers (A damage-or-heal / B buff-or-debuff / ★ wildcard,
> §3b), a sect building whose **standing effect** is the sect's passive, one
> research bought there, one **offensive unit (limit 20)** trained there, and
> one **unique hero** recruited there with abilities at hero levels 1 / 3 / 6.
> Power numbers follow the Spells.md §8 ladder; cooldowns are flat across
> levels except where stated.
>
> Every piece was checked against King Lexor's kit (King's Call, Liquid
> Courage, Life Cling, Honour thy Pledge) and against the rest of the cluster:
> each has a partner ("pairs with") and no two do the same job.

> **2026-11-07:** hero kits, level-10 abilities, auto-casting and hero stats are
> [Heroes.md](Heroes.md). Bloodletting no longer drops allies' HP.
> Sect line units: [Religion.md](Religion.md) §4.

### Sect of Antiquity — *the Registry*
Surveyors, engineers and bureaucrats who license every process and study the
Old Empire's artifacts. Their magic is recovered Vyrelin seals, lenses and
glow-engines.

**[A] Trespass** — enemies in the area take the damage band if they stand
inside your territory, half of it outside. Both players can see which applies.
**S / M / L**, damage cooldown, 3 s wind-up.

**[B] Embargo** — one enemy building stops training, research and income;
queue progress is kept. **Always single target**; lasts **20 / 30 / 40 s**.

**[★] Friendly Fire** — **30 % of the enemy units in the area** (2026-10-24,
developer: "must affect only 30% of the units in a radius"; picked by a
shuffle seeded from the cast, so every lockstep peer agrees) go mad for
**8 s / 20 s / until killed**. **A Heal cures them** (Renewal [A]). **S / M / L**. *(Reworked 2026-10-18, developer: "Units
targeted by friendly fire do not change ownership. They target each other and
become uncontrollable. I want the player to read it as 'my army committed
suicide' and not 'my army got conquered by the curse'.")*
- The units **keep their owner and colour** — they are never the curse's.
- Their owner **cannot control** them (player or AI) while it lasts.
- They **attack everyone near them, their own side included** (each other
  too) — **units and buildings, their own side's buildings too** — and
  everyone may attack them. **Only the caster's own units are spared**; the
  caster's allies go mad like anyone else (2026-10-19, developer: "Buildings
  and allies should not be spared").
- A frenzied unit wears a **red aura** while it lasts (`UnitCombatVfx`,
  `frenziedPrefab` — Lana `Area_generic_red`, copied to
  `Sects/Antiquity/Abilities/FriendlyFire/FriendlyFire_Aura.prefab`).
- Its cooldown is **longer** than the other wildcards' (the value is in
  `SpellLadder.FriendlyFireCooldown`; 2026-10-18 "dramatically increase",
  2026-10-19 "too much", brought down).
- Code: `SectDisordered` + `NotControllableTag`; TargetingSystem's rogue
  bucket and `CombatDamageHelper.Frenzied` let the hits through.

**[BUILDING] Reliquary** — while it stands, your sect powers recharge faster.
(Its old Scry / Lockout / Vision building actives are retired.)

**[RESEARCH] Cartography** — every territory you hold is **fully visible**
(2026-10-19; was "capturing a territory explores all of it"): live sight over
exactly the territory's ground, following its border and nothing outside it,
so enemy units inside it are seen. Shared with team-mates like any sight, and
counted as sight by the simulation (`FactionSight`, the sect-power aim rule).
When ownership is lost the territory falls back to explored fog. It does not
let units auto-acquire targets further than their own range. Code: the fog
grid stamps a per-territory cell mask (`FogOfWarManager` territory sight, fed
by `FogOfWarSystem`); `FactionSight.SeesHeldTerritory`.

**[UNIT] Artificer** — long-range anti-armour; a slow glow-lance. **Stasis
Bolt:** a target it hits is slowed (move and attack speed) for a few seconds.
Weak to cavalry and fast melee. Pairs with the Archivist and the Collector.

**[HERO] Archivist of Hours**
- **L1 Catalogued** — aura (M): slowed enemies near the Archivist take +20 %
  damage from every source.
- **L3 Stamp of Record** — one enemy unit or hero has every ability put on
  cooldown.
- **L6 Recall** — the Archivist and allies within S jump back to where they
  stood 5 s ago; position only, HP unchanged.

### Sect of Renewal — *the Hospices*
Healers of the poor; their magic is rewind — a mended wound is a body
returned to an earlier moment.

**[A] Heal** — restore **30 % / 40 % / 60 %** of max HP. **S / M / M**,
allied units and buildings. **It also cures Friendly Fire** on every unit it
reaches (2026-10-24, developer: "Healing spell removes Friendly fire").

**[B] Lifeline** — allies **take 50 % less damage** (2026-10-24) and cannot
drop below 1 HP for **6 / 12 / 12 s**; at
III survivors heal 25 % when it ends. **S / S / M**.

**[★] Revive** — your units that died in the area return at
**30 % / 40 % / 50 %** HP, at most **5 / 10 / 15**. **S / M / L**.
- **Everybody who fell since the match began** (2026-12-30, decision 158; it
  was the last 10 / 15 / 20 s). Whoever fell last returns first, and a death can
  be undone once.
- They return where they fell, on open ground beside whatever was built there
  since, as their side fields them now: in the dress of its culture, with all
  its research. They take their population, past the cap if need be.
- **Not:** heroes and the Caravan Master, who are trained again at the capital;
  and whoever was lent or belongs to something else (summoned soldiers,
  caravans and their soldiers, engines on walls, great units).
- **While the power is aimed, a green map shows where one's dead lie**, on the
  ground and on the minimap, the lighter the more
  ([Art_Direction.md § 6.3](Art_Direction.md)). Its owner alone sees it.
- The dead lie in a list on their side's bank (`Fallen`,
  `Sects/Renewal/Abilities/Revive/`), which a saved game keeps. The Surgeon's
  The Great Rewind draws on the same one ([Heroes.md § 3](Heroes.md)).

**[BUILDING] Mending Hall** — damaged units inside heal over time; while it
stands, your buildings slowly repair themselves out of combat.

**[RESEARCH] - none since 2026-11-29 (decision 125).** The Healing Ward is no longer researched: a Litharch that serves the Sect of Renewal has it (§1b). The text below describes the ward itself and stands; the research that unlocked it is retired.

*Was:* **[RESEARCH] Healing Ward** *(2026-11-18; was the Field Hospital, a 2 × 2 tent
that tore itself down after two minutes)* — Litharchs gain the **Healing
Ward**, developer: "Field hospital needs a long cooldown (shared amongst all
litharchs). Change it to Healing ward and make it a building that occupies 1
tile, using the same mechanics as the cleanse."
- **A one-cell building** (one build cell, [Build_Grid.md](Build_Grid.md)),
  planted where the Litharch aims, within the card's reach, **placed like a
  building** — ghost, grid, legality: [Build_Grid.md § Buildings raised by
  abilities](Build_Grid.md). It rises finished.
- **Never in Age 0** (developer, 2026-11-18: the Litharch has "no abilities on age 0"): the card carries `requiresAgeUp`, like Cleanse.
- **The research is what lets a Litharch CAST it** (developer, 2026-11-18:
  "make sure that it states clearly that the tech enables the litharch to
  cast the healing ward spell"); the tech's text says so.
- **It heals slowly, stands until destroyed, and breaks at one blow**
  (developer, 2026-11-18: "The healing ward heals slowly"; then "remove the
  45s duration for healing wards but reduce their HP to 1"): no lifetime; its
  HP is its building SO's (`RenewalHealingWard.asset`), set so a single hit
  destroys it.
- **It pulses like the Cleansing Ward** ([Territory_Claims.md
  §6.9.7](Territory_Claims.md)): it **pulses**, every `pulseSeconds`, each pulse healing every wounded
  allied unit (allies included, [Teams.md](Teams.md)) inside the card's radius
  by `healPerPulse` (`HealingWardSystem.asset`). Its HP, armour and sight are
  its building SO's (`RenewalHealingWard.asset`). Unlike the Cleansing Ward it
  is not the curse's preferred target and it decays on cursed ground like any
  building.
- **Each Litharch has its own cooldown** (the card's, `HealingWard.asset`;
  developer, 2026-11-18: "the cooldown can be per litharch (the shared one was
  for permanent wards)"). The faction-wide shared cooldown is gone with the
  permanent ward.
- **A team (a faction and its allies) may keep at most `capPerTeam` wards
  standing at once, and no two closer than `minSpacingMetres`
  (`HealingWardSystem.asset`, 2026-10-22)**: a cast past the cap or too close
  is refused and costs no cooldown. The AI used to stack the old hospitals
  into an instant-heal zone under an army that could not be killed.

**[UNIT] Scar Guard** — heavy melee shock. **Borrowed Breath:** more damage
the lower its HP. Weak to ranged focus fire. Pairs with the Surgeon and
Lifeline.

**[HERO] Surgeon**
- **L1 Cauterize** — aura (M): allies are immune to damage over time
  (burning, bleeding, cursed ground).
- **L3 Bloodletting** — allies within S above 35 % HP drop to 35 % (cannot
  kill) and gain +25 % attack speed for 10 s.
- **L6 Lancet** — one enemy bleeds for 10 s and cannot be healed or repaired
  while it bleeds.

### Sect of Fortitude — *the Wardens*
Keepers of walls, gates and watch-fires. Their walls are laced with
veilsteel that stores glow and releases it.

**[A] Ward Discharge** *(rule of 2026-11-15)* — "Upon cast on a building, this
building is warded for 5/8/12 minutes and has 1/3/8 charges. These charges
must be visible. I imagine them as wisps floating around the building. Every
time an enemy unit approaches, one of the wards detonates and damages all
enemy units in the vicinity. After the 5/8/12 minutes, the wards vanish."
So, by level: the ward lasts **5 / 8 / 12 min** and holds **1 / 3 / 8**
charges. Each time a hostile **unit** (never a building) comes within range
of the warded building (**S / M / L**, measured from the building) **one**
charge detonates, dealing the damage band to every hostile unit within that
same range; a short fixed gap separates two detonations, so one unit cannot
set off every charge at once. Charges not spent when the time runs out vanish.
Casting it again on a warded building refreshes it to the new cast's charges
and time — wards never stack. Cooldown **300 s**. The charges are **visible to
everyone who can see the building**: one wisp per remaining charge circles it
in the owner's colour, a wisp bursts as its charge detonates, and the rest
vanish when the ward ends. This replaces the 1 / 4 / 8 pulses fired
3 / 2 / 1 s apart with a 5-minute fade at every level.

**[B] Emergency Repairs** — buildings gain **+100 % max HP** (current HP rises
by the same amount) for 15 s; at III they reflect 20 % of melee damage.
**Single / S / M**.

**[★] Fortify** — raise a permanent, complete **Tower / Fortification /
Fortress** at a point on legal build ground. Cooldown **120 / 300 / 600 s**
(climbs with level to stop Fortress spam). **2026-11-15 (developer: "Fortify buildings are HUGE! rescale, but keep a 4x4 footprint"): every level stands on a 4 x 4-cell (8 m) footprint, and the three prefabs carry a root scale that draws their 15 m kit plinth on exactly those 8 m (buildings are no longer scaled to their footprint at spawn, which is what left them at kit size). The 3 x 3 text below is superseded.** Placed like a building — ghost,
grid, legality: [Build_Grid.md § Buildings raised by abilities](Build_Grid.md). **Every level stands on the same
3 × 3-cell footprint (2026-11-11, developer: "Fortify should always have a
3x3 footprint")** — the level buys height, walls and firepower, never ground:
a galleried round tower, then a battlemented bastion round such a tower, then a small
four-turret keep, all inside one 6 m square (`footprintCells` on the three
SOs, `Renewal_Tower` / `Renewal_Fortification` / `Renewal_Fortress` in
`Sects/Renewal/Abilities/RaiseAnew/` — the folder predates the power's move
to Fortitude). Their art is nested Synty castle-kit prefabs on a 15 m kit plinth (drawn at 0.4, the detail scale of the other Alanthor buildings)
(`Art/Renewal_*_Age_0.prefab`), authored by
`Editor/PrefabAuthoring/FortifyKitAuthor.cs` (`Waning Border > Art > Author
Fortify Art (3x3)`); stats are on the SOs.

**[BUILDING] Stonehold** — a windowless blockhouse that blocks paths; while it
stands, garrisoned walls and towers gain range and damage (**Arrow Slits**).

**[RESEARCH] Deep Foundations** — walls, towers and gates cost less and build
faster.

**[UNIT] Sallyguard** — anti-siege striker with a veilsteel halberd.
**Stored Strike:** charges while out of combat; the first blow afterwards
deals double. Bonus damage against siege. Weak to archers. Pairs with the
Warden.

**[HERO] Warden**
- **L1 Drillmaster** — aura (M): Sallyguards charge Stored Strike twice as
  fast.
- **L3 Sally Forth** — allies within M gain move speed for 8 s; nearby
  Sallyguards are fully charged at once.
- **L6 Challenge** — enemies within S, siege included, must attack the Warden
  for 6 s (a taunt; no invulnerability).

### Sect of Prosperity — *the Guild*
Alanthor's workshops and counting rooms. Vyrelin engines fed glow make time
run faster inside a workshop.

> **Reworked 2026-11-10 (developer; [Unification decision 47](Unification_Decisions_2026-10-03.md)).**
> Bounty is a buy-out, not a strike; Overtime is an area; Plenty raises a
> capturable Counting House; the Collector is the Bounty Hunter; the Treasury
> pays less. The text below is the rule.
> **2026-12-30 (developer; [decision 155](Unification_Decisions_2026-10-03.md)):** the
> Guildmaster is a new man with new skills.

**Bounty (the sect's signature; reworked 2026-11-15, [decision 59](Unification_Decisions_2026-10-03.md)).**
Developer: "instantly wiping out an army is not fun"; "units that die pay YOU half
their cost, not the owner". Every hostile **unit** it reaches takes **40 %** of its
maximum health as true damage and is **marked for 10 s**; a marked unit that dies
in that window — to the strike or to anything after it — pays **the caster half its
cost**. Nothing dies outright unless the strike finishes it. Heroes are immune; a
ward or an invulnerability that would stop the damage stops it; curse units have no
cost and pay nothing (`ProsperityBounty`, whose constants hold the shares and the
window).

**[A] Bounty** — Bounty in a circle of **8 / 12 / 15 m** by chapel level (smaller than
the sect ladder's Small / Medium / Large), cooldown **90 s**.

**[B] Overtime** — every one of your buildings in an area (Small / Medium /
Large by chapel level) trains, researches and produces **50 % / 75 % / 100 %**
faster for 20 s; an extractor's income rises by the same share.

**[★] Plenty** — raises a **Counting House** at the aimed point, snapped to
the build grid on ground a building could stand on. It trickles income to
whoever holds it, slowly: **I** supplies and iron; **II** supplies, iron and
veilstone, more of each; **III** all three, more again, and religion points.
It is **captured like a monument** (any unit in its ring for the capture time
takes it; hostile sides in the ring at once freeze it) and cannot be attacked.
The cooldown climbs like Fortify's: long, longer at each level. **A player holds
at most 5** (captured ones count; Plenty raises none past the cap and costs no
cooldown). Cap, rates, ring and capture time on `CountingHouse.asset`.
Placed like a building, exactly on its ghost — never moved to a nearby spot:
[Build_Grid.md § Buildings raised by abilities](Build_Grid.md).

**[BUILDING] Treasury** — while it stands, your extractors earn more
(`AlanthorSectEconomy.TreasuryIncomeBonus`, 15 % since 2026-11-10).

**[RESEARCH] Charter of Works** — extractors cost less to build and to level.

**[UNIT] Bounty Hunter** (id `Sect_Collector`, renamed from the Collector) —
fast melee, the fastest Alanthor infantry. **Bounty:** every **30 s** it
casts Bounty on one hostile unit near it **with less HP than the hunter has**
(`BountyHunterTrait`) — a single strike of **60 %** of that unit's maximum health,
marked like the power's (decision 59). Weak to heavy infantry. Pairs with the Artificer and
the Guildmaster.

**[HERO] Guildmaster** — a merchant who goes to war to do business, the firm's
strongroom on his back. He turns a battlefield into profit and keeps his soldiers
going ([Art_Direction.md § 6.16](Art_Direction.md): how he looks, and what his gold tells).
- **L1 Largesse** — he throws a handful of coins, 12 m far. Enemies within **Medium**
  of where they fall drop what they are doing and go for them for **2 s**; then
  they go on with what they were told. Of two throws the last one counts. Nobody
  goes who cannot: who stands on a wall, serves an engine there, flies, or is Ascended.
- **L3 Bounty** — always on: every enemy unit that dies within **Medium** of him pays
  his player **a quarter of what it cost**, whoever struck it. Supplies from
  level 3, iron too from level 6, veilstone too from level 10. What cost nothing
  (summoned soldiers, the curse's creatures) pays nothing. Not the sect's Bounty
  above: it strikes nobody and marks nobody, and a unit that power has marked pays both.
- **L6 Restock** — his side's units within **Medium**, he among them, get **30 health**
  back and are rid of everything an enemy has put on them: slowness, bleeding,
  fire, marks, chains, a taunt, blindness, frozen cooldowns, Friendly Fire, coins
  of another Guildmaster.
- **L10 Seize** — he opens the vault, and the **20 enemy soldiers** nearest to him within
  **Large** are his player's for good, with the health they have. What their weapons
  and armour are worth goes by his player's research from then on. They may go past
  the population cap. Not for sale: heroes, great units, the
  curse's creatures, Workers and Scouts, caravans and their guards, summoned
  soldiers, and who stands on a wall. With nobody there to buy it costs nothing.

---

## 5. Runai cluster

### Sect of Silence — *the hush*
Identity: denial and tempo.

**[ACTIVE] Hush**
- **I** — **Single target** building cannot train or research for 20 s.
- **II** — Buildings in a **small** area are silenced for 20 s.
- **III** — **Medium** area, 30 s.

**[ACTIVE] Entomb**
- **I** — **Single target** unit is sealed for 5 s: untargetable, immobile, deals no damage.
- **II** — Units in a **small** area sealed 8 s.
- **III** — **Small** area, 8 s; on release they are Marked (+25 % damage taken) for 15 s.

**[ACTIVE] Whisper-Wind**
- **I** — Allies in a **small** area move 20 % faster for 8 s.
- **II** — **Medium** area, 12 s.
- **III** — **Large** area, 12 s, and they ignore terrain slow.

**[PASSIVE] Steadfast Vigil** — your units gain +3 armor while holding position.

**[BUILDING] Hush Vault** — a sunken stone cell. Enemy sect powers cast within its
footprint cost their caster extra cooldown. **Limit 5.**

**[UNIT] Archivist Adept** — caster that suppresses enemy abilities within a
small radius around itself. **Up to 5.**

**[RESEARCH] Quiet Roads** — your units move 15 % faster while out of combat.

### Sect of Justice — *the tribunal*
Identity: retribution.

**[ACTIVE] Eye of the Law**
- **I** — Reveal a **medium** area for 10 s.
- **II** — Reveal a **large** area for 10 s; stealth is revealed too.
- **III** — Reveal a **large** area for 25 s; revealed units are Marked.

**[ACTIVE] Sentence**
- **I** — **Single target** takes 120 true damage after a 3 s telegraph.
- **II** — **Small** area, 90 true damage.
- **III** — **Medium** area, 80 true damage; survivors Marked for 30 s.

**[ACTIVE] Writ of Blood**
- **I** — Enemies in a **small** area that have killed your units take +50 % damage for 10 s.
- **II** — **Medium** area, 20 s.
- **III** — **Large** area, 20 s, and they are slowed 30 %.

**[PASSIVE] Marked for Sentence** — anything that kills one of your units takes
+25 % damage from your army until it dies.

**[BUILDING] Tribunal** — a raised court platform. Marked enemies that die anywhere on
the map refund a little of the Tribunal's research cost. **Limit 5.**

**[UNIT] Judicator** — executioner dealing heavy bonus damage to Marked
targets. **Up to 5.**

**[RESEARCH] Writ of Law** — Marked lasts twice as long and spreads to enemies
near the marked target.

### Sect of Veneration — *the choir*
Identity: escalating offense.

**[ACTIVE] Litany**
- **I** — Allies in a **small** area gain +20 % damage for 10 s.
- **II** — **Medium** area, 15 s.
- **III** — **Large** area, 15 s, +50 % damage.

**[ACTIVE] Crystal Communion**
- **I** — Allies in a **small** area gain +15 % damage reduction for 15 s.
- **II** — **Medium** area, 20 s, +25 %.
- **III** — **Large** area, 20 s, +25 % reduction and +25 % move speed.

**[ACTIVE] Ascend**
- **I** — **Single target** ally gains +1 veterancy rank.
- **II** — Allies in a **small** area gain +1 rank.
- **III** — Allies in a **medium** area gain +1 rank.

**[PASSIVE] Fervor** — each of your unit's kills grants a stacking +2 % damage
and attack rate, capping at **+20 %**.

**[BUILDING] Choir Hall** — a resonating hall. Friendly units passing through gain a
short Fervor bonus. **Limit 5.**

**[UNIT] Vault Keeper** — elite guard that doubles Fervor stacking for nearby
allies. **Up to 5.**

**[RESEARCH] Rite of Ascension** — your units gain veterancy 50 % faster.

### Sect of Witness — *the open eye*
Identity: vision.

**[ACTIVE] Spy Network** — *the eye opens one lid at a time*
**Single target.** Turn one enemy unit into an unwitting spy: you see everything
it sees, and it does not know. The network then **spreads on its own** — an
enemy that spends **3 s** near a spy becomes a spy too, and can in turn infect
others.

- **I** — Spies last 45 s. Cascade needs 3 s of proximity.
- **II** — Spies last 90 s, and the cascade reaches further.
- **III** — Spies last **until they die**, and the cascade is faster.

> This is the sect's engine, not its payoff. Seeded into a marching army it can
> quietly become total vision; seeded into a lone scout it dies with the scout.
> The player chooses where to plant it and then lives with how the enemy moves —
> the sect's information is EARNED by the opponent's own behaviour rather than
> bought with a cast.
>
> It replaces a flat map-wide reveal, which handed the same total information
> for one button and made the choice of where to look meaningless.

**[ACTIVE · B] Blinding Glare**
- **I** — Enemies in a **small** area lose all vision for 8 s.
- **II** — **Medium** area, 12 s.
- **III** — **Large** area, 12 s, and they cannot use abilities.

**[ACTIVE · ★ WILDCARD] Nowhere to Hide**
Every enemy unit **you can currently see** takes damage at once, anywhere on the
map. Its reach is not a radius — it is however much of the enemy army you have
managed to reveal.

- **I** — 20 damage to every revealed enemy.
- **II** — 30, and it also strikes revealed buildings.
- **III** — 40: enough to finish a wounded army outright.

> Map-wide is the lowest band on the ladder per victim, because the victim
> count has no ceiling. It used to deal 60 / 110 / 200, which deleted any
> revealed army outright rather than finishing a wounded one.

> The pivot, and the reason Spy Network is worth planting. A Witness player who
> has done nothing gets a weak map-wide tickle; one whose spy network has
> cascaded through a whole army deletes it from across the map. The power is
> a MULTIPLIER ON PREPARATION, which is what makes it a wildcard rather than a
> damage spell — and Witness's Pair A is satisfied by it, the one sect where
> the wildcard and the damage counterpart are deliberately the same power.

> **Foresight and Watcher's Mark are cut.** Both were plain reveals, and Spy
> Network is a better version of the same idea: it reveals by spreading rather
> than by paying.

**[PASSIVE] All-Seeing** — your Scouts gain +50 % vision; every other unit gains
+2 m.

**[BUILDING] Glass Spire** — a thin mirrored tower. It sees further than any other
building and cannot be built inside another Glass Spire's sight radius. **Limit 5.**

**[UNIT] Glassmark Arcanist** — caster granting permanent vision over the ground
it stands on. **Up to 5.**

**[RESEARCH] The Long Watch** — explored terrain never returns to fog; enemy
buildings stay visible once seen.

---

## 6. Feraldis cluster — the Burning Hours

Rewritten 2026-12-27 ([decision 142](Unification_Decisions_2026-10-03.md)). One frame for all four,
as for Alanthor: three powers (never damage first, the wildcard last), one building a player that
needs a standing Temple, one research, one unit (20 at most), one ward and one hero. **What the
building does while it stands is the sect's passive; there is no other.** Its numbers, the
research's and the unit traits' are on `Sects/Cultures/Feraldis/FeraldisSects.asset`, prices and
health on each SO. Rules in `FeraldisSects.cs` and `FeraldisSectSystem.cs`.

**Each building costs what one of the Alanthor's four costs** (2026-12-30, decision 156): the
Ruinworks as the Stonehold, the Muster Yard as the Reliquary, the Chain Altar as the Treasury, the
Ash Pyre as the Mending Hall. Whoever changes a price on one side changes it on the other.

| Sect | In one line | Weak at |
|---|---|---|
| **War** | Slaves and Thralls keep the great units on their feet | taking a base |
| **Ash** | makes fire safe for you and nobody else | open ground without fuel or blood |
| **Ruin** | takes bases, or takes them over | fighting an army in the field |
| **Wrath** | gets stronger as your own fall | a fight you are already winning |

**What is built:** buildings, their effects, research, units, powers and wards. **Still to build:** the
heroes. The powers' numbers are in `SectLeverEffects.Feraldis.cs`, what they do in
`SectActivePowerSystem.Feraldis.cs`, `FeraldisSectSystem.cs` and `SeizureSystem.cs`; what they look
like while they last, burning ground included, in `FeraldisSectsVfx.cs`.

### Sect of War — *the muster*

| | Power | Level I / II / III | Cooldown |
|---|---|---|---|
| 1 | **Bloodfury**  | allies do 25 % more damage for 8 / 12 / 12 s in S / M / L; at III also +5 armour. Giants under it burn no Glow | 60 s |
| 2 | **Blood Levy** | your units mend 20 / 30 / 40 % of their health in S / M / L. Each **giant** mended costs the life of one Slave or Thrall in the circle; with none there, it is not mended | 60 s |
| 3 | **Blood Rain**  | leaves blood in S / M / L; every unit on the map attacks 5 / 10 / 15 % faster and nobody can cast, for 10 / 20 / 30 s | 150 s |

**[BUILDING] Muster Yard** — while it stands, rituals and revivals cost fewer lives, rounded up.

**[UNIT] Warbreaker** — heavy infantry that does more damage for each ally close to it, up to a limit.

**[RESEARCH] Endless Muster** — each hall trains the first two Thralls in its queue at once. Queue
length is unchanged.

### Sect of Ash — *the burning ground*

| | Power | Level I / II / III | Cooldown |
|---|---|---|---|
| 1 | **Ashen Veil**  | shots into the smoke miss 30 / 30 / 50 % of the time for 10 / 15 / 15 s in S / M / L | 60 s |
| 2 | **Pyre**  | the ground burns for 15 / 30 / 30 s in S / M / L, 6 damage a second to everyone in it | 75 s |
| 3 | **Walk the Pyre** | your units in S / M / L cannot be hurt by fire for 10 / 15 / 20 s, and mend 6 health a second while they stand in it | 120 s |

Smoke hides units from arrows and bolts, whoever shoots them. It does not stop siege shots or blasts,
and buildings are too large to miss.

Pyre II and III no longer block the way: burning ground that some may enter and others may
not would need a path of its own for every player.

**[BUILDING] Ash Pyre** — while it stands, fire does less damage to its owner's units, and their
giants **drink burning blood** as if it did not burn. Enemy units close to its walls lose health in
its heat. Heat is not burning ground: it lights nothing and spares its owner.

**[UNIT] Ashblade** — fast swordsman. Whoever it strikes burns for a few seconds. The victim burns,
not the ground, so it lights no blood.

**[RESEARCH] Everburning** — its owner's fires (burning ground, burning blood, an Ashblade's burn) last
longer and hurt more, their own units included ([Fire.md § 3](Fire.md#3-standing-in-fire)).

### Sect of Ruin — *the unmakers*

| | Power | Level I / II / III | Cooldown |
|---|---|---|---|
| 1 | **Sunder**  | enemy buildings lose all armour for 20 s: one / S / M; at III they also take half again as much from siege | 60 s |
| 2 | **Unmake**  | one enemy building loses 40 / 60 / 80 % of the health it has left; at III others within S lose 25 % | 75 s |
| 3 | **Seizure** | one enemy building at or below 25 / 35 / 50 % health becomes yours | 120 s |

**Sunder opens a building to arrows.** Most buildings have armour against arrows alone, so archers
are what gains by it; torches and siege do no more than before, except siege at III.

**Seizure, in full:**

- **Never** a capital, landmark, Temple, sect building, wall, gate, wall tower, emplacement or
  building site: what a player can have only once, and what is part of a wall.
- It comes with the share of its health it has left. Orders in it are cancelled and refunded to the old owner;
  whoever is inside is put out.
- A tower shoots for you, a house gives you its population, an extractor pays you. **It
  trains, researches and levels nothing**, unless you could build it yourself.
- **It has to be held.** On ground that is not yours it stands for 60 s. If the territory is
  yours by then it stays, otherwise it falls and pays you the usual raze bounty.
- A seized Feraldis hall takes its giant down with it, as any lost hall does.

**[BUILDING] Ruinworks** — while it stands, its owner's units do more damage to buildings, torches
included. Walls still fall only to siege.

**[UNIT] Nullblade** — ignores a building's armour, and does extra damage to buildings.

**[RESEARCH] Debris** — an enemy building that falls to you bursts: damage to the enemy units close to
its walls, and a share of its full health to the enemy buildings beside it. A building bursts once, so a
chain ends. Walls neither burst nor are hurt by it, sites do not burst, and the one Fortress takes of
it what it takes of any siege.

### Sect of Wrath — *the forsaken*

| | Power | Level I / II / III | Cooldown |
|---|---|---|---|
| 1 | **Final Hour** | allies in S / M / L cannot fall below 1 health for **12 / 15 / 15 s**. Whoever is under 10 % when it ends dies and bursts for 60 damage within S; at III the bursts leave blood | 60 s |
| 2 | **Spite**  | the damage a group has dealt this match is shared out among it, 120 a head at most, in S / M / L | 75 s |
| 3 | **One Chain** | enemies in S / M / L are chained for 8 / 10 / 12 s: 30 % of what one suffers, each of the others suffers too, 60 a head at most in all | 120 s |

- **Final Hour was 12 / 20 / 20 s.** Twenty seconds in sixty breaks the ladder's own limit of
  a quarter of the time for anything that stops death.
- **Harm that came through a chain never runs on through a chain**, neither the power's nor
  the Chaincaster's.

> **Spite, worked example (canon):** five units stand inside, and between them they have dealt 200
> damage this match. The pool is 200, split five ways: **each takes 40**, also when one veteran did
> all of it. Levels scale the area only.

**[BUILDING] Chain Altar** — while it stands, each of its owner's units an enemy kills raises the
damage of their whole army, up to a limit. All of it is lost some seconds after the last death.
Sacrifices and their own fire do not count, and the anger falls with the altar.

**[UNIT] Chaincaster** — roots an enemy now and then, never a hero or a giant, and part of its damage
passes to the enemies nearest its target. What came through a chain never runs on.

**[RESEARCH] Blood Debt** — when an enemy kills one of your units, its full health is **shared out**
among your wounded near it, so a death never gives back more than was lost.

### The wards of the four *(built 2026-12-27)*

| Ward | What it does |
|---|---|
| **War Drum** (War) | allies in it attack 10 % faster |
| **Ember Ward** (Ash) | enemy units in it take 3 damage a pulse. It is no fire and lights nothing |
| **Rust Ward** (Ruin) | enemy buildings in it cannot be repaired, by Workers, wards or powers |
| **Grudge Ward** (Wrath) | an enemy that kills one of your units in it takes 40 damage |

They are planted, capped and broken like every other ward (§ 1b), and the numbers are on
`SectWardSystem.asset`. Settled while building them:

- **Circles do not add up.** However many overlap, a unit hears one drum, feels one ember and answers
  to one grudge. A drum beside another boost to attack speed: the stronger of the two counts.
- **The drum speeds up blows and shots**, of every allied unit in the circle, great units included.
- **Ember and grudge damage goes through armour.** It never spreads and lights neither blood nor fuel.
- **A building is in a Rust Ward's circle when its walls reach into it.** Nothing mends it there:
  Workers (their order ends, and the player is told why), Repair Wards, repairing powers and the
  repair a building does by itself. A building site still goes up. A keystone can still be rebuilt on its rubble.
- **Only a unit answers to a Grudge Ward**, and only for a kill by its own hand. Nobody answers for a
  power, a fire, a tower or another ward.

Rules: `FeraldisWards.cs`.

### The heroes of the four

They cost what every sect hero costs: religion points, 300 / 200 / 150 and 3 population.
**Below level 10 every ability casts itself**, as all heroes' do. Their health, damage and armour are on
their unit SOs, what each ability does on its card (`Sects/<Sect>/Units/<Hero>/`).

| Hero | Level 1 | Level 3 | Level 6 |
|---|---|---|---|
| **Drovemaster** | **Whip Hand:** Thralls within M do 25 % more damage *(always on)* | **Come to Heel:** Thralls in sight run to him, 40 % faster for 6 s. *With an enemy in sight; 45 s* | **Up Again:** the next giant to fall within M rises at once with 25 % health. *120 s* |
| **Cinderwife** | **Coalbearer:** she cannot be hurt by fire, and fire within M of her does 50 % more to enemies *(always on)* | **Furrow:** a burning line, 15 m long, for 8 s. *At three or more enemies, never over your own units; 45 s* | **Kindle:** blood within S of her target catches, **and only there**. *With an enemy standing in blood; 60 s* |
| **Wrecker** | **Loose Stones:** enemy buildings within M lose half their armour *(always on)* | **Stay Down:** a blow that stops a building for 20 s: no shots, no training. *At the nearest enemy building in reach; 45 s* | **Breach:** pulls down one wall section within S. *60 s* |
| **Penitent** | **Open Wounds:** up to 40 % more damage as his health falls *(always on)* | **Take It On:** takes half of what a giant or hero within M suffers, for 8 s. *When one falls below half health; 45 s* | **Give Back:** one enemy takes all the damage he suffered in the last 10 s, 240 at most. *When he has suffered 120; 60 s* |

Two of these need a word in other rules: **Kindle** is the one fire that does not light all
blood on the map (Fire.md § 4), and **Coalbearer** and **Walk the Pyre** are the first to
grant fire immunity (Fire.md § 3).

**Level 10, the game enders.**

Cast by hand, anywhere on the map, with the same long cooldown as the others'.

| Hero | Ability | Why it can end a game |
|---|---|---|
| **Drovemaster** | **The Last Levy:** up to 60 of your Slaves take up arms as Warbreakers for 60 s, wherever they work. **Those still alive at the end die.** | an army from nothing, paid for with your whole economy |
| **Cinderwife** | **The World Alight:** every enemy unit on the map burns for 120 damage over 20 s, and all blood catches | kills most common soldiers and leaves the rest half dead |
| **Wrecker** | **Let It Fall:** within L of a point, every enemy building crumbles to nothing over 6 s. Capital, landmark and Temple lose half the health they have left | takes the heart out of a base, walls included |
| **Penitent** | **The Full Account:** all damage enemies did to you in the last 60 s is paid back to those who did it, each what it did, 400 at most | wipes out the army that is beating you, and does nothing against one that is not |

Settled while building them:

- **Come to Heel** (drafted as The Call, a name the Runai already use) **brings only Thralls that are not already with him**, and they fight whoever they meet on
  the way.
- **Up Again answers the death itself.** The giant never counts as fallen: nobody is paid for it and its
  building does not call for a revival. One that falls because its building fell stays down.
- **The Last Levy takes the nearest 60 Slaves.** They leave their work, count as temporary soldiers
  (no experience for whoever kills them, no ground claimed) and do not take a Warbreaker's place in the
  limit. A computer player calls it with 20 Slaves or more.
- **Coalbearer** counts for burning ground, units alight and buildings on fire, whoever lit them.
- **Kindle waits until more enemies than own soldiers would burn.** The World Alight lights the blood
  with Kindle's fire, and it burns your own units as well; the 120 damage strikes only enemies.
- **Stay Down** also halts research. Income goes on. It passes over walls, sites and whatever is stopped already.
- **Let It Fall** pays the Wrecker's player for what falls. A keystone's half is of the health it has when he casts.
- **Take It On** also carries what fire and poison do. Health a giant burned for Glow is no wound.
- **Give Back** goes to whoever struck him last if he still sees it, else to the nearest enemy.
- **The Full Account** counts blows and shots against units and buildings, not powers or fire, and only
  while he lives. Towers pay too. Its damage goes through armour. A computer player waits for 1,500 owed.

Rules: `FeraldisHeroes.cs`, `FeraldisHeroSystem.cs`; the waits and limits above on `FeraldisSects.asset`.

---

## 6b. Set passives (2026-10-15)

Religion.md §3.3 says when a set is complete. What each does:

| Set | Passive | Effect |
|---|---|---|
| All 4 Alanthor sects | **Sovereign Hour** | Inside your territory your units attack 15 % faster and enemy units move 10 % slower |
| All 4 Feraldis sects | **The Breaking Hour** | When an enemy building or a curse node falls to you, your units within L of it attack and move 20 % faster for 15 s |
| All 4 Runai sects | **Foreknown** | Hostile sect powers aimed at your units or buildings take twice as long to wind up |
| Two of each cluster | **Concord** | Every power of your six sects is cast one level higher, up to III |

Runai's was drafted against that cluster's old kits and may move when it gets its pass.

## 7. Implementation delta

What the code does today vs. this document:

| Area | Code today | This doc |
|---|---|---|
| Radii | bespoke per power (4–28 m) | four fixed radii |
| Power level | tracks the purchasable Active-Power lever | tracks Temple upgrades **since adoption** |
| Chapel aura | **Done (2026-09-27).** The aura table is emptied: `SectLeverEffects.AuraOf` returns no aura (radius 0) for every sect, and the sect tooltips describe the building instead of an aura. `SectBuildingLeverSystem.cs` is now a no-op and is waiting to be deleted | **no aura** unless a Passive/Research says so |
| Actives | 3 per sect, shipped | same shape, new effects; several need new `SectActivePowerKind`s (hostile-conversion, building shutdown, tower-raising, veil/untargetable, flat-armor buff, invulnerability, armor-strip, reveal-until-death, node over-yield, influence burst, map-wide attack-speed, map-wide silence, blood-pool deposit, training-cost discount, training-speed boost) |
| Unit | 12 factories exist, no meshes | unchanged roster, capped at 5, **trained at the sect building** (not the Temple), authored mesh required |
| Research | none | 12 new techs, one per sect, bought at the sect building |
| Sect building | 1 of 12 exists (Reliquary) | 12 buildings, **limit 5 each**, authored mesh; each trains its sect's unit and sells its sect's research |
