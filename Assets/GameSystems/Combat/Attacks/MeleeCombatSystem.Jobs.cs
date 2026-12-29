// MeleeCombatSystem.Jobs.cs
// The per-unit melee loop as Burst jobs (2026-10-15 perf pass). Partial of
// MeleeCombatSystem.cs.
//
// SHAPE
//   1. MeleePlanJob (parallel, read-only): every per-unit test the old loop
//      made that no other unit's turn can change — target validity, the
//      flying / buildings-only / Wall / ally rules, disarm and invulnerable,
//      the surface distance and height gate, the facing turn, MayChase and
//      the chase-anchor candidates. One plan slot per unit.
//   2. Managed: the chase destination's standability (NavGridQuery is
//      managed). A pure read of the nav grid, which nothing in this loop
//      writes.
//   3. MeleeApplyJob (Burst, main thread, .Run) walks the units IN QUERY
//      ORDER and applies each plan — the cooldown tick, target drops,
//      stop-and-face, chase writes — and STOPS at the first unit that swings.
//      The swing (the damage pipeline: armour, sect riders, Feraldis riders,
//      reflect, cleave — all managed) runs on the main thread exactly as
//      before, then the apply job resumes at the next unit.
//
// RESULT-IDENTICAL ORDER. The only state a swing changes that an earlier
// plan read is Health (damage, reflect, lifesteal, cleave, whirl): the apply
// pass reads the attacker's and the target's Health LIVE, at the same point
// in the sequence the old loop did, so a unit killed — or a target killed —
// by an earlier swing this tick is skipped / dropped exactly as before.
// Everything else a plan reads is written only through the ECB or only by
// its own unit's turn (rotation, cooldown, Target).

using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands.Types;

namespace TheWaningBorder.Combat
{
    public partial struct MeleeCombatSystem : ISystem
    {
        internal const byte MeleeSkip = 0;      // disarmed (Damage <= 0)
        internal const byte MeleeDropPre = 1;   // dropped BEFORE the target-alive test
        internal const byte MeleeIdle = 2;      // Full Gallop / invulnerable target: wait
        internal const byte MeleeInRange = 3;   // stop, face, swing when ready
        internal const byte MeleeChase = 4;     // walk to the chase anchor
        internal const byte MeleeDropPost = 5;  // dropped AFTER the target-alive test
        internal const byte MeleeCommitted = 6; // mid-swing, target stepped away: stay planted
        internal const byte MeleeHold = 7;      // waiting for a slot round a building: stand still

        internal struct MeleePlan
        {
            public byte Kind;
            /// <summary>Cooldown recovers this tick (Timer &gt; 0, not CodexFrozen).</summary>
            public byte CdDec;
            /// <summary>AttackCommand live — the drop disables it.</summary>
            public byte DropCmd;
            /// <summary>InRange: plant (not FiresOnMove).</summary>
            public byte Face;
            /// <summary>The unit carries DesiredDestination.</summary>
            public byte HasDest;
            /// <summary>InRange: the facing turn changes the rotation.</summary>
            public byte Turn;
            /// <summary>Chase: the latched anchor may be reused if still standable.</summary>
            public byte AnchorCandidate;
            /// <summary>Chase: a fresh anchor was derived (set at resolve).</summary>
            public byte NewAnchor;
            /// <summary>Chase: 1 + the unit's faction when the target is a
            /// piece of wall (NearestFree), else 0.</summary>
            public byte WallFor;
            public Entity Target;
            public quaternion NewRot;
            public float3 TargetPos;
            /// <summary>Chase: the latched anchor point (candidate).</summary>
            public float3 AnchorPoint;
            /// <summary>Chase: the fresh approach point, before the standability walk.</summary>
            public float3 FreshPoint;
            /// <summary>Chase: the final destination (filled at resolve).</summary>
            public float3 Point;
        }

