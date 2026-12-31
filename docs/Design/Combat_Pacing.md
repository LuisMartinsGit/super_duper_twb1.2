# Combat Pacing — the Meta Ladder & Counter System

Canonical source for **match pacing**: which unit compositions define each
phase of a match, which units counter which, and the wall-siege rule.

> **Data lives on the SOs (2026-10-03, [Unification decisions](Unification_Decisions_2026-10-03.md)).**
> This doc owns the RELATIONSHIPS — who counters whom, which tags a unit
> must carry, how armour classes are ordered and why. The NUMBERS (every
> `bonusVsTags` amount, armour value, damage, range and line of sight) live
> on the unit and building SOs under `Assets/GameData/TechTree/`, and on a
> numeric conflict the SO wins. Read them in the generated calculator
> (`tools/calculator/TechTree.html`, built from the SOs by
> `tools/gen_calculator.py`). Change a relationship here first; change a
> number on the SO.

The game has only two ages ([Overview.md](Overview.md) — Age 0 and the
cultured Age 1, progression via building levels L1-L3). The match still
moves through **five meta beats**; the later beats are keyed to building
levels and the endgame loop, not to further ages.

---

## The five meta beats

| Beat | Keyed to | Defining meta |
|------|----------|---------------|
| **0 — Skirmish** | Age 0 | **A melee age**: spearmen and workers. Ranged is an Age-1 unlock (2026-08-11 — the Age-0 archer rush was uncounterable and ended matches by minute 15), so the age is about spear lines, map reading, and the economy race to age-up. **The race is SHORT by design: median age-up lands at 3-6 minutes depending on difficulty (2026-08-29) — Age 0 is a prologue, not a third of the match.** |
| **1 — Lines** | Age-up, buildings L1-L2 | The bow arrives: archers and crossbowmen enter alongside swordsmen (the Archery Range unlocks at era 2) and beat the Age-0 comps. Walls appear: **walls keep you mostly safe — only siege units can attack wall pieces** (see The Wall Rule below). |
| **2 — Maneuver** | Buildings L2-L3 | Early cavalry wins every open encounter **except against spearmen**. Massed bows rule the field, urging the advent of the cataphract. Early siege cracks hard targets (the Ram) and brings area damage (Trebuchet). |
| **3 — Game-enders** | L3 + the veterancy / equipment tiers its levels grant (decision 53) | Bows and cataphracts answer almost everything. The triangle closes: **cavalry counters bows; crossbowmen counter cataphracts and armour; spearmen still counter cavalry**. |
| **4 — The Shardroot** | Endgame loop | The match revolves around escorting religious units to wells and holding the Shardroot — see [Curse_And_Shardroot.md](Curse_And_Shardroot.md). Armies exist to screen ritualists and break enemy holds. |

Pacing is therefore tuned through **building-upgrade timing and cost** — each
beat transition is a level gate, not a stat patch.

---

## Combat model (context)

Damage is AoE4-style (`CombatModifiers.CalculateFinalDamage`):

```
final = max(1, baseDamage - flatArmor) + bonusVsTags
```

The old damage-type x armor-type multiplier matrix is **retired** (UI
counter-hints only). All hard counters live in per-unit `bonusVsTags`
entries — flat bonus damage vs a target tag, added **after** armor and
ignoring it. Tags: Infantry, Cavalry, Ranged, Siege, Heavy, Light,
Building, Worker, Religious, Ship.

### Buildings support armies; they do not replace them (2026-10-07)

Developer: "building attack value is too high and towers melt through any
army — rebalance in favour of armies." A capital or a tower is a deterrent
that makes a small raid costly; it must never out-damage the army sent to
take it. The rule the SOs follow: a fully levelled Fortress or Watch Tower
deals no more damage per second than a handful of line infantry, and hits
few targets at once. The Fortress, Watch Tower (all levels) and Renewal's
raised defences were cut to fit on 2026-10-07; the values are on their SOs
and in `tools/calculator/TechTree.html`.

### Fortifications cost real money (2026-10-07)

Developer: "increase fortification prices". With 100,000-unit banks a stone
wall cost next to nothing. Every fortification's price was doubled on its SO
(wall hub and module, palisade hub and module, gate, wall tower, Watch Tower
and its level-ups, both emplacements). And the extractors' level-ups pay less:
each level's gain over level 1 was halved on the slot-income ladders (Guild,
Mine, Gatherer's Hut, Veilstone Mine) and the Trading Outpost's trade-rate
ladder, so levelling is a modest step, not a doubling.

### Flanking (2026-10-04)

**A melee hit that lands on a unit's side or back deals more damage.** The
rule applies to everyone alike: players, the AI and the curse's own units.

- **Arcs are the DEFENDER's.** The defender's facing is its current yaw (the
  way its model points, XZ only). The hit's direction is the line from the
  defender to the attacker. Inside the **front arc** — within
  `frontArcHalfAngleDegrees` either side of the facing, boundary included —
  the hit is a normal hit. Anywhere outside it is a **flank hit**.
