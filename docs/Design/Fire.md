# Fire

**Status:** canonical for how fire starts, spreads, burns and dies out, and for
what it does to blood.

Fire is a **world** mechanic, not a Feraldis one — anything that ignites ground
uses these rules (the Firethrower, the Ash sect's pyres, a burning
building). Feraldis simply lives closer to it than anyone else, which is why
"fire and blood" is their identity: the two halves of this document are the two
halves of their culture.

---

## 1. The ground burns, not the air

Fire is a property of **ground cells**, not of units. A cell is in exactly one
of four states:

| State | Meaning | Flammable? |
|---|---|---|
| **Fuel** | grass, forest, trees — the map as authored | yes |
| **Burning** | actively on fire, hurting what stands in it | — |
| **Ash** | burnt out, black and bare | **no** |
| **Bare** | rock, road, sand, curse crust, water | no |

Only **Fuel** can catch. That single rule is what makes fire readable: a player
can look at the ground and know where it can go.

### What counts as Fuel

- **Grassy ground** — terrain painted with a grass layer.
- **Forest and trees** — any cell carrying a tree.

Everything else is **Bare** and stops fire dead. Bare ground is therefore the
map's natural firebreak: roads, rock shelves, rivers and the curse's own crust
will not carry a flame.

Fuel is **baked once per match**, when the terrain is ready, into a grid that
mirrors the veil field's shape (see
[Curse_And_Shardroot.md](Curse_And_Shardroot.md)). Terrain does not repaint
itself mid-match, so the fuel map never needs rebuilding — only the burn state
on top of it changes.

---

## 2. Spread

Fire spreads **slowly**, cell to cell, to the four orthogonal neighbours only —
never diagonally, so a fire front reads as a growing blob rather than a
star. Each burning cell tries to light its neighbours; a neighbour catches only
if it is Fuel.

Slowness is the whole character of the mechanic. A fire is something you can
walk away from, reposition around, and use as terrain — not a wipe. A player
who ignites a forest should have time to regret it.

Spread is **deterministic**: it advances on simulation pulses, in cell-index
order, with no wall clock and no `UnityEngine.Random`. Two lockstep peers burn
identically (see the rules in
[Multiplayer_Desync_Sweep_2026-08-16.md](../Multiplayer_Desync_Sweep_2026-08-16.md)).

---

## 3. Standing in fire

A unit or building standing on a **Burning** cell takes **damage over time**,
for as long as it stands there. Nothing is immune by default.

The damage is a burn: it does not care about armour type or counter tags. Fire
is the one thing on this map that treats a Spearman and a Siege Yard the same
way.

### Fire has no owner *(rule, 2026-09-26)*

A burning patch is an **ownerless hazard**. It burns **everyone** standing in
it — the faction that lit it, its allies and its enemies alike, units and
buildings alike. Burning your own frenzy carpet, or walking your own army
through your own pyre, costs you exactly what it costs the enemy. This is the
one explicit exception to the ally-damage rule in [Teams.md](Teams.md): allies
cannot damage each other, but **fire is not an ally's attack**, it is the
ground.

- **Overlap, not centre.** An entity is "in" a fire when its body touches the
  patch: a unit when its collision radius reaches the patch, a building when
  any part of its footprint box does. A large building on the rim of a fire
  burns.
- **Attribution only.** The faction that lit a fire is remembered for **kill
  credit** (pillage, last-damager bookkeeping) when the victim is hostile to
  it. It never decides *who* takes damage. Your own fire killing your own unit
  credits nobody.
- **The curse's own nodes do not burn.** Wells and pockets are part of the
  crust (§7) — only the curse verbs in
  [Curse_And_Shardroot.md](Curse_And_Shardroot.md) touch them. The curse's
  UNITS burn like anyone else's.

### Immunity is granted, never assumed

