# Navigation, Formations & Overpass Structures — Design

Canonical design for unit commands, group movement, formations, and
multi-level (over/under) navigation. Modeled 1:1 on Age of Empires IV's
shipped system — see the research study in
[docs/Research/AoE4_Navigation_Study.md](../Research/AoE4_Navigation_Study.md)
for sources. Where this doc and code disagree, this doc wins.

## 1. Movement model (AoE4 parity)

- **Pathing = flow fields + steering**, never per-unit waypoint A\*.
  Long-range direction comes from a goal flow field (label-correcting
  integration over the nav cost grid, LOS shortcut on open ground);
  the last meters and unit-vs-unit interaction are steering only.
- **Units are never written into the pathing grid.** Crowds are resolved by
  steering (separation, avoid-moving, avoid-immobile, obstacle look-ahead),
  not by re-pathing.
- **Best path**: flow-field integration is cost-optimal over the grid by
  construction (octile metric, terrain weights, wall-clearance penalty).
  LOS-to-goal short-circuit gives straight any-angle movement on open ground.
- **A line of sight never squeezes through a corner** (2026-10-25). Every
  straight-line test on the grid — the flow LOS shortcut and a formation
  member's view of its spot — refuses a diagonal step between two blocked
  cells, the same octile rule as the flow field. A cliff edge at any angle is
  a staircase of cells; without this a line "saw" through each stair corner
  and units walked into concave cliff corners and stopped.
- **Formation slots lie on ground the army can reach** (2026-10-25). Slots
  are resolved inside the patch of walkable ground connected to the
  destination (a 4-connected flood out to the formation's radius plus a
  margin), each taking the nearest free reachable cell. Before, a slot with no
  standable ground within a small ring search kept its authored place inside
  the rock, and "standable" also accepted the shelf below a cliff — so armies
  mustering at a mountain edge left men pressed against it, who then trickled
  after the army one by one.