        [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
        internal struct MeleePlanJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Entity> Units;
            [ReadOnly] public CombatLookups Lk;
            [ReadOnly] public ComponentLookup<Target> Targets;
            [ReadOnly] public ComponentLookup<AttackCooldown> Cooldowns;
            [ReadOnly] public ComponentLookup<Damage> Damages;
            [ReadOnly] public EntityStorageInfoLookup Storage;
            public float Dt;
            /// <summary>MeleeCombatSystemConfig.swingCommitSeconds.</summary>
            public float SwingCommit;
            /// <summary>Where BuildingAttackSlotSystem put this unit round the
            /// building it attacks (docs/Design/Navigation_And_Formations.md § 4.1).</summary>
            [ReadOnly] public ComponentLookup<BuildingAttackSlot> Slots;
            /// <summary>BuildingAttackSlotSystemConfig.slotArriveTolerance.</summary>
            public float SlotTolerance;
            /// <summary>Reach to a building's surface of a unit that throws a
            /// torch (CombatLookups.ThrowsTorch), metres. Decision 82.</summary>
            public float TorchReach;
            /// <summary>MeleeCombatSystemConfig.wallReachMetres.</summary>
            public float WallReach;
            /// <summary>How near its spot a unit counts as there: the integrator
            /// stops it within half a metre of it (UnitIntegratorSystem.StopDistance).</summary>
            private const float AtItsSpot = 0.6f;
            [WriteOnly] public NativeArray<MeleePlan> Plans;

            public void Execute(int idx)
            {
                var entity = Units[idx];
                var p = new MeleePlan { Kind = MeleeSkip };
                Evaluate(entity, ref p);
                Plans[idx] = p;
            }

            private void Evaluate(Entity entity, ref MeleePlan p)
            {
                if (Damages[entity].Value <= 0) return;   // Skip

                var cd = Cooldowns[entity];
                p.CdDec = (byte)(cd.Timer > 0 && !Lk.CodexFrozen.HasComponent(entity) ? 1 : 0);
                p.DropCmd = (byte)(CombatLookups.Active(in Lk.AttackCommand, entity) ? 1 : 0);

                var tgt = Targets[entity].Value;
                p.Target = tgt;
                p.Kind = MeleeDropPre;
                if (tgt == Entity.Null || !Storage.Exists(tgt)) return;
                if (!Lk.Health.HasComponent(tgt)) return;
                if (Lk.Flying.HasComponent(tgt) && !TargetingSystem.CanHitFlying(in Lk, entity)) return;

                // ── after the target-alive test (re-read live at apply) ──
                p.Kind = MeleeDropPost;
                if (Lk.BuildingsOnly.HasComponent(entity) && !Lk.Building.HasComponent(tgt)) return;
                if (Lk.Wall.HasComponent(tgt) && !Lk.DealsSiege(entity)) return;
                if (!CanDamageBurst(in Lk, entity, tgt)) return;

                p.Kind = MeleeIdle;
                if (CombatLookups.Active(in Lk.TempDisarm, entity)) return;
                if (CombatLookups.Active(in Lk.Invulnerable, tgt)) return;

                var myXf = Lk.Transform[entity];
                var myPos = myXf.Position;
                var targetPos = Lk.Transform[tgt].Position;
                p.TargetPos = targetPos;

                var extent = Lk.Extent(tgt);
                float surfaceDist = extent.SurfaceDistXZ(myPos);

                p.HasDest = (byte)(Lk.Destination.HasComponent(entity) ? 1 : 0);

                // A TORCH THROWER (decision 82, 2026-11-19): a melee unit
                // with a torch attacks a building from TorchReach — a short
                // ranged attack — and stands wherever it first reaches that
                // band, so it takes no slot round the building.
                // A siege engine takes the torch too (decision 119).
                bool torch = Lk.TakesTorch(tgt) && Lk.ThrowsTorch(entity);
                bool solid = Lk.Solid.HasComponent(entity);
                float reach = torch ? TorchReach : Reach(solid, solid ? Lk.Radius[entity].Value : 0f);

                // Every other attacker of a building (a ram, a unit with no
                // torch) stands on slots round its footprint
                // (BuildingAttackSlotSystem; docs/Design/Navigation_And_Formations.md
                // § 4.1): a FRONT unit swings from its slot, a WAITING or
                // OVERFLOW unit stands still behind the front until a slot
                // frees. Only while the slot names this very target.
                Slots.TryGetComponent(entity, out var slot);
                bool slotted = !torch
                    && slot.Kind != BuildingAttackSlot.None && slot.Target == tgt;
                bool midSwing = SwingCommit > 0f && cd.Cooldown > 0f && p.CdDec != 0
                    && cd.Timer > cd.Cooldown - math.min(SwingCommit, cd.Cooldown);
                float sdx = slot.Point.x - myPos.x, sdz = slot.Point.z - myPos.z;
                bool onSlot = slotted && sdx * sdx + sdz * sdz <= SlotTolerance * SlotTolerance;

                // A PIECE OF WALL CLOSES MORE GROUND THAN IT MEASURES (WallShape:
                // most of all the thin wall of level 1), so the nearest spot a
                // body can stand on may lie outside its reach, and a ram stood
                // before the wall for good without a blow (2026-12-29). Whoever
                // has come to the spot it was given strikes from there.
                bool asNearAsItGets = surfaceDist > reach && surfaceDist <= WallReach
                    && Lk.Wall.HasComponent(tgt) && AtAnchor(entity, tgt, myPos);

                if (surfaceDist <= reach || asNearAsItGets)
                {
                    if (TargetingSystem.MeleeHeightBlocks(myPos.y, targetPos.y,
                            Lk.Building.HasComponent(tgt), TargetingSystem.IsOnRampart(in Lk, entity)))
                    {
                        p.Kind = MeleeDropPost;
                        return;
                    }

                    // In reach but not on its own front slot (or with no front
                    // slot at all): walk to the slot / step back out to the
                    // waiting spot instead of swinging from inside the pile.
                    // A swing already started is finished first.
                    if (slotted && !midSwing
                        && !(slot.Kind == BuildingAttackSlot.Front && onSlot)
                        && TargetingSystem.MayChase(in Lk, entity, tgt))
                    {
                        p.Kind = MeleeChase;
                        p.AnchorCandidate = 1;
                        p.AnchorPoint = slot.Point;
                        p.FreshPoint = slot.Point;
                        return;
                    }

                    p.Kind = MeleeInRange;
                    if (!Lk.FiresOnMove.HasComponent(entity))
                    {
                        p.Face = 1;
                        var turned = TheWaningBorder.Core.MathUtil.TurnTowardXZ(myXf.Rotation, myXf.Position,
                            targetPos, Dt, TheWaningBorder.Core.MathUtil.DefaultTurnSpeed);
                        if (!turned.Equals(myXf.Rotation))
                        {
                            p.Turn = 1;
                            p.NewRot = turned;
                        }
                    }
                    return;
                }

                // A swing that has started is finished where the unit stands:
                // the target stepping out of reach does not pull the attacker
                // after it until the swing window has run. The next swing
                // needs the target in range again (the InRange branch above).
                if (midSwing)
                {
                    p.Kind = MeleeCommitted;
                    return;
                }

                if (!TargetingSystem.MayChase(in Lk, entity, tgt))
                {
                    p.Kind = MeleeDropPost;
                    return;
                }

                p.Kind = MeleeChase;

                if (slotted)
                {
                    // On its waiting slot, or inside the overflow band: stand
                    // still. Nothing to chase means nothing to circle; the
                    // next allocation moves it up when a front slot frees.
                    bool hold = slot.Kind == BuildingAttackSlot.Wait
                        ? onSlot
                        : slot.Kind == BuildingAttackSlot.Hold
                          && surfaceDist >= slot.HoldBandMin && surfaceDist <= slot.HoldBandMax;
                    if (hold)
                    {
                        p.Kind = MeleeHold;
                        return;
                    }

                    // Walk to the slot. Offered as the latched anchor, so the
                    // resolve pass takes it as-is while it stands on legal
                    // ground (no ChaseAnchor write per tick).
                    p.AnchorCandidate = 1;
                    p.AnchorPoint = slot.Point;
                    p.FreshPoint = slot.Point;
                    return;
                }

                if (CombatLookups.Active(in Lk.ChaseAnchor, entity))
                {
                    var a = Lk.ChaseAnchor[entity];
                    bool sameTarget = a.Target == tgt;
                    float dx = a.TargetPos.x - targetPos.x;
                    float dz = a.TargetPos.z - targetPos.z;
                    bool targetHeld = dx * dx + dz * dz
                        <= ChaseAnchor.RecomputeDistance * ChaseAnchor.RecomputeDistance;
                    if (sameTarget && targetHeld)
                    {
                        p.AnchorCandidate = 1;
                        p.AnchorPoint = a.Point;
                    }
                }
                float3 point = extent.ApproachPoint(myPos, reach * 0.5f);
                point.y = targetPos.y;
                p.FreshPoint = point;
                if (Lk.Wall.HasComponent(tgt) && Lk.Faction.TryGetComponent(entity, out var side))
                    p.WallFor = (byte)(1 + (byte)side.Value);
            }

            /// <summary>It stands at the spot it was given to attack this very target from.</summary>
            private bool AtAnchor(Entity entity, Entity tgt, float3 myPos)
            {
                if (!CombatLookups.Active(in Lk.ChaseAnchor, entity)) return false;
                var a = Lk.ChaseAnchor[entity];
                return a.Target == tgt && math.distancesq(a.Point.xz, myPos.xz) <= AtItsSpot * AtItsSpot;
            }
        }

