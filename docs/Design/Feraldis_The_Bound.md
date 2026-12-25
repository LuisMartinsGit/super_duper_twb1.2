# The Bound — Feraldis prototype

> **2026-12-20: its Glow rules are now in normal matches**, carried by the five great
> units of [Age_1_Feraldis.md](Age_1_Feraldis.md) (amendment of the same day), whose loadout comes
> from their ritual building. The Barrow Reaver and its bindings stay in the trial only.

> **STATUS: PROTOTYPE (2026-12-19).** Agreed in chat; playable only in the
> **Bound Trial** scenario. No building trains the unit, no AI fields it and it
> is not in a match. [Age_1_Feraldis.md](Age_1_Feraldis.md) stays canon for the
> shipped culture until this is accepted. Numbers live on
> `BarrowReaver.asset` and `BoundBindings.asset`.

## Why

Feraldis should field **few, huge, hand-equipped** warriors instead of cheap
light infantry. Alanthor composes an army; Feraldis manages the energy and the
equipment of about a dozen giants; Runai steers forces it does not fully
command.

## What they are

Honoured Feraldis warriors bound after death by iron, runes and corrupted
veilstone. Veilstone is frozen time: it stops the body at the moment of death,
and burning that time moves it again. They must look like **iron, bone and
runes first, crystal second**, and glow **blood red**: purple is the curse's
and cyan is veilstone's. Never a machine.

## Glow

1. **Refill.** Always on. Rises with the Great Forge's level and with the
   veilstone territories held, up to a cap.
2. **Drain.** The sum of the fitted bindings' drains, **only while fighting**.
   Relic abilities cost a lump on top.
3. **The Thirst.** An empty Bound standing on blood drinks it, automatically.
   The blood is consumed, so it is lost to frenzy, totems and fire.
4. **Unravelling.** A switch the player sets per unit. With no blood to drink
   and the switch on, it burns its own health for Glow, down to **half of its
   maximum**. Burned health cannot be healed; it returns only beside a Great
   Forge.
5. **Stiffening.** Empty, with neither source: slower, weaker, and every
   binding that drains Glow stops working. It wakes once some Glow is back.

## Bindings

Researched **once per faction**, bought **once per unit**, fitted beside a
Great Forge. Replacing one pays again; all are lost with the unit. A unit never
carries the same binding twice.

The **Barrow Reaver** has three slots: **Arms**, **Armour** and **Relic**. The
Relic slot is the wildcard: it takes a relic **or any other binding**. Only
relics have activated abilities, so a Reaver never has more than one button.

| Kind | Binding | Rule |
|---|---|---|
| Arms | **Hooked Axes** (known) | hits bleed, and bleeding leaves blood to drink |
| | **Chain Hook** | drags a distant target in |
| | **Rune Maul** | siege damage: breaks walls and buildings |
| | **Witchfire Censer** | burns everyone hostile nearby, and the blood under it |
| Armour | **Grave Plate** (known) | more armour, slower |
| | **Thorned Iron** | returns part of every melee blow |
| | **Ward Stones** | strong armour against shots and siege |
| Rune | **Veilstone Heart** (known) | holds more Glow |
| | **Rune of Thirst** | draws more Glow from blood |
| Relic | **Waking Fury** (known) | ability: a burst of speed and damage |
| | **Death Wail** | ability: blasts everything hostile nearby |
| | **Unbinding** | explodes on death and leaves a pool of blood |
| | **Rune of Rebuke** | ability: a sphere bursts out and throws every hostile unit in it clear, then stands for 3 seconds and moves with its bearer. Hostile shots that enter it from outside fly back at their shooter. Units walk through it freely: whoever gets back inside can strike the bearer, and a shot fired from inside is not turned |

A Reaver's swing also cleaves: hostile units beside its target take a share.

**Not in the prototype:** the Rune of Plunder (needs an economy to steal from),
the other four chassis, thralls, AI use, lockstep orders.

## The five units (agreed direction, 2026-12-20; only models exist)

The great Feraldis units mirror the four kinds other cultures field, plus one
wildcard. Two are giants; the rest are evil machinery in black iron, bone and
runes: no smokestacks, no pipes.

| Unit | Outline | Upgrade paths |
|---|---|---|
| **Undead Berserker** | hunched, horned, bare | **Damage** (two great axes, spikes) / **Tank** (tower shield, plate, maul) |
| **Arrow Engine** | a fan of ten bows on a low carriage; hits up to ten targets at once, one arrow each | **Rate of fire** (second fan) / **Bleed** (barbed heads) / **Fire** (burning heads, braziers) |
| **Chariot** | long and low between two bladed wheels, no horses; tramples | **Buff** (drums, banners) / **Debuff** (censers, black smoke) / **Heavy cavalry** (plated wheels, ram) |
| **Siege Engine** | one tall throwing arm ending in a claw; massive damage, very slow | **Walls** (one great stone) / **Armies** (burning shot) |
| **Special Giant** | about twice the Berserker's height, upright, robed, crowned with swords | **borrows** one path from any other ritual building its owner has, or carries a relic such as the Rune of Rebuke |

- **Ritual buildings, 1 : 1.** Each unit is drawn from its own ritual building;
  the building's type decides the unit. Destroying the building kills the unit.
- **Loadouts are add-ons to the building.** A filled slot is permanent:
  changing it means demolishing the building and starting again.
- **Sacrifice.** Drawing a unit consumes a drove of slaves.
- **Population.** Feraldis huts never upgrade and the cap stays at 100, for
  slaves and thralls.
- **What a look means.** Body shape = which unit; hands, shoulders, back =
  its path; brightness of the red light = its Glow; cloth = the player's colour.

- **No limit on ritual buildings.** Slaves and blood are the limit: a player who
  draws more units than those can feed fields a host of crippled ones.

Open: how Glow is shared so that this holds (today each unit refills on its own,
so more units means more Glow in total); whether a lost unit can be
drawn again from a standing building; the two siege paths (a proposal). These
rules replace fitting at the Forge and per-unit bindings when they are built;
the trial below still uses those.

Models: `Civs/Feraldis/Bound/Lineup/`, built by `FeraldisLineupAuthor`
(posed, not animated) and photographed by `FeraldisLineupShots`.

## The Bound Trial scenario

Blue has a Great Forge, a full bank and three Barrow Reavers; Red is an
Alanthor army sent in waves. Part of the field is already soaked in blood.
The panel fits, researches and orders; it also sets the simulated veilstone
territories and Forge level that drive refill.

Code: `Civs/Feraldis/Bound/`, `Bootstrap/Scenarios/BoundTrialDriver.cs`.