- **The patch grows until it holds the army; an overflow slot keeps the
  lattice** (2026-11-18). An order onto cramped ground (an AI muster inside a
  base's ring of buildings) left a reachable patch smaller than the
  formation, every slot without free ground of its own was given the
  destination itself, and its marching offset — re-derived from that slot —
  became the leader's own spot: the overflow marched stacked on the leader as
  one point. Now the patch is widened (by the formation's radius plus its
  margin, a bounded number of times) while any slot finds no free ground; a
  slot that still finds none ends on the nearest reachable cell to its
  authored place, and its MARCHING offset stays the authored lattice offset.
  Only the final spot may be crowded, never the marching shape.
- **Steering slides along a wall the way the flow is going** (2026-10-25).
  When the look-ahead finds blocked ground, the side to slide to is the
  wall's own tangent (from the blocked cells round the hit) signed to agree
  with the flow — not "right if clear, else left", which turned units
  following the flow round a mountain edge away from the way round and, in a
  concave corner, deeper into the pocket. The fixed side order remains only
  for a head-on hit, where the wall gives no direction.
- **A blocked step slides along the obstacle** (2026-10-25). When the next
  position is impassable (cost field, terrain mask, bridge deck rule, ledge
  guard — one test, `UnitIntegratorSystem.StepBlocked`) the unit slides along
  the WALL'S TANGENT (from the blocked cells round the step) instead of
  standing still — a head-on push takes the side its flow is going — and only
  then along the free axis of its step; a step with neither falls to the stuck
  tiers (wait, sidestep, escape). The axis slide alone failed on any diagonal
  wall: pushing straight into it, both axis components point into the face.
  The tangent is read from the 5 x 5 cells round the step, so a staircased
  diagonal face reads as one face, and the slide HOLDS ITS SIDE until the
  direct step is free again (reversing only when that side is blocked, at the
  wall's end): picked afresh each tick it flipped between stair steps and the
  unit shuffled in place, never counted as stuck.
- **A pinned formation member leaves its formation** (2026-10-25). A member
  whose steps stay blocked for ~3 s (`UnitIntegratorSystem.MemberReleaseTicks`)
  is released from the group and walks its own flow to its final slot, with the
  loose-unit stuck recovery behind it. Its spot can lie beyond a wall it cannot
  cross — an army many times wider than the gate it is led through — and the
  old rule (reset its stuck counter, never give up) pinned it there for the rest
  of the match.
- **A solid body is walked round** (2026-12-24). Units pass through one another;
  the crowd forces only spread them. A unit tagged `SolidBodyTag` (the Ledger, on
  its five legs) is too large for that: whoever would come within the two
  collision radii of it in the next 0.6 s, as both mean to go now, is steered
  aside (`SteeringSystem`, Layer 6). A squad parts before it and closes behind it,
  its own formation included. It is still walked through by a unit that attacks it
  or whose destination lies under it, and where there is no room beside it, as in
  a gate. Units standing still do not step aside.
- Determinism (lockstep multiplayer) is a hard constraint: integer math in
  fields, locked force order in steering, fixed iteration orders.

## 2. Group movement (AoE4 virtual-leader model)

> **2026-11-17 — three standing rules (developer: "The fix is not adding speed to
> stragglers. Armies must muster completely near their base, then march in formation.
> Obstacles must be navigated in formation. If formation has to break to pass a narrow
> spot, it reassembles right after it and continues").** They override anything below
> that disagrees:
> 1. **No speed bonus.** A member out of place catches up at **its own top speed at
>    most** (its stat times its own slows and hastes) — never above it. The "+40%" /
>    catch-up multiplier below no longer lifts anyone past their own speed; the wheel
>    rate is sized from what the leader gives up in a turn (`WheelSpeedFloor`), and a
>    pivot from the group speed.
> 2. **The army musters** near its base before it marches and leaves when
>    `musterGatherFraction` of it has gathered (`SimpleAISystem.asset`, Game_AI.md;
>    decision 95). Whoever has not arrived is LEFT OUT of that army — it does not
>    trail the march, it follows with the next reinforcement group.
> 3. **Re-form after a narrow spot.** While more than `1 - openGroundShare` of the
>    formation's spots stand in rock or water it is squeezing through a ramp or ford and
>    walks on as a column; back on open ground the leader **slows to
>    `columnWaitSpeed` of its pace** while more than `columnWaitFraction` of the members
>    are over `columnLagMetres` from their spots, then continues (decision 98: it used to
>    stand still for a single laggard, which froze a formation on a fresh order). A member that makes NO progress toward
>    its spot is still dropped by the tether fuse, so a wedged unit cannot hold an army.
>    The formations one split order makes march as a **convoy**: one more than
>    `convoyGapMetres` nearer the destination than the hindmost slows to the same
>    `columnWaitSpeed` until the hindmost closes up. All on
>    `FormationGroupSystem.asset`.

When N ≥ 2 movable units receive one move / attack-move order:

1. A **formation group** is created with a **virtual leader** that paths to
   the clicked destination, starting from the army's current pose (see 7).
2. **Formation spots** are laid out around the leader (see §3) and assigned
   to units by type-rank first, then nearest-slot to minimize crossing.
3. Each unit steers to its moving spot. **If a unit has no line of sight to
   its spot**, it falls back to following the flow field toward the
   destination until the spot is visible again.
4. **Cohesion gate**: only units within the cohesion range
   (**12 m ≈ "a few tiles"**) of the group centroid at order time travel in
   formation; outliers path independently to the destination.
5. **Group speed = slowest member's speed** (members inside the cohesion
   range only).
6. **Members track their spot's VELOCITY, not its position.** A member is
   commanded its spot's own velocity — the leader's step plus the tick's
   rotation applied to the arm out to that spot — plus a proportional pull
   toward it, capped at **+40%** of the group speed.
   - Aiming a member AT its spot is pure pursuit, and pure pursuit only
     converges while the target moves the way the pursuer does. That holds
     for the body of a formation on a straight line and fails everywhere
     else: a flank unit in a wheel has a spot moving almost entirely
     sideways, and chasing it **orbits** — measured at 2.1 complete circles
     per 45° corner for the inner wing.
   - The velocity term is what makes a wheel work at all: the outer flank is
     told to ride forward and the inner flank to give ground, which is the
     difference between ranks wheeling and ranks scattering.
   - This subsumes what used to be four separate speed tiers, a lateral
     correction gain and a don't-steer-backwards rule. Behind, the pull
     points forward and adds speed; ahead, it points back and removes it;
     abeam, it angles the heading. Each was an approximation of this law
     with its own failure mode.
7. Formation **facing = direction of travel**, reached by TURNING, not by
   snapping. No manual facing control.
   - A new order **starts the group in the pose the army is already in**,
     recovered by fitting the remembered slot lattice to the units' live
     positions. Snapping facing to the new bearing teleports every spot, so
     a corner became a scramble rather than a turn. A body of units that is
     not actually in the formation (RMS fit > 2 m) still snaps — for a first
     order, facing the destination is correct.
   - The leader then **wheels**: it travels along its OWN facing and rotates
     toward the flow direction at a bounded rate. Travelling along the flow
     while the facing lags is a *crab* — the lattice points one way, the
     group slides another, and the spots drag sideways through the units
     standing in them.
   - **Turn rate = (catch-up headroom) ÷ (formation radius)**, capped at 1.2
     rad/s, with a 0.05 rad/s anti-deadlock floor only. The outermost slot is
     dragged `ω × radius` sideways and a member has only 40% of its speed
     spare, so this is a hard physical budget: **the floor must never be big
     enough to override it.** At 0.25 it was — a siege train makes the army
     15 m deep *and* drops the group speed to the catapult's, so the floor
     demanded three times the sideways speed the rearmost engine had.
   - Deep, slow armies therefore wheel slowly (a 45° corner: ~2.5 s for
     infantry, ~10 s with siege). That is not a bug to tune away. The leader
     keeps its forward speed through the turn, so the formation sweeps a wide
     arc rather than stalling — shorten the army if a tighter turn is wanted.
   - Forward speed eases by **cos(heading error)**, floored at **50%**, so a
     corner costs tempo without stopping the army dead.
   - Past **~100°** the formation does not wheel, it **re-forms** on the new
     bearing. An about-face at flank-limited rate is ten seconds of pivoting
     on the spot, which is the kiting failure this system exists to prevent.
   - **A blocked leader does not fake arrival.** When the cell ahead along
     the facing is blocked (a corner the slow wheel has not come round yet):
     if the heading error exceeds `stallHeadingToleranceRadians` (0.35 rad),
     the leader **pivots in place** at `catch-up speed ÷ radius` — with no
     forward motion a member's whole catch-up speed is free for the sideways
     drag, not just the 40% headroom — and that is not a stall. Otherwise it
     **steps along the flow direction**, which the goal field routes round
     the blocker. Only when that is blocked too does a stall tick count, and
     after `StallReleaseTicks` (120) the group is **released**: every member
     detaches and walks on to its own final slot on its own flow. It used to
     flip to Arrived, snapping every spot to its final slot mid-route and
     dissolving the group four seconds later far from the destination.
8. **Slots are remembered across orders** (`FormationSlotMemory`, by index,
   guarded by a layout key). Without this, each order re-derives the
   assignment from positions measured along the NEW travel axis, so every
   turn reshuffles who stands where and the army trades places instead of
   turning. The memory outlives group dissolution — which happens on every
   arrival — and is cleared only when a unit genuinely leaves formation
   (plain move, attack-move).
9. **Arrival**: the leader stops at the destination, spots freeze, units
   settle into spots and hold. The group does **not** dissolve the moment
   the leader arrives — rear ranks are still walking then. Each member keeps
   its formation state (and the same-formation push exemption) until it
   settles within stop distance of its own slot, and is detached then; a
   settle timeout (`FormationGroupSystem.asset`, 4 s) releases whoever is
   left. Formation members are exempt from the crowd-arrival rule and from
   StuckRedirect — the group has its own stall and tether handling — and the
   integrator's hard-stuck give-up never cancels a member's order (that read
   as "settled" and detached it mid-march); it only resets the stuck counter.
   - **The push exemption is keyed on the formation ORDER**
     (`FormationSlotMemory.GroupKey`), not only the live group. A settled
     member has detached, so keyed on the live group alone the front rank
     shoved the rear ranks walking in behind it. Units sharing a key do not
     separate/avoid each other unless one of them is chasing a target (a
     fight still separates). The key is cleared by any order that takes a
     unit out of formation.
   - A member released by the settle timeout keeps the formation's exemption
     from the steering arrival fade, and the crowd-arrival rule ignores
     formation-mates as blockers (they cannot push it, so they cannot stop it
     reaching its slot); a foreign unit on its slot still settles it.
   - **A unit still walking an order holds the point it stands on, on the
     ground** (2026-10-25). The crowd-arrival rule lets a mover stop short
     when another unit sits on its goal. From 2026-10-20 a unit itself still
     walking a move was never such a blocker, so that a file spread along a
     wall-walk would not stop short where a man bound further on crossed
     another's slot. That exemption now applies only ON THE WALL-WALK: on the
     ground every AI move is such an order, and a dozen men sent to one point
     never counted each other, so none arrived and they jostled there for
     good (the AI's musters timed out waiting for them).
10. **Combat pulls a member out of rank, not out of the group**: a member
    that auto-acquires a target fights individually at its own speed, but
    stays on the group's roster; when its target dies or is dropped (leash)
    while the group still exists, it walks back to its slot and rejoins. An
    **explicit** attack order on a member detaches it for good. Re-issuing a
    move order re-forms.
    - While travelling on an attack-move, members hold rank until 20 m from
      the destination unless hit within the last **2.5 s** (see
      [Stances.md §5](Stances.md#5-orders-outrank-stances)).
    - **Group speed** is the slowest member's *effective* speed — base speed
      times its debuffs/buffs (SpellDebuff, BorderDebuff, SpellBuff) — and
      each member's speed override is pre-divided by its own multiplier, so a
      slowed member does not silently lag the formation it is in.
    - **The leader holds for a battle.** While strictly more than
      `engagedHoldFraction` (0.34) of the roster is engaged, the leader
      stops, and the tether fuse and stall counter pause. After arrival the
      settle timer is **frozen while any member is engaged**, so the group
      still exists when its fighters come back for their slots. A skirmisher
      or two peeling off does not stop the army.
    - **A fight at the goal does not hold it (2026-12-28).** Whoever fights
      something within `goalFightMetres` of where the formation is going to
      stand does not count towards that share: the leader walks on, and the
      rear ranks close up and join. It used to stop there too. With the first
      third at the building they had come for, two thirds stood some 14 m off
      in rank and watched until it fell: the curse's waves fought like that
      all the time (13 of 37 at a mine), and so did armies.
    - The **tether fuse** (drop the one member that cannot keep up) fires
      while the leader is easing for a straggler and the worst member
      **offset** (distance to its spot, in any direction — the same number
      that triggers the ease) fails to improve by `tetherProgressEpsilon`
      (0.1 m) for `TetherReleaseTicks` (120). The victim is the member
      holding that offset, and only while it is outside the ease-engage
      threshold. It used to measure behind-ness for progress and victim while
      the ease used distance, so a member wedged sideways kept the ease on
      and the fuse ejected a well-placed member with a tiny lag instead.
11. **Villagers / worker units never form up** — they path independently
    (matches AoE4).
12. **Multiplayer**: a formation order is ONE replicated lockstep command
    (`FormationOrder`: unit network ids sorted ascending and delta-encoded
    in base 36, destination, shape, attack-move flag; split into
    continuation commands above 60 units so no datagram fragments). Every
    peer builds the same `FormationGroup` from identical state; ties in the
    slot assignment break on network id, never on entity index. Formation
    orders used to degrade to per-unit slot moves under lockstep, so
    multiplayer armies arrived in shape but never held it en route.
13. **Idle form-up** (`IdleFormUpSystem`, every faction including humans)
    re-forms an idle cluster in the **shape it last marched in**
    (remembered in `FormationSlotMemory`), treats the members of one
    just-arrived formation as that formation — never as "new faces", never
    split between two clusters — and leaves a settled formation alone.
    **Units stay where they were placed (2026-10-22):** it tidies ONLY
    units that have never taken an explicit order — freshly trained units
    gathering at a rally point — and once it has formed them up they count
    as ordered. A unit that has received any order (move, formation move,
    attack, attack-move, patrol, stop, hold, a work order; from a player or
    the AI) carries `PlacedByOrder` for life and is never re-arranged: an
    army parked along a cliff edge stays exactly as the player placed it.
    The rally walk itself is a plain destination, not an order.

### 2.11 Soldiers going to the same place travel in formation (2026-11-04)

Developer's rule, for the player's group orders and the AI alike; workers exempt.

- **An order splits, it does not abandon.** Soldiers within `splitLinkRadius` of
  each other form one formation; a spread-out order becomes one formation per
  cluster (`splitMaxFormations` at most; scraps within `splitMergeRadius` join a
  neighbour). Each marches on its own compact lattice with its own leader and
  settles into the WHOLE order's slots at the destination.
  `FormationMoveCommandHelper.TrySplitOrder`. Only a soldier with nobody near
  him walks alone.
- **A soldier leaves the ranks only to fight**, then rejoins. The stall and
  tether releases remain as the last resort of a physically wedged group.
- **A repeat AI order keeps the march going** (`repeatOrderKeepRadius`); a real
  change of destination wheels the formation. A player's click always counts.
- **One path per formation.** A marching member reads its group's goal field
  (`FormationMemberState.FieldGoal`, `GoalFlowQuant.TryFieldGoal`), not one field
  per slot; a unit that can see a near goal holds no field. All factions share
  the 48 cached fields, and with one per slot a late match wanted over 200.
- **No straight line into the rock.** A unit with no field answer keeps its last
  heading while the field is refreshed and otherwise waits; the leader waits too,
  and counts as a seeker of its own field. Only loose flyers, a unit on a layer
  traversal, one standing on a closed cell and one beyond a capped sweep walk the
  direct bearing. The leader follows the same exceptions (2026-12-28): where soldiers
  stand all round a node or a building it starts in the middle of it, on a closed
  cell, which no field ever covers; it walks straight out of it. It asks for the way
  over a bridge only where the map has bridges. It used to wait for good in both
  cases, so a group with no way to its goal was never released, and kept its field
  meanwhile: ten such groups of guards held every field the curse may have, and none
  of its waves could march.
- **The field pool is 488, shared fairly** (`GoalFlowFieldSystem.SlotCountDefault`,
  about 512 MB on the largest map, proportionally less on smaller ones). The curse holds at most `CurseSlots`; the rest
  is split equally among the living players, and an eliminated player's share goes
  to the others. A share is a guarantee: a player may borrow what others leave free,
  and with the pool full a player under its share takes a slot back from whoever is
  furthest over. Players also take turns in the integration batch (8 fields a
  batch), formations before lone soldiers.
- **Reuse.** A goal with no field of its own walks a live field of the same faction
  within about 24 m whose goal can see it, where that field covers the unit's cell.
  Goals in one 8 m bucket share the answer, asked for the lowest of their cells: it
  used to be the goal of whoever came first in memory, which is not the same unit
  after a save (2026-12-28, Replays_And_Saves.md §2). Whoever borrows a field also
  renews it when the ground has changed, as if it were its own (2026-12-28); while
  that is done the borrowers keep their heading.
  A unit or formation that can already see a near goal holds no field at all.

### 2.12 Nobody walks on the spot (2026-12-28)

Counted over a 40-minute match of four computer players: units on the move, with
nobody to fight, spent 1.5 to 6 % of their lives getting nowhere (20 s inside 8 m).
Seven causes, and the rule for each:

- **A goal shut in by walls has a way too.** Where walls, buildings or somebody
  else's gates close every way in, the way leads to the wall, at the place where
  the shortest way in would pass it; through a gate rather than through the wall
  when both are near. There the unit stands, before the wall: its order is done.
  It used to have no way at all and walked the straight line, into the foot of
  whatever cliff or moat lay on it, and an army at a walled keep stood a hundred
  metres from its gate. Workers do not stand there: their order is given up, so
  that somebody notices. A goal shut in by rock or water alone still has no way.
- **The last metres a unit finds by itself.** A field leads to the middle of an
  8 m square, and that may lie on the other side of a house or a node. Within
  16 m of a goal it cannot see, a unit looks for the way round what stands
  between; only when there is none so near does it go by the field.
- **A post that has been built over moves**, to the open ground nearest to it. So
  does the place a newly trained unit gathers at. (Nobody can stand inside a
  building: its guards came back to one corner of it again and again.)
- **Two detours to a goal, then the unit stands where it is.** The count holds as
  long as the goal is the same. It used to start afresh whenever a detour was
  walked, so the limit was never reached and a unit went to and fro for good.
- **A part of an army knows whose it is.** A formation split off an order takes
  its side from any of its soldiers. It asked only those near the middle of the
  army; a part with none there belonged to nobody, and its own gates were shut
  to it.
- **Who stands inside rock gets out**, to the nearest open ground, however high
  the edge is.
- **A borrowed way is kept up like one's own** (§2.11, Reuse). Those who borrowed
  a field kept it alive, but nobody worked it out anew once its owner had gone
  elsewhere: it led two workers into what had been built since, and they stood
  before it for four minutes.

## 3. Formation set (AoE4 parity)

Formation choice persists per selection; changing it re-slots immediately,
even standing still. All formations are built perpendicular to travel
direction. Base spacing: **2.0 m between unit centers** (existing value).

| Formation | Shape |
|---|---|
| **Default (Box)** | Rectangle ~2:1 width:depth in unit counts |
| **Line** | Wide, 1–2 ranks deep |
| **Wedge** | Pyramid: 1 at head, each rank +2 |
| **Staggered** | Same counts as Box, **2× spacing**, alternate ranks offset half a step (no unit directly behind another) |

**Type layering (front rank → back rank):**

| Rank | Who | Notes |
|---|---|---|
| 0 | **Heroes** | `UniqueUnitTag`. Tested before cavalry, so a mounted hero leads rather than joining the screen |
| 1 | **Cavalry & scouts** | Half screen the front, a quarter cover **each flank** — see below |
| 2 | Melee infantry | |
| 3 | Ranged | |
| 4 | **Support / magic** (healers) | Between the line and the siege, so they can reach the line without standing in it |
| 5 | **Siege** | Rearmost, at **2× spacing** — a catapult is not a spearman with more health |
| 6 | Economy / workers | |

Siege used to sit *ahead* of support, which put engines in front of the
people everything else exists to protect.

**Cavalry wings.** Half the cavalry rides in front, a quarter covers each
flank as a column abeam the body. The split rounds **toward the front**,
because a wing of one is not a wing: two knights both ride ahead, and the
wings only appear at four. Wings need a body to screen — all-cavalry keeps
its block. The flank gap equals the front-to-back block gap, so the
formation reads at one spacing in both axes.

**Blocks are separated by `TypeGapPitches` (2) row pitches**, scaled up to
the roomier of the two ranks where they differ — so the gap in front of a
siege train is a siege-sized gap.

The layout is computed in exactly one place,
`FormationMoveCommandHelper.BuildLayout`, which takes a rank census and
returns slot offsets. Anything that needs to know the shape — including
scenarios that spawn an army already in formation — calls it rather than
re-deriving it, because a spawn that disagrees with the layout by more than
the pose-fit tolerance makes the first order snap instead of continue.

## 4. Command semantics

- **Right-click = context command** (move / attack / gather / build / repair /
  garrison), **Shift+right-click = queue**, **A = attack-move**,
  **Patrol**, **Stop**, and the three stances **G** Aggressive / **D**
  Defensive / **H** Hold Position (see [Stances.md](Stances.md)). Idle units
  auto-engage by stance and are leashed to their guard point; units on ramparts never chase off
  the wall. (All existing behavior, kept.)
- Move / attack-move orders on multi-selections use the current formation.
- **Right-drag = ordered arrival facing** (2026-10-15). Press on open ground,
  drag past a few pixels (`WorldClickInput.asset` `dragThresholdPixels`),
  release: the formation is centred on the PRESS point and its final slots
  face along the drag. The group still marches facing its route (the lattice
  wheels with the leader as in §2); only the arrival layout — each member's
  `SlotWorld` — is built around the ordered facing, so the ranks turn onto it
  as they settle. The ghost shown while dragging is
  `FormationMoveCommandHelper.BuildPlan` with the same facing, never a copy of
  the layout. The facing rides the `FormationOrder` flag word as two 10-bit
  signed components (`CommandRouter.PackFacing`), quantised before ANY path
  uses it, so local, replayed and remote executions agree. A plain click (no
  drag), Shift-queueing and every context target are unchanged.
- **Right-drag length = formation width** (2026-10-20). Developer: "when an
  army is selected, right clicking and dragging should also let you decide the
  width of the formation. Closer to the destination point -> broader
  formation, farther away -> thinner formation. The rotation is directed by
  mouse direction relative to the point (like it is now)." The ground distance
  from the press point to the cursor sets the FRONTAGE — the most units a type
  block's rank may hold. A short drag (`widthNearMetres` or less in
  `WorldClickInput.asset`) is the broadest: every type block in a single rank
  (at most `widthMaxColumns`). A long drag (`widthFarMetres` or more) is the
  thinnest: `widthMinColumns` per rank, a deep column. Between, linear. Each
  block is then cut into even ranks of at most that many (front ranks take the
  remainder), so the type stack, the gaps and the cavalry wings keep their
  rules; the **Wedge** keeps its pyramid and ignores the width. A plain click
  keeps the shape's default rows. The ghost is `BuildPlan` with the same
  column count. The count rides the `FormationOrder` command in
  `SecondaryTargetId` bits 16-23 (the unit count stays in the low 16 bits), so
  an older replay — zero there — replays at the default width
  (`FormationMoveCommandHelper.BuildLayout(census, shape, columns, …)`).
- A selected formation draws **one** movement line, from its virtual leader to
  its destination; units out of the group draw their own.
- Rally points support target entities and shift-queued chains.

### 4.1 Attacking a building — slots round the footprint (2026-11-18)

> **2026-11-19, [decision 82](Unification_Decisions_2026-10-03.md): torch throwers take no
> slot.** A melee unit with a torch attacks a building from its torch reach
> (`MeleeCombatSystem.asset`) and stands wherever it first reaches that band. The slots below
> now serve only the ram and melee units with no torch.

Developer: "Sending an army to attack a building results in units rushing too
close together and stacking. The units that do stay behind go in circles when
they should try to go around the target searching for a free spot to attack it
or stay put, waiting for one of the frontliners to die and take its place."

Every melee attacker used to walk to the point of the footprint nearest to
itself, so an army arriving from one side aimed at one spot; the ones that did
not fit kept chasing it (a chaser never counts as "arrived in a crowd") and the
stuck recovery re-aimed them a little further round each time — the circling.

The rule (AoE-style), for melee units on the ground attacking a building with
a footprint:

- **Two rings of slots.** Round the footprint edge, inside melee reach, a
  FRONT ring of slots spaced along the edge; behind it a WAITING ring. Slots on
  impassable ground are pushed outward until they stand, or dropped.
- **One unit per slot, no stacking.** A wide unit (cavalry, a ram) keeps the
  slots beside it free — two claimants' slots are at least their summed radii
  (scaled) apart.
- **Holders keep their slots.** The rest, nearest the building first, take the
  nearest free front slot, walking round the building to it when this side is
  full; then the nearest free waiting slot.
- **No slot means stand still, never circle.** A waiting unit walks to its
  waiting slot and holds there; one with no slot on either ring stops in the
  band behind the waiting ring. A unit in reach but not on its own front slot
  walks to it (or steps back out) instead of swinging from inside the pile.
- **A freed slot passes back.** Slots are re-allocated on a fixed cadence; when
  a front-liner dies or leaves, the nearest unit — the one waiting behind it —
  takes its place.

Walls keep the plain nearest-point approach (only siege hits them). A piece of
wall closes more ground than it is thick, most of all a palisade and the thin
wall of level 1, so its nearest free spot can lie outside a ram's reach: **a ram
that has come as near to a wall as the ground lets it strikes from there**
(2026-12-29; it used to stand before such a wall for good without a blow; the
farthest it may stand off is on `MeleeCombatSystem.asset`). Ranged
units are unchanged: they halt wherever they first reach their range ring.
Spacing, stand-off, waiting-ring offset, overflow band, tolerance and cadence
are on `BuildingAttackSlotSystem.asset`; code `Systems/Combat/Attacks/
BuildingAttackSlotSystem.cs` (allocation) and `MeleeCombatSystem.Jobs.cs`
(walk / swing / hold).

## 5. Gates, walls & overpass bridges (dual-level navigation)

The world has **two nav layers at the same XZ**: layer 0 (ground) and
layer 1 (rampart / deck). BFME2-gate rule: **the same footprint can be
walkable both on top (over) and underneath/through (under)**.

- **Walls** (2026-12-26): ground layer blocked. **Only a level 3 wall has a walk**,
  and it uses the overpass bridges' machinery (`NavDeckNodes`): every cell of it
  is a deck cell with a node of its own over the blocked ground. Differences to
  a bridge: the cells come and go with the wall's pieces (`WallWalkSystem`,
  `WallWalks`); ground and walk are joined by **lifts** in hubs, towers,
  emplacements and gates and by the rubble of a breach, extra steps in the
  planner (`NavDeckNodes.LiftAt`), ridden in `WallLiftSystem`; and a lift takes
  foot units of its owner's side only
  ([Age_1_Alanthor.md § The wall-walk](Age_1_Alanthor.md)). A unit on a walk
  keeps `NavLayerIndex.LayerRampart`, which is what combat, the AI and the panels
  go by. The climb portals and the per-unit wall-top paths of before are gone.
- **Gates**: ground layer *conditionally* passable — owner + allies only,
  blocked for everyone while **locked**; at level 3 the walk goes on over the
  arch. (Allies: the way led them through, and until 2026-12-28 the step itself
  was refused to all but the owner.) Lock/unlock is a dynamic nav property, not a geometry change.
- **Overpass bridges** (new structure class): a deck spanning ground that
  remains walkable underneath.
  - **Under**: ground-layer cells beneath the deck keep their normal terrain
    cost — any unit walks under the bridge freely, no faction filter.
  - **Over**: deck cells are layer-1 walkable for **all factions** (a bridge
    is a road, not a fortification).
  - **Ramps** at both ends lie on the ground; units path onto/off the deck
    automatically when the deck route is cheaper — one order, no special input.
- Access filters (AoE4 parity): allies go up a wall by its hubs, towers,
  emplacements and gates from either side; enemies only via breaches (destroyed
  segments); enemies never descend via gates/towers.

## 6. Explicit non-goals

- No RVO/ORCA velocity-obstacle avoidance (AoE4 doesn't use it).
- No manual formation facing (AoE4 has none).
- No aggressive/defensive stance matrix — Hold Position only.
- No per-unit waypoint A\* for ground movement.