- **Side and rear are one arc with one bonus.** There is no separate "rear
  attack" tier: a blow from the side and a blow from directly behind both
  multiply by `flankDamageMultiplier`. Both values are named fields on
  `MeleeCombatSystem.asset` (beside `Systems/Combat/Attacks/MeleeCombatSystem.cs`);
  this doc does not restate them.
- **Melee only.** Only a contact swing resolved by `MeleeCombatSystem` can
  flank. Arrows, bolts and every projectile, splash, spell, ability, bleed,
  burn, damage over time and the Godsplinter's ram never do. Riders
  that are computed FROM the swing (the Shardbound cleave share, the
  Bloodletter whirl) carry the swing's flanked number with them; they do not
  test an arc of their own.
- **Only units can be flanked.** A building has no facing: buildings, wall
  hubs, segments, gates and towers, curse nodes and every other structure
  always take a front hit.
- **Facing is real and turns at a finite rate.** A unit swinging at its own
  target turns toward that target (at the shared unit turn rate); a moving
  unit faces where it walks. So a unit already locked in front of one enemy
  keeps its back to a second one for as long as that fight lasts, and a
  fleeing unit shows its back to everyone chasing it. A unit that turns to
  answer a flanker closes its own flank within a fraction of a second — the
  bonus rewards attacking an engaged or retreating unit, not merely walking
  around an idle one.
- **Where it sits in the damage math.** Flanking is a multiplier on the
  post-armour total, on the same layer as the height and veilstone/frenzy
  multipliers:

  ```
  final = max(1, round( (max(1, base - armour) + bonusVsTags)
                         x height x veilstone/frenzy x flank ))
  ```

  It therefore scales the `bonusVsTags` counter damage too, and armour is
  subtracted once, before it — armour is never "flanked around". Everything
  that already came after the formula still comes after it, unchanged:
  on-hit bonus damage riders, the target's damage-taken multiplier (Liquid
  Courage), then the shield.
- **Measured.** Every melee hit and every flank hit is counted per attacking
  faction per minute in the match metrics (`Metrics_Combat.csv`, columns
  `meleeHits` / `flankHits`), so a headless batch can read how often the rule
  fires. Nothing is logged per hit.

### A swing is finished where it started (2026-11-13)

