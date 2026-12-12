// CommandRouter.Replication2026.cs
// The six player actions that still wrote ECS directly, brought under lockstep.
//
// Each of these was a UI button reaching into the EntityManager itself, so the
// effect existed on the clicking peer and nowhere else: one player saw a sect
// power land, the other saw their units die to nothing; one saw a wall become a
// tower, the other kept shooting at a wall. Because none of them had a command
// type, there was no replication path to fix — only a bypass to close.
//
// They all follow the shape the earlier conversions established:
//   * the ISSUING peer validates and pays (affordability, cooldown, slot rules)
//   * every peer applies the MUTATION, recomputing anything derivable
//   * the lockstep payload carries only what cannot be recomputed
//
// docs/Multiplayer_LAN_Readiness.md, docs/Multiplayer_Audit.md

using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Data;
using TheWaningBorder.Sects;

namespace TheWaningBorder.Core.Commands
{
    public static partial class CommandRouter
    {
        // ═══════════════════════════════════════════════════════════════
        // SECT ACTIVE POWERS
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Cast a sect's active power at a ground target. The most
        /// consequential of the unreplicated actions: these do AoE damage and
        /// spawn strikes, so a cast that existed on one peer only made the two
        /// worlds disagree about who was alive.
        /// </summary>
        public static void IssueSectPower(EntityManager em, Faction faction, string sectId,
            int tier, float3 targetPos, CommandSource source = CommandSource.LocalPlayer,
            Entity targetEntity = default)
        {
            if (string.IsNullOrEmpty(sectId)) return;

            if (ShouldQueueForLockstep(source))
            {
                // Cooldown is checked on BOTH sides: here so the caster gets
                // immediate feedback, and again inside Fire on every peer so a
                // replayed cast cannot fire a power that is not ready.
                if (!SectActivePowerHelper.CanFire(em, faction, sectId, tier)) return;

                // A single-target power is cast ON an entity (docs/Design/
                // Spells.md §6): its network id rides SecondaryTargetId (0 =
                // none) and Fire re-checks the pick on every peer. An entity
                // with no network id cannot be named on the wire, so the cast
                // is refused here rather than dropped everywhere else.
                int targetId = 0;
                if (targetEntity != Entity.Null)
                {
                    targetId = GetNetworkId(em, targetEntity);
                    if (targetId <= 0) return;
                }

                LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                {
                    Type = LockstepCommandType.SectPower,
                    EntityNetworkId = (int)faction,   // no entity — the faction IS the caster
                    BuildingId = sectId,
                    TargetEntityId = tier,
                    SecondaryTargetId = targetId,
                    TargetPosition = targetPos
                });
            }
            else
            {
                SectActivePowerHelper.Fire(em, faction, sectId, tier, targetPos, targetEntity);
            }
        }