        /// <summary><see cref="CombatDamageHelper.CanDamage(in CombatLookups, Entity, Entity)"/>
        /// with the Burst-safe hostility test (same rules, SharedStatic team table).</summary>
        internal static bool CanDamageBurst(in CombatLookups lk, Entity attacker, Entity target)
        {
            if (CombatDamageHelper.Frenzied(in lk, attacker) || CombatDamageHelper.Frenzied(in lk, target))
                return attacker != target;
            if (!lk.Faction.TryGetComponent(attacker, out var af)
                || !lk.Faction.TryGetComponent(target, out var tf))
                return true;
            return Alliances.AreHostileBurst(af.Value, tf.Value);
        }

        /// <summary>
        /// Applies the plans from <see cref="Start"/> on, in query order, and
        /// stops at the first unit whose swing is due (writes its index to
        /// <see cref="Stop"/>; Units.Length when the pass is finished).
        /// </summary>
        [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
        internal struct MeleeApplyJob : IJob
        {
            [ReadOnly] public NativeArray<Entity> Units;
            [ReadOnly] public NativeArray<MeleePlan> Plans;
            [ReadOnly] public ComponentLookup<Health> Health;
            public ComponentLookup<Target> Targets;
            public ComponentLookup<AttackCooldown> Cooldowns;
            public ComponentLookup<LocalTransform> Transforms;
            public EntityCommandBuffer Ecb;
            public float Dt;
            public int Start;
            public NativeReference<int> Stop;

            public void Execute()
            {
                int n = Units.Length;
                for (int i = Start; i < n; i++)
                {
                    var p = Plans[i];
                    if (p.Kind == MeleeSkip) continue;
                    var entity = Units[i];

                    // A corpse does not swing — live: an earlier swing this
                    // tick may have killed it (or a lifesteal healed it).
                    if (Health.TryGetComponent(entity, out var myHp) && myHp.Value <= 0) continue;

                    var cd = Cooldowns[entity];
                    if (p.CdDec != 0)
                    {
                        cd.Timer -= Dt;
                        Cooldowns[entity] = cd;
                    }

                    if (p.Kind == MeleeDropPre) { Drop(entity, in p); continue; }

                    // Target alive — live, for the same reason.
                    if (Health[p.Target].Value <= 0) { Drop(entity, in p); continue; }

                    switch (p.Kind)
                    {
                        case MeleeDropPost:
                            Drop(entity, in p);
                            break;

                        case MeleeIdle:
                            break;

                        case MeleeCommitted:
                        case MeleeHold:
                            if (p.HasDest != 0)
                                Ecb.SetComponent(entity, new DesiredDestination { Has = 0 });
                            break;

                        case MeleeInRange:
                            if (p.Face != 0)
                            {
                                // TargetGeometry.StopAndFace: ECB stop, rotation now.
                                if (p.HasDest != 0)
                                    Ecb.SetComponent(entity, new DesiredDestination { Has = 0 });
                                if (p.Turn != 0)
                                {
                                    var xf = Transforms[entity];
                                    xf.Rotation = p.NewRot;
                                    Transforms[entity] = xf;
                                }
                            }
                            if (cd.Timer <= 0)
                            {
                                Stop.Value = i;
                                return;
                            }
                            break;

                        case MeleeChase:
                            if (p.NewAnchor != 0)
                                TransientState.Set(Ecb, entity, new ChaseAnchor
                                {
                                    Target = p.Target,
                                    TargetPos = p.TargetPos,
                                    Point = p.Point,
                                });
                            if (p.HasDest == 0)
                                Ecb.AddComponent(entity, new DesiredDestination { Position = p.Point, Has = 1 });
                            else
                                Ecb.SetComponent(entity, new DesiredDestination { Position = p.Point, Has = 1 });
                            break;
                    }
                }
                Stop.Value = n;
            }

            private void Drop(Entity entity, in MeleePlan p)
            {
                Targets[entity] = new Target { Value = Entity.Null };
                if (p.DropCmd != 0)
                    Ecb.SetComponentEnabled<AttackCommand>(entity, false);
            }
        }

        /// <summary>
        /// <see cref="ResolveChaseAnchor"/>'s standability half, for every
        /// chasing plan: reuse the latched anchor while it stands on legal
        /// ground, else walk the fresh approach point outward until it does.
        /// Managed (NavGridQuery / PassabilityGrid); a pure read of the grid.
        /// </summary>
        private static void ResolveChasePoints(NativeArray<MeleePlan> plans)
        {
            for (int i = 0; i < plans.Length; i++)
            {
                var p = plans[i];
                if (p.Kind != MeleeChase) continue;

                if (p.AnchorCandidate != 0
                    && TheWaningBorder.Navigation.NavGridQuery.IsWorldStandable(p.AnchorPoint))
                {
                    p.Point = p.AnchorPoint;
                    p.NewAnchor = 0;
                    plans[i] = p;
                    continue;
                }

                float3 point = p.FreshPoint;
                if (p.WallFor != 0) point = NearestFree(point, (byte)(p.WallFor - 1));
                else if (!TheWaningBorder.Navigation.NavGridQuery.IsWorldStandable(point))
                {
                    float3 outward = point - p.TargetPos;
                    outward.y = 0f;
                    float len = math.length(outward);
                    if (len > 1e-4f)
                    {
                        outward /= len;
                        for (float extra = 0.75f; extra <= 3f; extra += 0.75f)
                        {
                            float3 probe = point + outward * extra;
                            if (!TheWaningBorder.Navigation.NavGridQuery.IsWorldStandable(probe))
                                continue;
                            point = probe;
                            break;
                        }
                    }
                }
                p.Point = point;
                p.NewAnchor = 1;
                plans[i] = p;
            }
        }

        /// <summary>
        /// A spot before a piece of wall, or when it lies in the ground the wall
        /// closes, the free cell nearest to it. Pushed out from the middle of
        /// the piece, as round a house, it slides along the wall: who came at it
        /// aslant was sent metres down the fence. A gate's opening is closed
        /// ground to all but its owner. The first of equals in a fixed order, so
        /// every peer takes the same.
        /// </summary>
        private static float3 NearestFree(float3 point, byte faction)
        {
            const int Around = 4;   // cells: a level 3 wall closes less than that before its box
            var at = TheWaningBorder.Navigation.NavGridQuery.WorldToCellInt2(point);
            if (at.x == int.MinValue || Free(point, faction)) return point;
            float3 best = point;
            float bestSq = float.MaxValue;
            for (int z = -Around; z <= Around; z++)
                for (int x = -Around; x <= Around; x++)
                {
                    float3 cell = TheWaningBorder.Navigation.NavGridQuery.CellCenter(at + new int2(x, z));
                    float sq = math.distancesq(cell.xz, point.xz);
                    if (sq >= bestSq) continue;
                    cell.y = point.y;
                    if (!Free(cell, faction)) continue;
                    best = cell;
                    bestSq = sq;
                }
            return best;
        }

        /// <summary>Ground a unit of this faction can stand on.</summary>
        private static bool Free(float3 p, byte faction)
            => TheWaningBorder.Navigation.NavGridQuery.IsWorldStandable(p)
               && TheWaningBorder.Navigation.NavGridQuery.IsCellPassableFor(
                   TheWaningBorder.Navigation.NavGridQuery.WorldToCellInt2(p),
                   NavLayerIndex.LayerGround, faction);
    }
}