The only way out of the rule is an explicit **fire immunity** granted to one
entity by a spell, a unit trait or a technology that says so in its own design
text. In code that is a single marker, `FireImmune` (a component; timed when a
spell grants it, permanent when a trait or tech does). Every fire damage path
— burning ground and a burning building (the Raider's mark) — honours it, and
nothing else is fire.

Two things grant it: the Ash sect's **Walk the Pyre** (timed) and the
**Cinderwife's Coalbearer** (for herself, always). Sects.md § 6. A spell, trait or tech that should must
say so in its own section of the Design folder first, and then add the
marker — never a faction check in the fire system.

### The damage-over-time contract

Every damage-over-time source (fire, bleeding, curse exposure and crumble)
goes through the same rules as a direct hit: an **Invulnerable** entity takes
nothing, incoming-damage reductions (Liquid Courage) scale it, and HP floors
(Life Cling, Second Wind) hold. Reductions scale the **rate**, carried as a
fraction, so a heavily reduced DOT still bites slowly instead of rounding to
zero — a reduced tick is never silently erased.

---

**The Ash Pyre** (Sects.md § 6, 2026-12-27): while one stands, fire does less damage to its owner's
units, and their giants drink the blood that is burning under them as if it did not burn. What an
Ashblade sets alight is the victim, not the ground, so it lights nothing. **Near a Cinderwife** every
fire does more to her enemies, units and buildings alike, whoever lit it.

## 4. Blood catches all at once

Blood pools (the Feraldis mechanic — pools left by deaths, drunk by War Totems)
are **soaked ground**, and they behave nothing like grass.

> **When fire reaches ANY blood tile, EVERY blood tile on the map ignites
> immediately** — not by spreading to them, but at that instant, wherever they
> are.

This is the sharpest event in the system and it is meant to be: a Feraldis army
that has been feeding a battlefield with blood is standing in a bomb, and one
torch sets the whole thing off at once. Blood ignited this way **burns
longer** than ordinary fuel.

**One exception: the Cinderwife's Kindle** (Sects.md § 6) lights the blood in its
own small circle and nothing beyond it.

The chain fires **once per ignition event** — igniting blood does not re-trigger
itself from the fires it just created, or the map would flash forever.

### The effect

Blood ignition is not a fire spreading; it is an explosion. Each blood tile
that goes up produces a hard, immediate burst — a dark red detonation with a
fast expanding ring — distinct from the ordinary fire's continuous flicker, so
a player who sees it knows instantly that this was the blood going, not the
grass. See [§6](#6-effects).

---

## 5. Ash, and the map healing

When a burning cell has consumed its fuel it becomes **Ash**:

- Ash is **not flammable**. Fire cannot re-enter it, so a burnt area is a
  firebreak the fire made itself — a fire cannot burn the same ground twice
  and cannot loop back through where it came from. This is what guarantees
  every fire eventually dies.
- Ash is **cosmetic scarring only** — it does not slow movement or block
  building.

After a while, **ash reverts to the ground it came from** — grass returns to
grass, forest to forest — and becomes flammable again. The map heals. A match
long enough to burn a forest twice is possible, but only long after the first
fire is a memory.

The full cell lifecycle:

```
Fuel ──ignites──> Burning ──burns out──> Ash ──regrows──> Fuel
 ^                                                          |
 └──────────────────────────────────────────────────────────┘
```

Bare ground never enters this cycle at all.

---

## 6. Effects

Two visual languages, deliberately different, because they mean different
things:

**Ordinary fire** — continuous and alive. Flame plumes rising from the burning
cells with smoke above them, an orange ground glow that fades as the cell burns
down toward ash, and embers. It should read as *a region that is on fire*, not
as a collection of props: the front is what the player watches.

**Blood ignition** — instantaneous and violent. A dark red / black burst per
tile with a fast expanding shockwave ring, all of them at the same moment
across the map. Where ordinary fire says "this area is dangerous now", blood
ignition says "everything you spilled just came due".

Both obey the presentation rules in
[project performance contract]: procedural pieces go through
`ProceduralMaterialHelper`, realtime lights stay within budget, and the effect
count is capped — a hundred burning cells must not mean a hundred lights.

---

## 7. Interactions worth stating

- **The curse.** Veil crust is Bare: the curse does not burn, and fire will not
  clear it. Only the verbs in
  [Curse_And_Shardroot.md](Curse_And_Shardroot.md) do that.
- **Walls.** Wall segments are structures standing on ground; the ground under
  them can burn, and they take burn damage like anything else, but stone does
  not carry the fire onward.
- **Everburning** (Ash sect research) multiplies fire duration and damage; it
  applies to every fire in this document, including blood.
- **Buildings** take burn damage but never become Fuel — a burning building
  does not turn its cell into a permanent fire source.