        /// <summary>
        /// Alanthor Ranging Shot (faction-wide siege active). Returns false
        /// when it would not fire, so the button can say why. Under lockstep
        /// the check is a dry run here and the real trigger runs on every
        /// peer in <see cref="RangingShotDirect"/>, which re-checks.
        /// </summary>
        public static bool IssueRangingShot(EntityManager em, Faction faction,
            CommandSource source = CommandSource.LocalPlayer)
        {
            if (ShouldQueueForLockstep(source))
            {
                if (!TheWaningBorder.Abilities.AlanthorActiveHelper
                        .TriggerRangingShot(em, faction, dryRun: true)) return false;
                LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                {
                    Type = LockstepCommandType.RangingShot,
                    EntityNetworkId = (int)faction,   // no entity — the faction casts it
                });
                return true;
            }
            return RangingShotDirect(em, faction);
        }

        /// <summary>Post-lockstep application. Every peer runs this.</summary>
        public static bool RangingShotDirect(EntityManager em, Faction faction)
            => TheWaningBorder.Abilities.AlanthorActiveHelper.TriggerRangingShot(em, faction);

        // ═══════════════════════════════════════════════════════════════
        // RESIGN (the pause menu, 2026-10-28)
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// The local player gives up the match. It is an ORDER, not a scene
        /// change: EliminationSystem retires the faction on every peer at the
        /// same tick (its assets self-destruct, an EliminatedFactionRecord
        /// marked Resigned is appended), and the player's own screen then
        /// goes through the ordinary defeat flow - the victory panel and the
        /// Game Review - rather than straight to the menu. Under lockstep the
        /// order travels the command stream, so a replay reproduces the exit
        /// and the other peers see the faction fall.
        /// </summary>
        public static void IssueResign(EntityManager em, Faction faction,
            CommandSource source = CommandSource.LocalPlayer)
        {
            if (ShouldDropCommand(source)) return;
            if (ShouldQueueForLockstep(source))
            {
                LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                {
                    Type = LockstepCommandType.Resign,
                    EntityNetworkId = (int)faction,   // no entity — the faction resigns
                });
                return;
            }
            ResignDirect(em, faction);
        }

        /// <summary>Post-lockstep application. Every peer runs this.</summary>
        public static void ResignDirect(EntityManager em, Faction faction)
            => TheWaningBorder.Core.EliminationSystem.RequestResign(em, faction);

        // ═══════════════════════════════════════════════════════════════
        // RELIGION PURCHASES (docs/Design/Religion.md §1.1, §3.1)
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Spend Religion Points (or, for the Tithe, resources for one RP).
        /// The issuing peer checks affordability for feedback; every peer
        /// spends and applies at the same tick in
        /// <see cref="ReligionPurchaseDirect"/>, which re-checks.
        /// </summary>
        public static bool IssueReligionPurchase(EntityManager em, Faction faction,
            ReligionPurchaseKind kind, string sectId, CommandSource source = CommandSource.LocalPlayer)
        {
            if (ShouldDropCommand(source)) return false;
            if (!ReligionPurchases.CanBuy(em, faction, kind, sectId, out _)) return false;
            string payload = kind == ReligionPurchaseKind.Tithe ? "Tithe" : sectId ?? kind.ToString();

            if (ShouldQueueForLockstep(source))
            {
                LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                {
                    Type = LockstepCommandType.ReligionPurchase,
                    EntityNetworkId = (int)faction,   // no entity — the faction buys
                    TargetEntityId = (int)kind,
                    BuildingId = payload,
                });
                return true;
            }
            return ReligionPurchaseDirect(em, faction, kind, payload);
        }

        /// <summary>Post-lockstep application. Every peer runs this.</summary>
        public static bool ReligionPurchaseDirect(EntityManager em, Faction faction,
            ReligionPurchaseKind kind, string sectId)
            => ReligionPurchases.TryBuy(em, faction, kind, sectId);

        /// <summary>Post-lockstep application. Every peer runs this.</summary>
        public static void SectPowerDirect(EntityManager em, Faction faction, string sectId,
            int tier, float3 targetPos, Entity targetEntity = default)
            => SectActivePowerHelper.Fire(em, faction, sectId, tier, targetPos, targetEntity);

        // ═══════════════════════════════════════════════════════════════
        // RELIQUARY ABILITIES (Antiquity)
        // ═══════════════════════════════════════════════════════════════

        /// <summary>Scry (0) / Lockout (1) target the ground; Vision (2) is self.</summary>
        public static void IssueReliquaryAbility(EntityManager em, Entity reliquary, int ability,
            float3 targetPos, CommandSource source = CommandSource.LocalPlayer)
        {
            if (reliquary == Entity.Null || !em.Exists(reliquary)) return;

            if (ShouldQueueForLockstep(source))
            {
                int networkId = GetNetworkId(em, reliquary);
                if (networkId <= 0)
                {
                    ReliquaryAbilityDirect(em, reliquary, ability, targetPos);
                    return;
                }

                LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                {
                    Type = LockstepCommandType.ReliquaryAbility,
                    EntityNetworkId = networkId,
                    TargetEntityId = ability,
                    TargetPosition = targetPos
                });
            }
            else
            {
                ReliquaryAbilityDirect(em, reliquary, ability, targetPos);
            }
        }

        public static void ReliquaryAbilityDirect(EntityManager em, Entity reliquary,
            int ability, float3 targetPos)
            => TheWaningBorder.Sects.ReliquaryHelper.Fire(em, reliquary, ability, targetPos);

        // ═══════════════════════════════════════════════════════════════
        // WALL PLACEMENT (hub + extend)
        //
        // Wall hubs/segments used to be created straight from the click
        // handler (and from the AI's wall doctrine), outside the command
        // stream. Beyond the walls existing on one peer only, the off-tick
        // entity creation consumed NetworkId slots on that peer alone and
        // shifted every later id assigned in the same tick — corrupting
        // UNRELATED commands. Both paths now ride these two opcodes; the
        // spend happens in the executor on every peer.
        // docs/Multiplayer_Desync_Sweep_2026-08-16.md
        // ═══════════════════════════════════════════════════════════════

        /// <summary>Wall hub. Worker-driven 5 s construction by default;
        /// <paramref name="autoBuild"/> = the AI/extend flavour that
        /// self-builds in 30 s with no worker. <paramref name="palisade"/>
        /// raises a Palisade hub instead of a stone one — they are different
        /// buildings (docs/Design/Age_0.md § Palisade).</summary>
        public static void IssuePlaceWallHub(EntityManager em, float3 pos, Faction faction,
            bool autoBuild = false, CommandSource source = CommandSource.LocalPlayer,
            bool palisade = false)
        {
            if (ShouldDropCommand(source)) return;

            if (ShouldQueueForLockstep(source))
            {
                LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                {
                    Type = LockstepCommandType.PlaceWallHub,
                    EntityNetworkId = (int)faction,
                    // bit 0 autoBuild, bit 1 palisade.
                    TargetEntityId = (autoBuild ? 1 : 0) | (palisade ? 2 : 0),
                    TargetPosition = pos
                });
            }
            else
            {
                PlaceWallHubDirect(em, pos, faction, autoBuild, palisade);
            }
        }

        /// <summary>Executor — every peer. Validates + spends, then creates
        /// the hub exactly as the old click handler did.</summary>
        public static Entity PlaceWallHubDirect(EntityManager em, float3 pos, Faction faction,
            bool autoBuild = false, bool palisade = false)
        {
            // Only a faction that may raise this kind of wall (palisade: Age 0
            // and Feraldis; stone: Alanthor) — before the spend, every peer.
            if (!TheWaningBorder.Entities.WallTiers.CanBuild(em, faction, palisade)) return Entity.Null;
            string hubId = TheWaningBorder.Entities.AlanthorWall.HubIdFor(palisade);
            // The hub stands on the 2 m build grid like every other building
            // (2026-12-08; it was exempt from 2026-09-24). A drawn wall's
            // curve is shifted onto the snapped hubs by SnapWallPath before
            // it gets here, so snapping again is a no-op for it.
            // docs/Design/Build_Grid.md § 5
            pos = BuildGrid.Snap(pos, hubId);

            // Own ground only — before the spend (WallLineOnOwnGround).
            if (!WallPointOnOwnGround(em, faction, pos)) return Entity.Null;

            if (!BuildCosts.TryGet(hubId, out var cost)) cost = default;
            if (!TheWaningBorder.Economy.FactionEconomy.Spend(em, faction, cost, TheWaningBorder.Economy.SpendCategory.Buildings))
                return Entity.Null;

            pos.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(pos.x, pos.z);

            // Dispatcher, not AlanthorWall.CreateHub direct -- see the same
            // note in the WallExtend executor below (2026-09-13).
            Entity hub = TheWaningBorder.Entities.BuildingFactory.Create(em, hubId, pos, faction);

            // The self-built (AI / extend) hub takes the hub SO's buildTime;
            // a worker-driven hub stays the quick 5 s placement.
            float total = autoBuild ? TechCatalog.Building(hubId).buildTime : 5f;
            if (!em.HasComponent<UnderConstruction>(hub))
                em.AddComponentData(hub, new UnderConstruction { Progress = 0f, Total = total });
            if (autoBuild && !em.HasComponent<AutoConstructTag>(hub))
                em.AddComponent<AutoConstructTag>(hub);
            if (em.HasComponent<Health>(hub))
            {
                var hp = em.GetComponentData<Health>(hub);
                em.SetComponentData(hub, new Health { Value = 1, Max = hp.Max });
            }

            // Terrain anchor: seal the hub-to-rock gap with curtain modules.
            TheWaningBorder.Entities.AlanthorWall.SealToTerrain(em, hub, autoConstruct: true);
            return hub;
        }

        /// <summary>
        /// Per-hub "Build Wall": a connecting segment from <paramref name="sourceHub"/>
        /// to either an existing hub (<paramref name="snapHub"/>) or a NEW
        /// self-building hub at <paramref name="pos"/>.
        /// </summary>
        public static void IssueWallExtend(EntityManager em, Entity sourceHub, Entity snapHub,
            float3 pos, Faction faction, CommandSource source = CommandSource.LocalPlayer)
        {
            if (ShouldDropCommand(source)) return;
            if (sourceHub == Entity.Null || !em.Exists(sourceHub)) return;

            if (ShouldQueueForLockstep(source))
            {
                int sourceId = GetNetworkId(em, sourceHub);
                if (sourceId <= 0)
                {
                    UnityEngine.Debug.LogError(
                        "[CommandRouter] WallExtend dropped: source hub has no NetworkId in MP.");
                    return;
                }
                int snapId = snapHub != Entity.Null ? GetNetworkId(em, snapHub) : 0;

                LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                {
                    Type = LockstepCommandType.WallExtend,
                    EntityNetworkId = sourceId,
                    TargetEntityId = snapId > 0 ? snapId : 0,
                    SecondaryTargetId = (int)faction,
                    TargetPosition = pos
                });
            }
            else
            {
                WallExtendDirect(em, sourceHub, snapHub, pos, faction);
            }
        }

        /// <summary>Executor — every peer. Mirrors the old SpawnExtendedWallHub
        /// body: snap-to-hub builds only the segment (free); a new hub pays the
        /// standard hub cost and self-builds, as do the segment instances.</summary>
        public static Entity WallExtendDirect(EntityManager em, Entity sourceHub, Entity snapHub,
            float3 pos, Faction faction)
        {
            const float BuildSeconds = 30f;
            if (sourceHub == Entity.Null || !em.Exists(sourceHub)) return Entity.Null;
            // No wall lock here (2026-12-08): a hub may be built on from while
            // a wall level researches, the researching one included; the new
            // wall is re-clad with the rest when the research lands.
            // docs/Design/Age_1_Alanthor.md § The four wall levels

            // The wall grows in its OWN kind: a palisade hub extends palisade,
            // a stone hub stone, and neither ever joins the other. A faction
            // that has lost the palisade (Alanthor / Runai after age-up)
            // cannot grow one it still owns (docs/Design/Age_0.md § Palisade).
            bool palisade = TheWaningBorder.Entities.AlanthorWall.IsPalisade(em, sourceHub);
            if (!TheWaningBorder.Entities.WallTiers.CanBuild(em, faction, palisade)) return Entity.Null;
            if (snapHub != Entity.Null && em.Exists(snapHub)
                && TheWaningBorder.Entities.AlanthorWall.IsPalisade(em, snapHub) != palisade)
                return Entity.Null;

            // The curtain from the source hub to its end — an existing hub or
            // the new one — must run over the owner's ground the whole way.
            {
                float3 from = em.GetComponentData<Unity.Transforms.LocalTransform>(sourceHub).Position;
                float3 to = snapHub != Entity.Null && em.Exists(snapHub)
                    ? em.GetComponentData<Unity.Transforms.LocalTransform>(snapHub).Position : pos;
                if (!WallLineOnOwnGround(em, faction, new[] { from, to })) return Entity.Null;
                // Clear along its whole length, except where it joins the
                // standing hub(s) at its ends.
                var joints = snapHub != Entity.Null && em.Exists(snapHub)
                    ? new[] { from, to } : new[] { from };
                if (!WallLineClear(em, faction, new[] { from, to }, joints, palisade)) return Entity.Null;
            }

            Entity hub = snapHub;
            // The curtain is paid per module (WallRunCost).
            Cost runCost;
            {
                float3 from = em.GetComponentData<Unity.Transforms.LocalTransform>(sourceHub).Position;
                float3 to = hub != Entity.Null && em.Exists(hub)
                    ? em.GetComponentData<Unity.Transforms.LocalTransform>(hub).Position : pos;
                runCost = WallRunCost(palisade, math.distance(from.xz, to.xz));
            }
            if (hub != Entity.Null && em.Exists(hub))
            {
                if (TheWaningBorder.Entities.AlanthorWall.AreHubsConnected(em, sourceHub, hub))
                    return hub; // identical no-op on every peer
                if (!TheWaningBorder.Economy.FactionEconomy.Spend(em, faction, runCost, TheWaningBorder.Economy.SpendCategory.Buildings))
                    return Entity.Null;
            }
            else
            {
                string hubId = TheWaningBorder.Entities.AlanthorWall.HubIdFor(palisade);
                if (!BuildCosts.TryGet(hubId, out var cost)) cost = default;
                if (!TheWaningBorder.Economy.FactionEconomy.Spend(em, faction, cost + runCost, TheWaningBorder.Economy.SpendCategory.Buildings))
                    return Entity.Null;

                // Through the dispatcher, never AlanthorWall.CreateHub direct:
                // the dispatcher is what stamps NetworkedEntity + DisplayName.
                // A hub made here without them (2026-09-13, Hollow Table)
                // could never be repaired or extended from under lockstep --
                // every order aimed at it was dropped by the router guard.
                // Unsnapped, as above: the hub is grid-exempt.
                pos.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(pos.x, pos.z);
                hub = TheWaningBorder.Entities.BuildingFactory.Create(em, hubId, pos, faction);
                em.AddComponentData(hub,
                    new UnderConstruction { Progress = 0f, Total = BuildSeconds });
                em.AddComponent<AutoConstructTag>(hub);
                if (em.HasComponent<Health>(hub))
                {
                    var hp = em.GetComponentData<Health>(hub);
                    em.SetComponentData(hub, new Health { Value = 1, Max = hp.Max });
                }
                TheWaningBorder.Entities.AlanthorWall.SealToTerrain(em, hub, autoConstruct: true);
            }

            Entity segment = TheWaningBorder.Entities.AlanthorWall.CreateSegment(
                em, sourceHub, hub, faction);
            TagSegmentAutoConstruct(em, segment, BuildSeconds);
            // One piece at a time, from the standing hub out; the new hub last.
            var order = new System.Collections.Generic.List<Entity>();
            TheWaningBorder.Entities.AlanthorWall.AppendCells(em, segment, order);
            order.Add(hub);
            TheWaningBorder.Entities.AlanthorWall.ChainConstruction(em, order);
            return hub;
        }

        /// <summary>Tag every instance of a fresh segment for self-construction.
        /// Snapshot first — the AddComponentData calls are structural.</summary>
        static void TagSegmentAutoConstruct(EntityManager em, Entity segment, float buildSeconds)
        {
            if (segment == Entity.Null || !em.HasBuffer<WallInstanceRef>(segment)) return;
            var instances = em.GetBuffer<WallInstanceRef>(segment);
            int count = instances.Length;
            var snapshot = new Unity.Collections.NativeArray<Entity>(
                count, Unity.Collections.Allocator.Temp);
            for (int i = 0; i < count; i++)
                snapshot[i] = instances[i].Instance;

            for (int i = 0; i < count; i++)
            {
                var inst = snapshot[i];
                if (!em.Exists(inst)) continue;
                if (!em.HasComponent<UnderConstruction>(inst))
                    em.AddComponentData(inst,
                        new UnderConstruction { Progress = 0f, Total = buildSeconds });
                if (!em.HasComponent<AutoConstructTag>(inst))
                    em.AddComponent<AutoConstructTag>(inst);
                if (em.HasComponent<Health>(inst))
                {
                    var hp = em.GetComponentData<Health>(inst);
                    em.SetComponentData(inst, new Health { Value = 1, Max = hp.Max });
                }
            }
            snapshot.Dispose();
        }


        // ═══════════════════════════════════════════════════════════════
        // VAULT DEPOSIT / WITHDRAW (the four bars, decision 46)
        //
        // Moves resources between the faction bank (checksummed) and the
        // vault's VaultStorage — both sides of the move must land on every
        // peer. A deposit pours into the open bars (VaultBars.Pour); a
        // withdrawal pays back what was paid in and empties every bar.
        // docs/Multiplayer_Desync_Sweep_2026-08-16.md
        // ═══════════════════════════════════════════════════════════════

        /// <param name="resourceType">The resource paid in (1..3).</param>
        /// <param name="boost">The resource a bar that STARTS filling with
        /// this deposit will boost (1..3); bars already started keep theirs.</param>
        public static void IssueVaultTransfer(EntityManager em, Entity vaultEntity,
            int resourceType, int amount, bool deposit, int boost = 1,
            CommandSource source = CommandSource.LocalPlayer)
        {
            if (ShouldDropCommand(source)) return;
            if (vaultEntity == Entity.Null || !em.Exists(vaultEntity)) return;

            if (ShouldQueueForLockstep(source))
            {
                int networkId = GetNetworkId(em, vaultEntity);
                if (networkId <= 0)
                {
                    UnityEngine.Debug.LogError(
                        "[CommandRouter] VaultTransfer dropped: vault has no NetworkId in MP.");
                    return;
                }
                LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                {
                    Type = LockstepCommandType.VaultTransfer,
                    EntityNetworkId = networkId,
                    TargetEntityId = (resourceType & 0xFF) | (deposit ? 0x100 : 0) | ((boost & 0x3) << 9),
                    SecondaryTargetId = amount,
                });
            }
            else
            {
                VaultTransferDirect(em, vaultEntity, resourceType, amount, deposit, boost);
            }
        }


        // ═══════════════════════════════════════════════════════════════

        // ═══════════════════════════════════════════════════════════════
        // A DRAWN wall (docs/Design/Age_1_Alanthor.md § Drawing walls):
        // every hub of the path and the segments between them as ONE order,
        // executed hub -> segment -> hub through the two executors above.
        // ═══════════════════════════════════════════════════════════════

        /// <summary>Per-point role in a drawn wall path.</summary>
        public enum WallPathKind : byte
        {
            Point = 0,       // a sample of the curve; modules are laid along these
            NewHub = 1,      // a hub is built here
            ExistingHub = 2, // the friendly hub nearest this point (within snap range) is used
            CellHub = 3      // the friendly wall CELL nearest this point becomes a hub
                             // (its segment splits there) and the path attaches to it —
                             // how a wall branches off a standing wall (T / X)
        }

        /// <summary>
        /// Encode a drawn wall for the command's string field: "x:z" per
        /// point, prefixed "H" for a new hub, "E" for an existing hub and
        /// "C" for a wall cell to convert into one, joined by ';' — two
        /// decimals, invariant culture. Y is re-sampled from the terrain by
        /// the executor.
        ///
        /// NEVER a '|' or a ',' in here: the lockstep datagram is
        /// "TICK|player|tick|count|cmd|cmd|…" and each cmd is comma-joined
        /// (LockstepTypes.LockstepCommand.Serialize), with no escaping. The
        /// first version of this encoder wrote "x|z" and caused the
        /// 2026-09-22 tester desync — the receiver split the path point into
        /// two commands, dropped the tail as unparseable, and the LAST real
        /// command of the tick fell past the count and was lost, so the
        /// client neither placed the wall nor sent worker 4 to build it.
        /// The issuer never notices, because its own canonicalisation round
        /// trip only runs the inner comma split. LockstepManager.QueueCommand
        /// now refuses any command whose text carries the outer delimiter.
        /// </summary>
        public static string EncodeWallPath(System.Collections.Generic.IReadOnlyList<float3> pts,
            System.Collections.Generic.IReadOnlyList<WallPathKind> kinds, bool palisade = false)
        {
            var sb = new System.Text.StringBuilder(pts.Count * 16 + 1);
            // A leading '#' marks a PALISADE path (docs/Design/Age_0.md
            // § Palisade). Not a '|' or a ',' — see above.
            if (palisade) sb.Append(PalisadePathMark);
            var c = System.Globalization.CultureInfo.InvariantCulture;
            for (int i = 0; i < pts.Count; i++)
            {
                if (i > 0) sb.Append(';');
                var k = kinds != null && i < kinds.Count ? kinds[i] : WallPathKind.Point;
                if (k == WallPathKind.NewHub) sb.Append('H');
                else if (k == WallPathKind.ExistingHub) sb.Append('E');
                else if (k == WallPathKind.CellHub) sb.Append('C');
                sb.Append(pts[i].x.ToString("F2", c)).Append(':').Append(pts[i].z.ToString("F2", c));
            }
            return sb.ToString();
        }

        const char PalisadePathMark = '#';

        public static bool DecodeWallPath(string encoded,
            System.Collections.Generic.List<float3> pts, System.Collections.Generic.List<WallPathKind> kinds)
            => DecodeWallPath(encoded, pts, kinds, out _);

        public static bool DecodeWallPath(string encoded,
            System.Collections.Generic.List<float3> pts, System.Collections.Generic.List<WallPathKind> kinds,
            out bool palisade)
        {
            pts.Clear(); kinds.Clear();
            palisade = false;
            if (string.IsNullOrEmpty(encoded)) return false;
            if (encoded[0] == PalisadePathMark)
            {
                palisade = true;
                encoded = encoded.Substring(1);
                if (encoded.Length == 0) return false;
            }
            var c = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var raw in encoded.Split(';'))
            {
                string pair = raw;
                var kind = WallPathKind.Point;
                if (pair.Length > 0 && pair[0] == 'H') { kind = WallPathKind.NewHub; pair = pair.Substring(1); }
                else if (pair.Length > 0 && pair[0] == 'E') { kind = WallPathKind.ExistingHub; pair = pair.Substring(1); }
                else if (pair.Length > 0 && pair[0] == 'C') { kind = WallPathKind.CellHub; pair = pair.Substring(1); }
                int bar = pair.IndexOf(':');
                if (bar <= 0) return false;
                if (!float.TryParse(pair.Substring(0, bar), System.Globalization.NumberStyles.Float, c, out float x)) return false;
                if (!float.TryParse(pair.Substring(bar + 1), System.Globalization.NumberStyles.Float, c, out float z)) return false;
                pts.Add(new float3(x, TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(x, z), z));
                kinds.Add(kind);
            }
            return pts.Count > 0;
        }

        /// <summary>
        /// Place a drawn wall (docs/Design/Age_1_Alanthor.md § Drawing walls):
        /// the curve's samples with their kinds. Hubs go up at the NewHub /
        /// ExistingHub points; between consecutive hubs the modules follow
        /// the curve. In MP this is one lockstep command; every peer runs
        /// <see cref="PlaceWallPathDirect"/> on it.
        /// </summary>
        public static void IssuePlaceWallPath(EntityManager em,
            System.Collections.Generic.IReadOnlyList<float3> pts,
            System.Collections.Generic.IReadOnlyList<WallPathKind> kinds,
            Faction faction, CommandSource source = CommandSource.LocalPlayer, bool palisade = false)
        {
            if (ShouldDropCommand(source)) return;
            if (pts == null || pts.Count == 0) return;

            if (ShouldQueueForLockstep(source))
            {
                LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                {
                    Type = LockstepCommandType.PlaceWallPath,
                    EntityNetworkId = (int)faction,
                    BuildingId = EncodeWallPath(pts, kinds, palisade),
                });
            }
            else
            {
                PlaceWallPathDirect(em, pts, kinds, faction, null, palisade);
            }
        }

        /// <summary>How near a friendly hub must be to an ExistingHub point.
        /// Mirrors the input side's snap radius (BuildCommandPannel's
        /// HubSnapRadius) — both derive from the hub's own radius, so neither
        /// goes stale when the tower is resized.</summary>
        static float WallPathHubSnap
            => TheWaningBorder.Entities.AlanthorWall.HubRadius * 2f;

        static readonly ComponentType[] QT_WallHubs =
        {
            ComponentType.ReadOnly<WallHubTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<Unity.Transforms.LocalTransform>(),
        };
        static TheWaningBorder.Core.CachedEntityQuery QC_WallHubs;

        /// <summary>Nearest friendly hub of the given KIND — a palisade
        /// path never snaps to a stone hub, nor the reverse.</summary>
        static Entity FindWallHubNear(EntityManager em, float3 pos, Faction faction, bool palisade)
        {
            var q = QC_WallHubs.Get(em, QT_WallHubs);
            using var ents = q.ToEntityArray(Unity.Collections.Allocator.Temp);
            Entity best = Entity.Null;
            float bestSq = WallPathHubSnap * WallPathHubSnap;
            for (int i = 0; i < ents.Length; i++)
            {
                if (em.GetComponentData<FactionTag>(ents[i]).Value != faction) continue;
                if (em.HasComponent<PalisadeTag>(ents[i]) != palisade) continue;
                var hp = em.GetComponentData<Unity.Transforms.LocalTransform>(ents[i]).Position;
                float dx = pos.x - hp.x, dz = pos.z - hp.z;
                float d = dx * dx + dz * dz;
                // Ties broken by index so every peer picks the same hub.
                if (d < bestSq || (d == bestSq && best != Entity.Null && ents[i].Index < best.Index))
                { bestSq = d; best = ents[i]; }
            }
            return best;
        }

        /// <summary>How near a friendly wall cell must be to a CellHub point.
        /// Half a module: the input side snaps the point onto the cell's
        /// own position, so this is tolerance, not a search radius.</summary>
        const float WallPathCellSnap = 2f;

        static readonly ComponentType[] QT_WallCells =
        {
            ComponentType.ReadOnly<WallInstanceTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<Unity.Transforms.LocalTransform>(),
        };
        static TheWaningBorder.Core.CachedEntityQuery QC_WallCells;

        /// <summary>Nearest friendly wall cell to <paramref name="pos"/> that
        /// can become a hub (plain, finished, not a gate or tower), of the
        /// given KIND. Ties broken by index so every peer picks the same cell.</summary>
        public static Entity FindWallCellNear(EntityManager em, float3 pos, Faction faction,
            float radius = WallPathCellSnap, bool palisade = false)
        {
            var q = QC_WallCells.Get(em, QT_WallCells);
            using var ents = q.ToEntityArray(Unity.Collections.Allocator.Temp);
            Entity best = Entity.Null;
            float bestSq = radius * radius;
            for (int i = 0; i < ents.Length; i++)
            {
                if (em.GetComponentData<FactionTag>(ents[i]).Value != faction) continue;
                if (em.HasComponent<PalisadeTag>(ents[i]) != palisade) continue;
                var cp = em.GetComponentData<Unity.Transforms.LocalTransform>(ents[i]).Position;
                float dx = pos.x - cp.x, dz = pos.z - cp.z;
                float d = dx * dx + dz * dz;
                if (d > bestSq) continue;
                if (d == bestSq && best != Entity.Null && ents[i].Index >= best.Index) continue;
                if (!TheWaningBorder.Entities.AlanthorWall.CanConvertInstanceToHub(em, ents[i])) continue;
                bestSq = d; best = ents[i];
            }
            return best;
        }

        /// <summary>
        /// Executor — every peer. A standing wall cell becomes a hub (its
        /// segment splits there) for a hub's price. Instant: the wall it
        /// joins is already built. Entity.Null when there is no such cell
        /// or the bank is short.
        /// </summary>
        public static Entity ConvertWallCellToHubDirect(EntityManager em, float3 pos, Faction faction,
            bool palisade = false)
        {
            if (!TheWaningBorder.Entities.WallTiers.CanBuild(em, faction, palisade)) return Entity.Null;
            Entity cell = FindWallCellNear(em, pos, faction, WallPathCellSnap, palisade);
            if (cell == Entity.Null) return Entity.Null;
            // The wall lock: only the piece running a wall-level research is
            // not converted (2026-12-08).
            if (WallPieceLockedForUpgrade(em, cell)) return Entity.Null;
            if (!BuildCosts.TryGet(TheWaningBorder.Entities.AlanthorWall.HubIdFor(palisade), out var cost)) cost = default;
            if (!TheWaningBorder.Economy.FactionEconomy.Spend(em, faction, cost, TheWaningBorder.Economy.SpendCategory.Buildings))
                return Entity.Null;
            return TheWaningBorder.Entities.AlanthorWall.ConvertInstanceToHub(em, cell);
        }

        /// <summary>
        /// Where a run's curve ends at a hub: the hub's own centre, for every
        /// kind (2026-12-08). A NEW hub used to end at the point the player
        /// drew, because the hub was off-grid only so that would be true; now
        /// hubs snap and SnapWallPath has already moved the drawn point (and
        /// eased the run's samples) onto the snapped centre, so the two agree.
        /// docs/Design/Build_Grid.md § 5
        /// </summary>
        static float3 CurveEndFor(EntityManager em, Entity hub)
            => em.GetComponentData<Unity.Transforms.LocalTransform>(hub).Position;

        /// <summary>
        /// Puts a drawn wall on the build grid (2026-12-08) — the one place
        /// both the executor (every peer) and the draw tool's preview do it,
        /// so the preview shows exactly what the order will raise.
        ///
        /// Every NEW hub point snaps to the 2 m grid with the hub's footprint.
        /// The samples between two hubs are then shifted by the two ends'
        /// offsets blended along the run's arc length: the curve leaves one
        /// snapped hub and arrives at the next with the shape the player drew,
        /// bent by at most ~1.4 m spread over the whole run instead of at one
        /// point. That spread is what the 2026-09-24 kink lacked: then only
        /// the hub moved, and both runs meeting at it bent toward it within a
        /// single sample. Standing hubs and cells (ExistingHub, CellHub) do not
        /// move here; their run still ends on their centre (CurveEndFor).
        /// Ground height is re-sampled at every moved point.
        /// Writes into <paramref name="outPts"/> (cleared first).
        /// docs/Design/Build_Grid.md § 5
        /// </summary>
        public static void SnapWallPath(
            System.Collections.Generic.IReadOnlyList<float3> pts,
            System.Collections.Generic.IReadOnlyList<WallPathKind> kinds,
            string hubId,
            System.Collections.Generic.List<float3> outPts)
        {
            outPts.Clear();
            int n = pts.Count;
            for (int i = 0; i < n; i++) outPts.Add(pts[i]);
            if (n == 0) return;

            float3 OffsetAt(int i)
            {
                var k = i < kinds.Count ? kinds[i] : WallPathKind.Point;
                if (k != WallPathKind.NewHub) return float3.zero;
                float3 s = BuildGrid.Snap(pts[i], hubId);
                return new float3(s.x - pts[i].x, 0f, s.z - pts[i].z);
            }

            int a = -1;                  // index of the run's opening hub
            float3 offA = float3.zero;
            for (int i = 0; i < n; i++)
            {
                var k = i < kinds.Count ? kinds[i] : WallPathKind.Point;
                bool isHub = k != WallPathKind.Point;
                bool last = i == n - 1;
                if (!isHub && !last) continue;

                float3 offB = isHub ? OffsetAt(i) : float3.zero;
                int from = a < 0 ? 0 : a;
                // Arc length of this run, start hub to this hub.
                float total = 0f;
                for (int j = from + 1; j <= i; j++) total += math.distance(pts[j - 1].xz, pts[j].xz);
                float along = 0f;
                for (int j = from; j <= i; j++)
                {
                    if (j > from) along += math.distance(pts[j - 1].xz, pts[j].xz);
                    float t = total > 1e-4f ? along / total : 0f;
                    // No opening hub (a path that starts on a Point): the
                    // first stretch eases from zero.
                    float3 oA = a < 0 ? float3.zero : offA;
                    float3 off = j == i ? offB : (j == from && a >= 0 ? offA : math.lerp(oA, offB, t));
                    if (off.x == 0f && off.z == 0f) continue;
                    float3 q = pts[j] + off;
                    q.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(q.x, q.z);
                    outPts[j] = q;
                }
                a = i; offA = offB;
            }
        }