A melee unit attacks standing still. Once a swing has started — the target
was in reach and the unit's cooldown was ready — the hit lands and the unit
stays planted for the **swing window** (`swingCommitSeconds` on
`MeleeCombatSystem.asset`, never longer than the unit's own attack cooldown),
even if the target steps out of reach meanwhile. Only when the window has run
does the unit chase again, and its next swing needs the target back in reach.

- **Why.** A target walking away used to pull the attacker after it in the
  middle of its swing: the unit slid along the ground playing the attack
  animation. The swing is now a commitment, and the walk is a walk.
- **What the player sees.** One attack animation per swing, played over the
  swing window; the move animation while a unit closes on its target (its
  playback rate follows the unit's actual ground speed); the idle stance
  between swings. Presentation: `UnitAnimationSync`.
- **Arrival.** A unit reaching its destination brakes over the last three
  quarters of a metre only (it used to crawl the last 2.5 m).

### Shield points are hit points

**There is no difference between shield and HP.** A unit with shield points
(the equipment-tier `ShieldBar` granted from the Veilstone tier up and larger
at Veilsteel, plus the siege Veilstone+ aura's `AuraShieldBoost` while in
range; amounts in `EquipmentTierConfig`)
simply has that many extra hit points, and **the next damage draws from the
shield first**. Only what the shield cannot cover reaches Health.

- **Every source** obeys it: melee (and the Shardbound cleave), ranged,
  projectiles and their splash, spells, reflected damage, damage over time,
  burning ground, bleed, curse exposure, death blasts.
- The hit is resolved **before** the shield: armor, `bonusVsTags`, damage-taken
  multipliers (Liquid Courage) and Invulnerable all apply to the incoming
  number, and the result is what the shield pays. A shield is not armor and
  does not reduce a hit — it only absorbs it.
- **A shielded unit can never die from damage its shield covered.** Overkill
  is exact: 30 damage against 10 HP + 50 shield leaves 10 HP + 20 shield.
- A hit that the shield absorbed in full still **counts as a hit**: kill credit
  (`LastDamagedByFaction`) is recorded, the damage ledger counts it, and it
  resets the shield's regen gate.
- Life Cling / Second Wind floors protect **Health**, never the shield: the
  shield is spent first, then the floor holds whatever reaches Health.
- Regen: a fixed number of points once per whole second, after a delay
  without a hit (`EquipmentTierConfig.ShieldBarRegenPerSecond` /
  `ShieldBarRegenDelay`); never above the current max. Max follows the tier (and the siege aura) live.
- The player sees it: a **veilstone-cyan segment** continuing the HP fill on
  the floating health bar (the bar rescales to HP + shield when that exceeds
  max HP), and the selected-unit HP line reads `cur/max + shield`.

Implementation: `ShieldDamage.Absorb` (`Systems/Combat/ShieldBarSystem.cs`) is
called at the point of damage by `MeleeCombatSystem`, `ProjectileSystem`,
`CombatDamageHelper` (reflect / stakes), `DamageOverTime.Commit` (and through
it `SpellDamage.Apply`) and the blast / explosion systems.
`ShieldDamage.RefundUnobserved` is the order-safe backstop for any Health write
that has not been routed through it yet: it refunds an unobserved Health drop
out of the shield in `ShieldBarSystem` and again at the top of `DeathSystem`'s
death check. Any new damage path must call `ShieldDamage.Absorb` before it
writes Health — the backstop is exact only for unclamped writes.

---

## Armor (how it is authored)

Armor is **subtracted**, so a point of it is worth a fixed number of hit points
*per hit* — and therefore worth wildly different amounts depending on what is
hitting. A few points halve a light arrow and are a rounding error against a
cannon's ball. That inversion is the whole design: it is what lets a
heavy unit genuinely counter light attacks without being good against
everything at once, and it is why armour is authored against the attacks that
will actually land on a unit rather than picked as a percentage.

The `Defense` component's doc comment claimed a diminishing-returns percentage
(`d / (d + 100)`) until 2026-08-28. That formula has not been in the game for a
long time; anything that reasoned about durability from it was wrong by an
order of magnitude, `UnitPower` included.

### Units

The values are on each unit SO (`defense`). What this doc fixes is the
ORDER and the reason for each row:

| Role | Armour shape | Why |
|---|---|---|
| Worker / Ledger | none (a little magic at most) | Not meant to survive contact |
| Scout | a token ranged point | Survives by not being there |
| Litharch | magic only | Robes: the magic column is their only protection |
| Spearman | light | Cheap line infantry; its counter is its bonus vs Cavalry, not its armor |
| Swordsman | mail — clearly above the Spearman in melee; the heaviest foot Alanthor trains since decision 52 | Takes visibly less from a spear than a Spearman does; the Garrison's levels grow it into the heavy line |
| Archer | no melee armour, a token ranged point | Glass. Zero melee armor is what makes cavalry the answer |
| Crossbowman | light | |
| Outrider | light, both columns | |
| Cataphract | heavy (barded) | Heavy — but the Spearman's and Crossbowman's bonuses land AFTER armor and ignore it, so the counters still hit in full |
| Cannon | no melee armour, high ranged armour | Arrows bounce; swords do not. You cannot shoot a siege line down, you send something at it |
| Battering Ram | **no melee armour, ever**; very high ranged | Armoured shell against arrows, open to swords. An Archer does the minimum to it; infantry is what kills it. The Siege Yard's platings raise only its RANGED armour (2026-11-18, decision 75: three platings had given it melee armour and made it a sponge for a whole melee line) |
| King Lexor | heavy across the board | |

**Siege armor is 0 on every unit** — the mobile engines and the wall
emplacements' engines (`Alanthor_EmplacedBallista` /
`Alanthor_EmplacedTrebuchet`) included (decision 35). Siege damage is the
universal answer, and a siege-armor column that did anything would make its
own counter unreliable. *(The 0 is the rule, not a tuning value.)*

### Buildings

> **2026-11-18, [Unification decision 79](Unification_Decisions_2026-10-03.md): the Age of
> Empires IV model.** Soldiers BURN a building with a torch, arrows scratch it, siege demolishes
> it. It replaces decision 62's damage shares.

The shape of every building row is one statement: **arrows do almost nothing,
a soldier's torch burns slowly, siege goes through.**

- **The torch.** A melee hit on a building does not use the unit's damage: it lands the unit's
  **torch** (`torchDamage` on the unit SO) less the building's melee armour. The torch is set by
  role, not by anti-unit damage, so a heavy cavalryman with a huge lance burns no faster than a
  heavy footman: Workers and Scouts the least, light soldiers more, heavy soldiers more again,
  sect soldiers above those, heroes the most. A unit with a torch of 0 cannot burn (the Litharch,
  caravans, the Mirage riders). Weapon research does not raise it.
- **The torch is thrown** ([decision 82](Unification_Decisions_2026-10-03.md), 2026-11-19): a
  melee unit with a torch attacks a building from a short range — the reach is on
  `MeleeCombatSystem.asset`, in build-grid cells — not from blade reach, so a whole raiding
  party burns at once instead of the few who fit against the wall. It takes no attack slot
  (Navigation_And_Formations.md § 4.1). The hit lands on the throw; the player sees a burning
  torch with a red-orange streak and a light fly in, and a flash where it lands. The torch
  values sit on the Age of Empires IV scale.
- **Siege engines take the torch too** ([decision 119](Unification_Decisions_2026-10-03.md),
  2026-11-23): against anything with `SiegeTag` (Ram, Catapult, Cannon, Ballista) a melee
  unit throws its torch exactly as at a building - torch damage less the engine's melee
  armour, from the torch reach, with no place to take round it - so a whole squad burns an
  engine at once. `CombatDamageHelper.TakesTorch`.
- **Arrows.** A building's ranged armour is set **at or above a bow's entire attack**, so every
  arrow and bolt lands the minimum one point. A bow line cannot take a base.
- **Fire Arrows** ([decision 112](Unification_Decisions_2026-10-03.md), 2026-11-22): the
  Archery Range research `FireArrows` makes the arrows of **Archers and Longbowmen** land on a
  building as **siege** damage — the building's siege armour answers, not its ranged armour, and
  the one Fortress takes them at its siege share. The Crossbowman is not included, walls are not
  affected (an archer never targets a wall piece), and an arrow whose shooter died in flight is
  a plain arrow. Cost, time and level gate are on the tech SO. Code:
  `ArcheryRange/Abilities/FireArrows/FireArrows.cs`, read where the arrow lands
  (`ProjectileSystem`).
- **Siege.** Siege armour stays at or near 0, so a siege engine's damage and its bonus vs
  Building land in full. Siege is what takes a base, and a few engines take a production
  building in the time a whole line of soldiers needs.
- **Melee armour is 0** on the Age 0, Alanthor and sect buildings: the torch value alone sets
  the pace.
- **Not scaled:** magic and true damage, and the curse's units (their pressure on a base is part
  of the curse's design). The curse's ranged unit carries a bonus vs Building so the armour
  above does not take that pressure away.
- **The one Fortress** (decision 69) then scales whatever is left by damage type, so soldiers do
  next to nothing to it and only a siege force brings it down.

Armour comes from the building's SO for every building (`BuildingFactory` stamps it; until
2026-11-18 most factories never did, and buildings fought at 0 whatever their SO said).