/// <summary>
        /// Executor — every peer. Walks the samples; at each hub point it
        /// raises (or finds, or converts a wall cell into) the hub and, if
        /// there is a previous hub, lays a curved segment along the samples
        /// since it. A lone new hub with no path is the old worker-built
        /// click; everything else self-builds. Stops, identically on every
        /// peer, when the bank runs dry.
        /// <paramref name="created"/> receives every hub made; may be null.
        /// </summary>
        public static void PlaceWallPathDirect(EntityManager em,
            System.Collections.Generic.IReadOnlyList<float3> pts,
            System.Collections.Generic.IReadOnlyList<WallPathKind> kinds,
            Faction faction, System.Collections.Generic.List<Entity> created, bool palisade = false)
        {
            const float BuildSeconds = 30f;
            // The whole drawn wall is ONE kind; a faction that may not raise
            // it is refused whole, before any spend, on every peer.
            if (!TheWaningBorder.Entities.WallTiers.CanBuild(em, faction, palisade)) return;
            // Onto the build grid first, so every check, the cost and the
            // laid curve all see the wall that will actually stand.
            {
                var snapped = new System.Collections.Generic.List<float3>(pts.Count);
                SnapWallPath(pts, kinds, TheWaningBorder.Entities.AlanthorWall.HubIdFor(palisade), snapped);
                pts = snapped;
            }
            int hubCount = 0;
            bool touchesStanding = false;
            for (int i = 0; i < kinds.Count; i++)
            {
                if (kinds[i] != WallPathKind.Point) hubCount++;
                if (kinds[i] == WallPathKind.ExistingHub || kinds[i] == WallPathKind.CellHub)
                    touchesStanding = true;
            }

            // The wall lock (docs/Design/Age_1_Alanthor.md § The four wall
            // levels): while a wall level researches, a drawn wall that
            // attaches to a STANDING hub or cell is refused whole, before any
            // spend, on every peer. A free-standing new wall is still allowed;
            // it rises at the current level and is re-clad with the rest when
            // the research lands.
            // (No wall lock since 2026-12-08: a drawn wall may join standing
            // hubs and cells while a wall level researches; a cell that is
            // itself running the research is refused in ConvertWallCellToHubDirect.)

            // A drawn wall is refused WHOLE if any of it leaves its owner's
            // ground — before a single hub is paid for (WallLineOnOwnGround).
            if (!WallLineOnOwnGround(em, faction, pts)) return;

            // ...or if any of it runs into a building, node, plan, another
            // wall or impassable ground — along its WHOLE length, not just at
            // its hubs. Where it joins a standing hub or cell it may touch.
            {
                var joints = new System.Collections.Generic.List<float3>(2);
                for (int i = 0; i < pts.Count && i < kinds.Count; i++)
                    if (kinds[i] == WallPathKind.ExistingHub || kinds[i] == WallPathKind.CellHub)
                        joints.Add(pts[i]);
                if (!WallLineClear(em, faction, pts, joints, palisade)) return;
            }

            // The whole wall must be affordable — hubs AND every curtain
            // module — before any of it is laid: a wall is not half-bought.
            if (!TheWaningBorder.Economy.FactionEconomy.CanAfford(em, faction,
                    WallPathCost(pts, kinds, palisade))) return;

            Entity prev = Entity.Null;
            float3 prevEnd = default;
            var sub = new System.Collections.Generic.List<float3>();
            // The build ORDER: first hub, each run's cells, its end hub,
            // and on — one piece at a time (AlanthorWall.ChainConstruction).
            var order = new System.Collections.Generic.List<Entity>();
            for (int i = 0; i < pts.Count; i++)
            {
                var k = i < kinds.Count ? kinds[i] : WallPathKind.Point;
                if (k == WallPathKind.Point) { sub.Add(pts[i]); continue; }

                Entity hub;
                if (k == WallPathKind.ExistingHub)
                {
                    hub = FindWallHubNear(em, pts[i], faction, palisade);
                    if (hub == Entity.Null) return;      // the hub is gone: the order dies here, everywhere
                }
                else if (k == WallPathKind.CellHub)
                {
                    hub = ConvertWallCellToHubDirect(em, pts[i], faction, palisade);
                    if (hub == Entity.Null) return;      // the cell is gone (or a hub already stands there)
                    created?.Add(hub);
                }
                else if (prev == Entity.Null && hubCount == 1 && pts.Count == 1)
                {
                    hub = PlaceWallHubDirect(em, pts[i], faction, autoBuild: false, palisade);   // the old single click
                }
                else
                {
                    hub = PlaceWallHubDirect(em, pts[i], faction, autoBuild: true, palisade);
                }
                if (hub == Entity.Null) return;
                if (k == WallPathKind.NewHub) created?.Add(hub);

                if (prev != Entity.Null && prev != hub
                    && !TheWaningBorder.Entities.AlanthorWall.AreHubsConnected(em, prev, hub))
                {
                    // The sub-path runs hub centre to hub centre; SnapWallPath
                    // already eased the samples onto the snapped hubs.
                    // docs/Design/Build_Grid.md § 5
                    var curve = new System.Collections.Generic.List<float3>(sub.Count + 2);
                    curve.Add(prevEnd);
                    curve.AddRange(sub);
                    curve.Add(CurveEndFor(em, hub));
                    // Pay for this run's modules (checked affordable above).
                    if (!TheWaningBorder.Economy.FactionEconomy.Spend(em, faction,
                            WallRunCost(palisade, PolylineLength(curve)), TheWaningBorder.Economy.SpendCategory.Buildings)) return;
                    var segment = TheWaningBorder.Entities.AlanthorWall.CreateSegmentAlong(em, prev, hub, curve, faction);
                    TagSegmentAutoConstruct(em, segment, BuildSeconds);
                    TheWaningBorder.Entities.AlanthorWall.AppendCells(em, segment, order);
                }
                order.Add(hub);
                TheWaningBorder.Entities.AlanthorWall.ChainConstruction(em, order);
                prev = hub;
                prevEnd = CurveEndFor(em, hub);
                sub.Clear();
            }
        }

        /// <summary>Executor — every peer. Faction comes from the vault's own
        /// FactionTag; a short bank rejects the whole deposit identically
        /// everywhere.</summary>
        public static void VaultTransferDirect(EntityManager em, Entity vaultEntity,
            int resourceType, int amount, bool deposit, int boost = 1)
        {
            if (vaultEntity == Entity.Null || !em.Exists(vaultEntity)) return;
            if (!em.HasComponent<VaultStorage>(vaultEntity)) return;
            if (!em.HasComponent<FactionTag>(vaultEntity)) return;

            var vault = em.GetComponentData<VaultStorage>(vaultEntity);
            var faction = em.GetComponentData<FactionTag>(vaultEntity).Value;

            if (deposit)
            {
                if (amount <= 0) return;
                // Paid in one for one: iron or veilstone into any bar, supplies
                // into the last only (decision 85). A bar keeps the resource
                // first paid into it: only what its own bars and the empty ones
                // that take it can hold is taken. (boost is unused.)
                if (!TheWaningBorder.Economy.VaultBars.Storable(resourceType)) return;
                int level = TheWaningBorder.Economy.VaultBars.LevelOf(em, vaultEntity);
                int take = System.Math.Min(amount,
                    TheWaningBorder.Economy.VaultBars.Room(vault, faction, level, resourceType));
                if (take <= 0) return;
                if (!TheWaningBorder.Economy.FactionEconomy.Spend(
                        em, faction, VaultTransferCost(resourceType, take), TheWaningBorder.Economy.SpendCategory.Vault)) return;
                TheWaningBorder.Economy.VaultBars.Pour(ref vault, faction, level, resourceType, take);
                if (resourceType == 1) vault.PaidSupplies += take;
                else if (resourceType == 2) vault.PaidIron += take;
                else vault.PaidVeilstone += take;
            }
            else
            {
                // Everything back, as paid; every bar empties, every bonus ends.
                if (vault.Paid <= 0) return;
                TheWaningBorder.Economy.FactionEconomy.Add(em, faction,
                    Cost.Of(supplies: vault.PaidSupplies, iron: vault.PaidIron, veilstone: vault.PaidVeilstone),
                    TheWaningBorder.Economy.IncomeSource.Vault);
                vault = default;
            }
            em.SetComponentData(vaultEntity, vault);
        }

        private static Cost VaultTransferCost(int type, int amount) => type switch
        {
            1 => Cost.Of(supplies: amount),
            2 => Cost.Of(iron: amount),
            3 => Cost.Of(veilstone: amount),
            _ => default,
        };

        // ═══════════════════════════════════════════════════════════════
        // BAZAAR PACK / UNPACK
        //
        // The pack tag triggers BazaarPackSystem to DESTROY the building and
        // spawn a wagon — a structural change plus fresh NetworkIds, so a
        // local-only tag forked both the entity set and the id sequence.
        // docs/Multiplayer_Desync_Sweep_2026-08-16.md
        // ═══════════════════════════════════════════════════════════════

        public static void IssueBazaarPack(EntityManager em, Entity bazaar, bool pack,
            CommandSource source = CommandSource.LocalPlayer)
        {
            if (ShouldDropCommand(source)) return;
            if (bazaar == Entity.Null || !em.Exists(bazaar)) return;

            if (ShouldQueueForLockstep(source))
            {
                int networkId = GetNetworkId(em, bazaar);
                if (networkId <= 0)
                {
                    UnityEngine.Debug.LogError(
                        "[CommandRouter] BazaarPack dropped: bazaar has no NetworkId in MP.");
                    return;
                }
                LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                {
                    Type = LockstepCommandType.BazaarPack,
                    EntityNetworkId = networkId,
                    TargetEntityId = pack ? 1 : 0,
                });
            }
            else
            {
                BazaarPackDirect(em, bazaar, pack);
            }
        }

        /// <summary>Executor — every peer. Idempotent: the tag add is skipped
        /// when already present, so a replay cannot double-trigger.</summary>
        public static void BazaarPackDirect(EntityManager em, Entity bazaar, bool pack)
        {
            if (bazaar == Entity.Null || !em.Exists(bazaar)) return;
            if (pack)
            {
                if (!em.HasComponent<BazaarPackCommand>(bazaar))
                    em.AddComponent<BazaarPackCommand>(bazaar);
            }
            else
            {
                if (!em.HasComponent<BazaarUnpackCommand>(bazaar))
                    em.AddComponent<BazaarUnpackCommand>(bazaar);
            }
        }

        // ═══════════════════════════════════════════════════════════════
        // WALL INSTANCE UPGRADE (tower / gate)
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Start a wall piece's upgrade. The COST is paid by the issuer; the
        /// timer component is stamped on every peer, so the upgrade completes at
        /// the same tick everywhere.
        /// </summary>
        public static void IssueWallUpgrade(EntityManager em, Entity wall, int upgradeType,
            float duration, CommandSource source = CommandSource.LocalPlayer)
        {
            if (wall == Entity.Null || !em.Exists(wall)) return;

            if (ShouldQueueForLockstep(source))
            {
                int networkId = GetNetworkId(em, wall);
                if (networkId <= 0)
                {
                    // DROP, never stamp locally: a local-only upgrade timer
                    // completes on one peer alone, and the old fallback also
                    // skipped the charge. A wall without a NetworkId in MP is
                    // a spawn-path bug — surface it.
                    UnityEngine.Debug.LogError(
                        "[CommandRouter] WallUpgrade dropped: wall has no NetworkId in MP.");
                    return;
                }

                LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                {
                    Type = LockstepCommandType.WallUpgrade,
                    EntityNetworkId = networkId,
                    TargetEntityId = upgradeType,
                    // Duration rides the spare position field rather than being
                    // recomputed, so a future balance change to one peer's
                    // constants cannot desync an upgrade already in flight.
                    TargetPosition = new float3(duration, 0f, 0f)
                });
            }
            else
            {
                WallUpgradeDirect(em, wall, upgradeType, duration);
            }
        }

        public static void WallUpgradeDirect(EntityManager em, Entity wall, int upgradeType, float duration)
        {
            if (wall == Entity.Null || !em.Exists(wall)) return;
            if (em.HasComponent<WallUpgradeState>(wall)) return;   // already upgrading
            if (duration <= 0f) duration = 10f;
            em.AddComponentData(wall, new WallUpgradeState
            {
                UpgradeType = (byte)upgradeType,
                Duration = duration,
                Remaining = duration,
            });
        }

        // ═══════════════════════════════════════════════════════════════
        // FIENDSTONE KEEP WINGS
        // ═══════════════════════════════════════════════════════════════

        public static void IssueKeepWing(EntityManager em, Entity keep, byte wing, float duration,
            CommandSource source = CommandSource.LocalPlayer)
        {
            if (keep == Entity.Null || !em.Exists(keep)) return;

            if (ShouldQueueForLockstep(source))
            {
                int networkId = GetNetworkId(em, keep);
                if (networkId <= 0)
                {
                    // DROP — same rationale as the WallUpgrade fallback above.
                    UnityEngine.Debug.LogError(
                        "[CommandRouter] KeepWing dropped: keep has no NetworkId in MP.");
                    return;
                }

                LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                {
                    Type = LockstepCommandType.KeepWing,
                    EntityNetworkId = networkId,
                    TargetEntityId = wing,
                    TargetPosition = new float3(duration, 0f, 0f)
                });
            }
            else
            {
                KeepWingDirect(em, keep, wing, duration);
            }
        }

        public static void KeepWingDirect(EntityManager em, Entity keep, byte wing, float duration)
        {
            if (keep == Entity.Null || !em.Exists(keep)) return;
            if (!em.HasComponent<KeepWings>(keep)) return;
            if (em.HasComponent<KeepWingConstruction>(keep)) return;   // one at a time
            if (duration <= 0f) duration = 30f;
            em.AddComponentData(keep, new KeepWingConstruction
            {
                Wing = wing, Remaining = duration, Total = duration,
            });
        }

        // ═══════════════════════════════════════════════════════════════
        // SHIFT-QUEUED WAYPOINTS
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Append one waypoint to a unit's command queue. Ordinary moves were
        /// replicated long ago; the shift-queued variant never was, so a queued
        /// march existed only on the machine that drew it and the other peer's
        /// copy of those units stood still.
        /// </summary>
        public static void IssueQueuedWaypoint(EntityManager em, Entity unit,
            QueuedCommandType type, float3 targetPos, Entity targetEntity,
            CommandSource source = CommandSource.LocalPlayer, byte shape = 0, int group = 0)
        {
            if (unit == Entity.Null || !em.Exists(unit)) return;
            // Don't even send an order the executor will drop.
            if (IsCommandQueueFull(em, unit)) return;

            if (ShouldQueueForLockstep(source))
            {
                int networkId = GetNetworkId(em, unit);
                if (networkId <= 0)
                {
                    QueuedWaypointDirect(em, unit, type, targetPos, targetEntity, shape, group);
                    return;
                }

                LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                {
                    Type = LockstepCommandType.QueueWaypoint,
                    EntityNetworkId = networkId,
                    // type | shape << 8 | formation group << 16 (group < 32768)
                    TargetEntityId = (int)type | (shape << 8) | ((group & 0x7FFF) << 16),
                    SecondaryTargetId = GetNetworkId(em, targetEntity),
                    TargetPosition = targetPos
                });
            }
            else
            {
                QueuedWaypointDirect(em, unit, type, targetPos, targetEntity, shape, group);
            }
        }

        /// <summary>True when this unit already holds the maximum queued
        /// actions (CommandQueueLimits.MaxQueuedCommands).</summary>
        public static bool IsCommandQueueFull(EntityManager em, Entity unit)
            => unit != Entity.Null && em.Exists(unit) && em.HasBuffer<QueuedCommand>(unit)
               && em.GetBuffer<QueuedCommand>(unit).Length >= CommandQueueLimits.MaxQueuedCommands;

        public static void QueuedWaypointDirect(EntityManager em, Entity unit,
            QueuedCommandType type, float3 targetPos, Entity targetEntity,
            byte shape = 0, int group = 0)
        {
            if (unit == Entity.Null || !em.Exists(unit)) return;
            if (!em.HasBuffer<QueuedCommand>(unit)) em.AddBuffer<QueuedCommand>(unit);
            // At most 15 queued actions per unit, for humans and AI alike —
            // checked here, on every peer, so a full queue drops the order
            // identically everywhere.
            if (em.GetBuffer<QueuedCommand>(unit).Length >= CommandQueueLimits.MaxQueuedCommands) return;
            em.GetBuffer<QueuedCommand>(unit).Add(new QueuedCommand
            {
                Type = type,
                TargetPosition = targetPos,
                TargetEntity = targetEntity,
                Shape = shape,
                Group = group,
            });

            // The activation must travel WITH the payload: CommandQueueSystem
            // only drains units that carry CommandQueueActive, and the input
            // manager used to add that tag locally — so a remote peer received
            // the waypoints but its copy of the unit never moved (2026-08-16
            // sweep, B3). Adding it here makes the direct path (SP) and the
            // replicated path (every MP peer) behave identically.
            // Enableable, pre-added on units (TransientState.cs).
            TransientState.SetFlag<CommandQueueActive>(em, unit);
        }
    }
}