**Hit points, by role** (values on each building SO). The capital is the sturdiest thing on
the map, the keystones next, production buildings are all alike, economy smaller, and light
outposts the least:

| Tier | Members |
|---|---|
| Capital | Fortress (its levels multiply from there) |
| Keystones | Temple of Ridan; the landmarks (Vault of Almierra, Fiendstone Keep, Thessara's Crossing); Renewal's raised Fortress |
| Sect buildings | the sect's own building; Fortitude's Stonehold the toughest |
| Production | Barracks, Archery Range, Royal Stable, Siege Yard (all equal) |
| Defences | Battle Tower, the emplacements |
| Economy | Market, Mine, Veilstone Mine, Hut (House), Farm, Gatherer's Hut |
| Outposts | Watch Tower (the Lookout) |
| Walls | Palisade, Stone Wall, Gate, Wall Tower: unchanged, siege-only (§ The Wall Rule) |

---

## Counter table (which `bonusVsTags` each unit carries)

> **2026-11-17, decision 71:** bonuses follow Age of Empires IV — Spearman vs Cavalry, Archer and
> Longbowman vs LIGHT infantry (`Light+Infantry`, both tags), Crossbowman vs Heavy, Outrider vs
> Ranged, siege vs Building — and grow with the building levels. Upgrades are flat; nothing
> compounds. The tables below predate it where they disagree.

The amounts are on the unit SOs (`bonusVsTags`); this table is which TAG each
unit is bonused against and the beat it delivers.

| Unit | Bonus vs | Delivers the beat |
|------|----------|-------------------|
| Spearman (Age 0) | **Cavalry** | The one thing early cavalry loses to (beats 2-3) |
| Alanthor_Crossbowman | **Cavalry** | Bolts pierce barding — the cataphract answer (beat 3) |
| Alanthor_Cataphract | **Ranged** | Runs down bow and crossbow lines (beats 2-3) |
| Alanthor_Outrider | **Ranged** (smaller than the Cataphract's) | Light harasser version of the same job |
| Alanthor_Trebuchet (the Cannon, decision 138) | Building (the largest) | Area siege, wall-line killer (beats 2-3) |
| Alanthor_BatteringRam | Building (the largest) | Buildings-only attacker (`BuildingsOnlyAttacker`) |
| Alanthor_Archer | **Infantry** | Closes the triangle (below) - massed bows clear a foot line |
| Alanthor_Swordsman | **Siege** | Infantry is how a siege line dies; siege carries 0 melee armor to match |

**One job per unit (decision 52, 2026-11-11).** Every kind is two units: the
Spearman (cheap line, beats cavalry) and the Swordsman (heavy line); the Archer
(cheap, range) and the Crossbowman (beats armour and cavalry); the Outrider
(raider) and the Cataphract (shock); the Battering Ram (cheap, close) and the
Cannon (long range; a trebuchet until 2026-12-26). The **Sentinel** (anti-Heavy), **Nobleman** (no
bonus), **Longbowman** (no bonus), **Ballista** (anti-army bolt) and
**Catapult** (anti-mass splash) left every roster: their jobs are covered by
the Swordsman, the Crossbowman and the cavalry, and siege is now anti-building
only. Their SOs are parked for old saves and replays.

### Target preference (2026-10-03)

A unit carrying `preferTargets` on its SO takes a preferred candidate
**inside its own attack reach** over the nearest one (TargetingSystem's
auto-acquire; `TargetPreference` component). It was authored for the two
anti-army engines, the Ballista and the Catapult, which left the rosters in
decision 52; the mechanism stays for any unit that carries the field. The
Godsplinter does (`Building`, 2026-12-27).

Rules: an entry is tags joined by `+` (the candidate must carry all of them),
`Hero`, `Massed`, or `Building` (any building; without that word never one; a
Cleansing Ward before the others); only inside reach, so a
preference never drags an engine off its post or out of its formation; an
ORDERED target is never overridden. Every other unit keeps the nearest /
value pick. The Battering Ram and the Cannon need no preference — the Ram
attacks buildings only and the Cannon's work is walls. The AI composes by
role (Game_AI.md §5d).

### The triangle

The counter set is a closed rock-paper-scissors, and a new unit should be placed
against it rather than given a bonus in isolation:

- **Infantry beats Cavalry** - the Spearman's bonus vs Cavalry.
- **Cavalry beats Ranged** - the Cataphract's and Outrider's bonus vs Ranged.
- **Ranged beats Infantry** - the Archer's bonus vs Infantry. **This leg was
  missing until 2026-08-28**: the first two legs were authored and the third
  was not, so infantry had no natural predator and massing Spearmen answered
  everything except the cavalry charge the Spearman already countered.

Siege sits outside the triangle: it beats Buildings, and Infantry beats it.

**The Crossbowman's bonus is the only extra leg** — against Cavalry, so the
heavy rider has an answer that is not on foot. No bow carries two legs of the
triangle, which is what keeps the cavalry counter load-bearing.

### Counters are decisive (2026-10-09)

The triangle above was authored as flat damage add-ons that move a fight by a
little: in the 2026-10-09 v8 batch nobody's army was ever punished for its mix,
and fights between the near-identical armies of Game_AI.md § 6r were
attrition. Developer: "Eliminations should come from asymmetries between
players, like rock paper scissors, or Pokémon."

- **A hard counter wins the fight**, not a few percent of it: each leg of the
  triangle is retuned so the countering class trades roughly two-for-one or
  better against the class it counters, at equal cost. The amounts stay on
  the unit SOs (`bonusVsTags`), never here.
- **Every class has a clear weakness.** In particular the **Swordsman stops
  being the safe default**: it was the most-built unit (26% of all armies)
  because it carries 145 HP, heavy armour and no exposure the triangle
  punishes. Its weakness (2026-10-09): less HP than the other heavy foot, so
  massed bows and a cavalry flank actually break it; its role is anti-siege
  and line holding.
- **Fights are lethal**: decisive engagements end in seconds, not minutes, so
  a bad matchup loses an army instead of bleeding both.

### Tags are what make any of this fire

A bonus matches the target's `tags`, so **a unit with no tags cannot be
countered by anything** - every bonus in the table above silently reads 0
against it. As of 2026-08-28 that was true of every sect unit, the Ledger and
the Bazaar Wagon; and the Feraldis Raider was tagged `Infantry` while being
cavalry, so it walked through the anti-cavalry counter untouched.

Tag vocabulary, case-insensitive (`UnitTagParse.Tag`): Infantry, Cavalry,
Ranged, Siege, Heavy, Light, Building, Worker, Religious, Ship. An unrecognised
tag parses to 0 and is silently ignored, so a typo reads exactly like no tag.

**Every combat unit needs a class tag (Infantry / Cavalry / Ranged / Siege) and
a weight tag (Heavy / Light).** The Age 0 and Alanthor weights (decision 35,
2026-10-03):

| Weight | Units |
|---|---|
| **Light** | Outrider; Archer, Crossbowman; Scout, Worker, Ledger |
| **Heavy** | Spearman, Swordsman; Cataphract; Cannon, Battering Ram; the emplaced Ballista and Cannon; King Lexor |

### The ranged ladder

Rules for the two bow lines (values on the `Alanthor_Archer` and
`Alanthor_Crossbowman` SOs; the Longbowman left the roster in decision 52). Rebalanced 2026-08-13 —
the old numbers had the **Archer out-ranging the Crossbowman** despite sitting
below it on the ladder, and every line shot further than it could see.

**No ranged unit has a minimum range** (2026-08-28). Only SIEGE keeps a dead
zone — an engine that cannot depress its arc is modelling something real; an
archer backing away from a swordsman is not. In play it cost about a third of
every engagement: the bow lines walked backwards to satisfy a dead zone instead
of shooting, and read as though they were refusing to fight.

**Inside its minimum range an engine does not back away** (2026-11-18,
developer: the constant moving "penalizes catapults ... who need to constantly
keep moving to hit targets"). It used to walk away from its target until it was
past the dead zone; targeting offered it the NEAREST enemy, which in a melee is
the one already at it, so it backed off all fight instead of shooting. Now the
rule, for every player: a target inside the dead zone is dropped — an explicit
order on it included — and the engine is offered only targets beyond its
minimum range (`AcquireRules.MinRange`, the unit's own `minAttackRange` from its
SO); with none, it stands and leaves the close enemy to its escort. Siege is the
spearhead the army protects, not a unit that fends for itself.

**The Cannon's cone** (2026-12-30, decision 159). Every other shooter takes its
`aimTime` with each new target. A Cannon, the Siege Yard's and the wall's, has a
cone before its muzzle instead (`fireCone` on its SO, 15 degrees from side to
side): loaded, it shoots at once at a target inside it, and it turns to a target
beside it at the speed at which every unit turns. The reload follows each shot
once and runs on through movement and a change of target. Where it aims at a
building, the cone goes by the point of its wall that the ball flies at.
Code: `FiringCone`, `RangedCombatSystem.Jobs.cs`.

Note for anyone re-authoring this: **`minAttackRange: 0` used to mean 10 m.**
`RangedCombatSystem` applied a `DefaultMinRange` of 10 whenever the unit's own
value was zero, so the data could not express "no dead zone" at all. Zero is
taken verbatim now, in both the combat system and the steering halt band.

Three rules hold across the ladder, and new ranged units must respect all:

- **Range never exceeds line of sight.** A unit that outranges its own vision
  can only use the difference through someone else's eyes, which reads as
  shooting at nothing. Range and sight are set equal.
- **Range rises with the ladder.** Damage and reach both increase
  Archer → Crossbowman, so the ordering is unambiguous and the higher-tier
  bow is never a sidegrade.
- **No minimum range** (above).

Runai / Feraldis counter data follows the same pattern when those trees
are unlocked; the triangle roles (anti-cavalry spear, armor-piercing
crossbow, line-running cavalry) are cross-culture.

### Arrow tips are visible in flight

The arrow-tip research ladder — the same four techs in all three cultures —
is read off the **trail an arrow leaves**, and a faction that has bought
nothing leaves none at all:

| Research | Trail |
|---|---|
| *(none)* | **no trail** |
| Stone-tipped arrows | faint grey, short |
| Iron-tipped arrows | grey |
| Veilstone-tipped arrows | **blue, emissive** |
| Shard-tipped arrows *(the Veilsteel tier)* | **golden, emissive** |

Length and width climb with the tier alongside the colour, because the camera
is never close enough to see an arrowhead and colour alone is a weak read at
distance.

**The base arrow leaving nothing is the point.** Every arrow used to leave the
same white streak, so a fully-upgraded army looked exactly like a starting one
on the field — the one place the ladder matters. Giving tier 0 no trail is what
gives the first upgrade something to be.

Bolts (the Crossbowman's, the emplaced Ballista's) share the look. They are
shot by the same army from the same racks, and the design has no separate
bolt ladder to read them against. The arrow tiers come with the Archery
Range's levels (decision 53).

Implementation: `GameSystems/Rendering/Vfx/ArrowTrailTiers.cs`. The tech id for
tier 4 is `ShardTippedArrows`, not "VeilsteelTipped" — older name, same tier,
and Veilsteel is what it costs.

### Lobbed stones land where they were aimed (2026-11-23, decision 118)

Arrows and bolts follow their target and always hit. A **lobbed siege stone**
(Catapult, the Keep's Trebuchet emplacement, the Siege Caravan, and since
decision 161 the bomb of a Sky Barge) and the ball of a **cannon** (the
Siege Yard's and the wall's, which fly flat and much faster) do not:

- It flies to the point it was aimed at when it left the engine, and bursts
  there.
- Every hostile within the engine's `aoeRadius` (on its SO) of the landing
  point takes the stone's hit, through the same damage rules as a direct hit
  (armour, tag bonus, the Wall Rule, the Fortress rule). A building is
  measured to the edge of its footprint, a unit to its centre. Allies are
  never hurt.
- There is no primary target and no guaranteed hit: a target that walked out
  of the blast is missed. Stones are for buildings and for troops that stand
  still.
- A cannon's ball leaves little time to walk out of its blast; that, and not
  its damage, is what flying flat changed (2026-12-26).
- The stone on screen is the projectile that carries the damage, so the burst
  and the damage happen in the same frame, at the same place.

Code: `ProjectileSystem` (`IsGround`, `ApplyGroundBlast`), `SiegeStoneFx`,
`ProjectileVisualSystem`.

A destroyed siege engine (anything with `SiegeTag`) falls apart where it
stood and its wreckage dissolves (`SiegeDismantle`); presentation only.

### A shot gives the shooter away (2026-10-25)

When a **unit** takes damage from a **projectile** — an arrow, a bolt, a siege
stone, a splash or a piercing pass, whoever loosed it (a unit or a shooting
building) — the **shooter is revealed to the victim's owner**: a small circle
of sight stands on the shooter, moving with it, for a few seconds after the
last such hit. An archer line can no longer bleed an army from the fog without
being seen; the victim's side sees where the arrows come from and can answer.

- The reveal is **fog only**. It grants no other knowledge and no targeting
  exception: a stealthed shooter stays hidden by the stealth rule (only a
  unit right beside it sees it), exactly as before.
- It goes to the **victim's faction**; team-mates get it through the ordinary
  shared-sight merge ([Teams.md](Teams.md) § Line of sight). The curse has no
  fog and gets nothing.
- Melee and spells reveal nothing (a melee attacker is standing next to its
  victim). A building hit by arrows reveals nothing — its own sight is
  usually wide, and the rule is about armies.
- Each hit refreshes the victim faction's timer on that shooter.
- Tunables: `FogRevealSystem.asset` (`rangedHitDuration`, `revealRadius`).
  Implementation: `GameSystems/World/Reveal/` (`FogReveal`, marked at
  impact in `ProjectileSystem`, counted down by `FogRevealSystem`) and the
  stamp in `FogOfWarSystem`. The same reveal shows the structures that block
  a claim ([Territory_Claims.md](Territory_Claims.md) §3.1).

---

## The Wall Rule

**Only siege can attack walls.** Any entity carrying `WallTag` — hubs,
curtain instances, wall towers, wall gates — can only be damaged by
attackers whose damage type is **Siege**.

- Non-siege units never auto-acquire wall pieces, and refuse a force-order
  against one (target dropped, same contract as the Battering Ram's
  buildings-only rule).
- Ordinary buildings (barracks, huts...) are NOT covered — any unit
  may still raze them. The rule protects the fortification line only.
- The Border is not exempt and needs no exemption: its wall answer is the
  **Godsplinter** (siege class). Curse pressure against a walled base
  otherwise comes from hostile ground, not from creature chip damage.
- **Buildings obey it too** (2026-09-26). A Fortress, tower, Keep or wall tower
  firing arrows never auto-acquires a wall piece and its arrows do no damage
  to one. The rule is enforced where damage LANDS (`ProjectileSystem`, direct
  hit and splash), so no future shooter can leak past it; target selection
  filters walls out only so no volley is wasted. The Fiendstone Keep's
  Ballista / Trebuchet emplacement shots are siege and may still be aimed at
  a wall — when no other target is in range, the siege shots take the
  nearest enemy wall piece.
- **One non-siege exception (2026-10-12): Harkon Fiend's Raze** destroys a
  wall piece outright — the Feraldis hero is "the tip of the spear"
  ([Age_1_Feraldis.md §8](Age_1_Feraldis.md)). It is an ability, not an
  attack, and opens one segment per (very long) cooldown.
- **The Farm's low stone wall is not a wall (2026-11-11).** The level-3 wall
  round an Alanthor Farm's field carries no `WallTag`: any damage type hurts
  it. It is never auto-acquired (by units, towers or siege) and splash passes
  over it — units attack it only on an explicit order
  ([Age_1_Alanthor.md § The level-3 wall](Age_1_Alanthor.md)).
- **The player is told.** Right-clicking an enemy wall piece with a
  selection that holds no siege shows *"Only siege can damage walls"* and
  issues no order — a doomed attack order used to be silently dropped by the
  combat system, which read as the units ignoring the player. With at least
  one siege unit selected, the siege units attack and the rest of the
  selection is left alone.

## Fighting from a wall-walk (2026-10-20)

Foot units can stand on the walk of a level 3 (Shielded) wall
([Age_1_Alanthor.md § The wall-walk](Age_1_Alanthor.md)). The rules that make
a wall worth manning:

- **Troops on top of walls have 15 % damage and armour buff** (the
  developer's rule, 2026-10-20). A troop standing on the wall-walk — a unit on
  the rampart nav layer, `NavLayerIndex.LayerRampart`; one still climbing
  does not count — deals more damage with every weapon hit (melee, arrows,
  bolts) and carries more armour against every hit that goes through armour
  (melee, projectiles and their splash, armour-mitigated spells). The armour
  is a percentage of the unit's **own** armour for the incoming damage type,
  resolved like a percentage armour buff (`SpellBuff.ArmorPct`), so a unit
  with no armour in that column gains none. It is decided **live** where the
  damage is resolved — step off the deck and it is gone, with nothing to
  expire. Troops only: a wall's own hubs, towers and emplacements are
  buildings and take nothing from it. **The numbers live on
  `WallGarrison.asset`** (`wallTopDamagePct`, `wallTopArmorPct`;
  `WallGarrisonConfig`), never in code. The stats panel's tooltip says so
  while the unit is up there.
- **Height.** A bowman on the deck stands `AlanthorWall.DeckHeight` above the
  ground, so the existing height rule (`HeightAdvantage`) lengthens his
  **range**; a bowman below shooting up loses range and damage as usual. For
  a shooter **on the deck**, the wall bonus above **replaces** the height
  rule's damage scaling (it does not stack — a man on the wall is always
  above the ground, and paying that elevation twice would make the deck worth
  far more than the rule says). His range keeps the height bonus.
- **Melee cannot reach up or down.** The melee height gate
  (`TargetingSystem.MeleeMaxHeightDelta`) keeps ground melee from hitting men
  on the deck and deck melee from hitting men below. Melee on the deck fights
  only what is on the deck — enemies who climbed in through a breach or with
  Scaling Hooks.
- **Men on the deck hold the wall.** They engage what is inside their reach,
  whatever their stance, and never chase off the deck.
- **The Shielded wall hardens them** (`WallTiers.DeckArmorBonus`).
- **Shots leave from where the shooter stands** (2026-12-26): from the walk, a
  bridge or an engine's platform, not from the ground under it. Flight only.
- The Wall Rule still stands: the men on a wall do not make its pieces
  attackable by anything but siege.

## Building volleys

A building's shots leave from its towers, not from its centre:

- **Where:** the top of a tower, at the edge of its gallery facing the target. A
  building with several towers (the Fortress) shoots each arrow from the tower nearest
  that arrow's target. A building with no tower shoots from its highest roof.
- **When:** a volley of more than one shot does not leave at once. Each shot draws its
  own random delay, up to `volleySpreadSeconds` on `BuildingCombatSystem.asset`. The
  delay moves the shot within the volley and never costs damage: every shot still flies.
  A shot not yet away when its building falls never leaves; one whose target has died
  still flies, to where the target was. A single-shot volley leaves at once.

The points are data on the SO that gives the building its model
(`BuildingDefSO.firePoints`, `BuildingLevelDefSO.firePoints`), since the towers change
with the level. They are measured from the prefab by
`Waning Border > Art > Bake Building Fire Points`: **run it after changing a shooter's
art.** Wall pieces have no level SO and use `wallFireHeight` on the same config.

## Directed building fire

Every building that shoots (`BuildingRangedAttack` — watch / totem
towers, Fiendstone Keep, Fortress, wall towers) auto-fires at the nearest
enemies in range, up to its **MaxTargets** at once. **No arrow is wasted
(2026-11-11):** with fewer enemies in range than arrows — a Fortress's
multi-shot, a tower's per-garrison arrows — the spare arrows go round the
same targets again (the directed target first), so one lone enemy takes the
whole volley. The player may also
**direct** that fire (2026-09-26):

- Select one or more of your shooting buildings and **right-click an enemy**:
  that enemy becomes the building's **forced target**. Right-clicking ground
  or a resource still sets the rally point, unchanged.
- The forced target takes **one** of the building's MaxTargets slots —
  always the first — while it is in range. The other slots keep auto-firing
  at the nearest enemies exactly as before, so directing a Keep's fire never
  costs it its volley.
- If the forced target **leaves range the order is kept**; the building
  auto-fires normally meanwhile and snaps back onto the target when it
  returns. The order ends when the target dies or stops being a legal
  target (allied, veiled, an untargetable node), or when the player issues
  **Stop** or a new forced target.
- **The Wall Rule applies.** A building whose fire is not siege cannot be
  directed onto a wall piece; the order is refused with the same notice.
- **Emplacements** are two entities (the platform and the engine on it).
  Right-clicking an enemy with the platform selected orders its ENGINE to
  attack, through the ordinary unit attack order.
- A mixed selection does both: the units attack, and the buildings in it
  take the forced target.
- Replicated: one `BuildingAttack` lockstep command per building
  (`CommandRouter.IssueBuildingAttack`); a clear (Stop) is the same command
  with no target.

Consequence for the meta: beat-1 walls genuinely shelter a base until the
opponent fields beat-2 siege — which is the intended pacing lever.

---

## AI conformance

The AI rides this ladder automatically (`SimpleAISystem` /
`AIAlanthorEndgameSystem`):

- Composition picker trains the best trainable unit per class —
  Crossbowman > Archer, Swordsman > Spearman — and holds spearmen while
  enemy cavalry dominates sightings.
- Cavalry from the Royal Stable (Cataphract > Outrider), siege from the
  Siege Yard: the Battering Ram early, the Cannon once the Yard trains it
  (decision 52 — no Ballista or Catapult).
- The AI never researches a tier tech: the building levels grant them
  (decision 53).
- Fortress uniques (Ledger, King Lexor) train once, outside the
  budget window.
- The wall doctrine ([Game_AI.md](Game_AI.md)) seals terrain chokepoints
  or encloses the base, with gates and wall towers.
