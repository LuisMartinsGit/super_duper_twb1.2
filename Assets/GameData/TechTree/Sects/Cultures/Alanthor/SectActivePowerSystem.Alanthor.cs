// Effect bodies for the ten canon power kinds the Alanthor rewrite introduced
// (docs/Design/Sects.md section 4). The dispatch switch lives in
// SectActivePowerSystem.cs; this file is only the bodies, split out so the
// original file stays readable.
//
// Every body follows the same shape as the pre-existing ApplyCircle* helpers:
// query, filter by faction and radius, stamp a component through an
// EntityCommandBuffer, play back. Structural changes never happen mid-query.
//
// Single Target is expressed as a radius (SectRadii.Single) rather than as a
// separate code path: the caller aims at an entity, and a 1.5 m circle around
// the aim point picks exactly it. The one place that matters — Bulwark I and
// Heavy Bureaucracy I — additionally stops after the first match so a tight
// cluster of buildings cannot be caught by a "single target" cast.

using Unity.Collections;
using TheWaningBorder.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;

namespace TheWaningBorder.Sects
{
    public static partial class SectActivePowerHelper
    {
        static readonly ComponentType[] QT_IronDepositStateLocalTransform =
        {
            ComponentType.ReadOnly<IronDepositState>(),
            ComponentType.ReadOnly<LocalTransform>(),
        };
        static CachedEntityQuery QC_IronDepositStateLocalTransform;
        static readonly ComponentType[] QT_BuildingTagHealthLocalTransformFactionTag =
        {
            ComponentType.ReadOnly<BuildingTag>(),
            ComponentType.ReadOnly<Health>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<FactionTag>(),
        };
        static CachedEntityQuery QC_BuildingTagHealthLocalTransformFactionTag;
        static readonly ComponentType[] QT_HealthLocalTransformFactionTag =
        {
            ComponentType.ReadOnly<Health>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<FactionTag>(),
        };
        static CachedEntityQuery QC_HealthLocalTransformFactionTag;

        #region Cached queries

        // CreateEntityQuery registers a NEW query with the world on every
        // call and this one was never disposed. See Core/CachedEntityQuery.cs.

        static readonly ComponentType[] QT_BuildingTagLocalTransformFactionTag =
        {
            ComponentType.ReadOnly<BuildingTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<FactionTag>(),
        };
        static CachedEntityQuery QC_BuildingTagLocalTransformFactionTag;

        #endregion
        /// <summary>A cast at this radius or tighter hits one entity only.</summary>
        private static bool IsSingleTarget(float radius) => radius <= SectRadii.Single + 0.01f;

        // ── Antiquity ───────────────────────────────────────────────────────

        /// <summary>
        /// Writ of Attainder. Every enemy in the circle is billed for the units
        /// of <paramref name="faction"/> it has personally killed:
        /// <paramref name="perKill"/> damage each, plus a
        /// <paramref name="floor"/> (Lv III) so the cast is not wasted on
        /// reinforcements that have not killed anything yet.
        ///
        /// A unit with no AttainderLedger has killed nothing of ours — that is
        /// the component's whole meaning, and the reason it is stamped lazily
        /// rather than carried by every unit in the game.
        ///
        /// Buildings are exempt on purpose: the record is a record of who did
        /// the killing, and a Watch Tower's kills are not a soldier's guilt.
        /// </summary>
        private static void ApplyAttainder(EntityManager em, Faction faction,
            float3 center, float radius, float perKill, float floor, DamageType dmgType)
        {
            float r2 = radius * radius;
            var query = QC_UnitTagLocalTransformFactionTagHealth.Get(
                em, QT_UnitTagLocalTransformFactionTagHealth);
            using var entities = query.ToEntityArray(Allocator.Temp);

            for (int i = 0; i < entities.Length; i++)
            {
                var e = entities[i];
                if (!Alliances.AreHostile(faction, em.GetComponentData<FactionTag>(e).Value)) continue;

                float3 p = em.GetComponentData<LocalTransform>(e).Position;
                float dx = p.x - center.x, dz = p.z - center.z;
                if (dx * dx + dz * dz > r2) continue;

                int kills = em.HasComponent<AttainderLedger>(e)
                    ? em.GetComponentData<AttainderLedger>(e).Against(faction)
                    : 0;
                // The bill stops at AttainderMaxKills -- the spell ladder's
                // conditional cap (docs/Design/Spells.md 8.3). Uncapped, a
                // twenty-kill veteran took 1600 from one cast.
                if (kills > SectLeverEffects.AttainderMaxKills)
                    kills = SectLeverEffects.AttainderMaxKills;

                int dmg = (int)math.max(floor, kills * perKill);
                if (dmg <= 0) continue;

                // Through the one spell-damage door: armor, Invulnerable,
                // Liquid Courage and the death-ward floors apply.
                TheWaningBorder.Combat.SpellDamage.Apply(em, e, dmg, dmgType, faction);
            }
        }

        /// <summary>
        /// Heavy Bureaucracy. Enemy buildings in the circle produce nothing at
        /// all for the duration. Re-casting refreshes rather than stacking.
        /// </summary>
        private static void ApplyBuildingShutdown(EntityManager em, Faction faction,
            float3 center, float radius, float duration)
        {
            bool single = IsSingleTarget(radius);
            float r2 = radius * radius;

            var query = QC_BuildingTagLocalTransformFactionTag.Get(em, QT_BuildingTagLocalTransformFactionTag);
            using var entities = query.ToEntityArray(Allocator.Temp);
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            for (int i = 0; i < entities.Length; i++)
            {
                var e = entities[i];
                var owner = em.GetComponentData<FactionTag>(e).Value;
                // Allies of the caster are NOT spared (2026-10-19); only the
                // caster's own units and the curse are.
                if (owner == faction || owner == Faction.Border) continue;

                float3 p = em.GetComponentData<LocalTransform>(e).Position;
                float dx = p.x - center.x, dz = p.z - center.z;
                if (dx * dx + dz * dz > r2) continue;

                var stamp = new SectShutdown { TimeRemaining = duration };
                // Enableable (TransientState.cs): add once, then flip the bit.
                TransientState.Set(ecb, e, stamp);
                if (single) break;
            }

            ecb.Playback(em);
            ecb.Dispose();
        }

        /// <summary>
        /// Friendly Fire (Sew Disorder; Sects.md, 2026-10-18). Enemy units in
        /// the circle go mad: they KEEP their owner and colour, their owner
        /// loses control of them (NotControllableTag), and they attack
        /// everyone near them — their own side's units AND buildings included
        /// — while everyone may attack them. Duration 0 means Lv III — until
        /// killed. Only the caster's own units are spared (2026-10-19).
        ///
        /// Only <paramref name="share"/> of the eligible units in the circle
        /// go mad (2026-10-24: 30 %), picked by a shuffle seeded from the cast
        /// so every lockstep peer picks the same ones. A Heal cures them
        /// (<see cref="CureFriendlyFire"/>).
        /// </summary>
        private static void ApplyHostileConversion(EntityManager em, Faction faction,
            float3 center, float radius, float duration, float share)
        {
            float r2 = radius * radius;
            float stored = duration > 0f ? duration : SectEffectDuration.Permanent;
            int hit = 0, mine = 0;

            var query = QC_UnitTagLocalTransformFactionTag.Get(em, QT_UnitTagLocalTransformFactionTag);
            using var entities = query.ToEntityArray(Allocator.Temp);

            // Every eligible unit first, then the share of them that turns.
            var eligible = new NativeList<Entity>(entities.Length, Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                var e = entities[i];
                var owner = em.GetComponentData<FactionTag>(e).Value;
                if (owner == faction || owner == Faction.Border) continue;
                // Do not re-stamp an already-disordered unit: that would
                // overwrite OriginalFaction with the disordered faction and
                // strand the unit permanently.
                if (TransientState.Active<SectDisordered>(em, e)) continue;
                // The Shardbound King cannot be disabled (Curse_And_Shardroot.md § 3.1b).
                if (em.HasComponent<TheWaningBorder.Entities.AscendedHero>(e)) continue;

                float3 p = em.GetComponentData<LocalTransform>(e).Position;
                float dx = p.x - center.x, dz = p.z - center.z;
                if (dx * dx + dz * dz > r2) continue;
                eligible.Add(e);
            }

            // Deterministic order (entity index), then a partial shuffle
            // seeded from the cast itself — no UnityEngine.Random in the sim.
            eligible.Sort(new EntityIndexComparer());
            int take = share > 0f && share < 1f
                ? math.min(eligible.Length, (int)math.ceil(eligible.Length * share))
                : eligible.Length;
            uint seed = math.hash(new float4(center.x, center.z, (float)faction, eligible.Length)) | 1u;
            var rng = new Unity.Mathematics.Random(seed);
            for (int i = 0; i < take; i++)
            {
                int j = rng.NextInt(i, eligible.Length);
                var tmp = eligible[i];
                eligible[i] = eligible[j];
                eligible[j] = tmp;
            }

            var ecb = new EntityCommandBuffer(Allocator.Temp);
            for (int i = 0; i < take; i++)
            {
                var e = eligible[i];
                var owner = em.GetComponentData<FactionTag>(e).Value;
                bool hadNoControl = em.HasComponent<NotControllableTag>(e);
                TransientState.Set(ecb, e, new SectDisordered
                {
                    TimeRemaining   = stored,
                    OriginalFaction = owner,
                    AddedNoControl  = (byte)(hadNoControl ? 0 : 1),
                });
                // Out of its owner's hands (player and AI alike: selection,
                // CommandRouter and the AI roster all honour the tag), and its
                // standing orders dropped so it turns on whoever is nearest.
                if (!hadNoControl) ecb.AddComponent<NotControllableTag>(e);
                if (em.HasComponent<Target>(e)) ecb.SetComponent(e, new Target { Value = Entity.Null });
                if (em.HasComponent<TheWaningBorder.Core.Commands.Types.AttackCommand>(e))
                    ecb.RemoveComponent<TheWaningBorder.Core.Commands.Types.AttackCommand>(e);
                hit++;
                if (owner == GameSettings.LocalPlayerFaction) mine++;
            }
            eligible.Dispose();

            ecb.Playback(em);
            ecb.Dispose();
            if (mine > 0 && !GameSettings.IsSpectating)
                TheWaningBorder.Core.SimSignals.Announce(string.Format(
                    TheWaningBorder.Core.Localization.Loc.T("Friendly Fire! {0} of your units turned on their own side"), mine));
        }

        private struct EntityIndexComparer : System.Collections.Generic.IComparer<Entity>
        {
            public int Compare(Entity a, Entity b) => a.Index.CompareTo(b.Index);
        }

        /// <summary>
        /// End Friendly Fire on <paramref name="e"/> now — the Heal power's
        /// cure (2026-10-24). Gives the unit back to its owner exactly as the
        /// expiry in AlanthorSectEffectSystem does.
        /// </summary>
        private static void CureFriendlyFire(EntityManager em, EntityCommandBuffer ecb, Entity e)
        {
            if (!TransientState.Active<SectDisordered>(em, e)) return;
            var d = em.GetComponentData<SectDisordered>(e);
            if (d.AddedNoControl != 0 && em.HasComponent<NotControllableTag>(e))
                ecb.RemoveComponent<NotControllableTag>(e);
            ecb.SetComponentEnabled<SectDisordered>(e, false);
        }

        // ── Renewal ─────────────────────────────────────────────────────────

        /// <summary>
        /// Hands of Plenty. Heals a FRACTION of max HP — units and buildings
        /// alike, which is what makes it Renewal's signature rather than a
        /// second Heal Circle. A non-zero duration adds the Lv III regen tail.
        /// </summary>
        private static void ApplyCircleHealPercent(EntityManager em, Faction faction,
            float3 center, float radius, float fraction, float duration)
        {
            float r2 = radius * radius;

            var query = QC_HealthLocalTransformFactionTag.Get(em, QT_HealthLocalTransformFactionTag);
            using var entities = query.ToEntityArray(Allocator.Temp);
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            for (int i = 0; i < entities.Length; i++)
            {
                var e = entities[i];
                // Friendly-only power: reaches allies too. docs/Design/Teams.md
                if (!Alliances.AreAllied(faction, em.GetComponentData<FactionTag>(e).Value)) continue;

                float3 p = em.GetComponentData<LocalTransform>(e).Position;
                float dx = p.x - center.x, dz = p.z - center.z;
                if (dx * dx + dz * dz > r2) continue;

                var hp = em.GetComponentData<Health>(e);
                if (hp.Value <= 0) continue;            // dead, and DeathSystem owns it
                if (FeraldisWards.RepairBarred(em, e)) continue;      // a building beside an enemy's Rust Ward
                hp.Value = math.min(hp.Max, hp.Value + (int)(hp.Max * fraction));
                em.SetComponentData(e, hp);

                // The Heal cures Friendly Fire (2026-10-24). A maddened unit
                // keeps its owner, so its own side's Heal reaches it here.
                CureFriendlyFire(em, ecb, e);

                if (duration <= 0f) continue;
                // The tail restores the same fraction again, spread over the
                // duration, so Lv III reads as "80% now, 80% more over 10s".
                var tail = new SectRegenTail
                {
                    TimeRemaining     = duration,
                    FractionPerSecond = fraction / duration,
                };
                TransientState.Set(ecb, e, tail);
            }

            ecb.Playback(em);
            ecb.Dispose();
        }

        /// <summary>
        /// Raise Anew. Conjures ONE Watch Tower at the aim point — it never
        /// touches a construction queue.
        ///
        /// It used to ring THREE towers for any non-single-target radius,
        /// which is what the level-II cast was. One cast producing an
        /// instant three-tower fort was worth more than the level-III upgrade
        /// it leads to, and read as a wall appearing out of nowhere; the
        /// ladder now climbs in tower QUALITY (Lv 1 -> 2 -> 3, the last
        /// permanent) rather than in count. <paramref name="radius"/> is kept
        /// in the signature because the spec still carries one and the caller
        /// passes it; nothing here needs it any more.
        /// </summary>
        /// <summary>
        /// Raise Anew. <paramref name="structureLevel"/> (the spec's Magnitude)
        /// picks WHICH of the three isolated Renewal structures is conjured —
        /// it is not a level on one shared tower.
        ///
        /// <paramref name="duration"/> is ignored on purpose: every level is
        /// permanent now (docs/Design/Sects.md §4). The parameter survives
        /// because DispatchEffect hands every kind the spec's duration.
        /// </summary>
        private static void RaiseWatchTowers(EntityManager em, Faction faction,
            float3 center, float radius, byte structureLevel, float duration)
        {
            if (structureLevel < 1) structureLevel = 1;
            RaiseOneTower(em, faction, center, structureLevel);
        }

        private static void RaiseOneTower(EntityManager em, Faction faction,
            float3 position, byte structureLevel)
        {
            // THROUGH THE DISPATCHER, NOT WatchTower.Create DIRECT
            // (2026-09-04, MP harness catch #9). The bare per-building factory
            // attaches no NetworkedEntity, so a conjured tower existed
            // identically on every peer yet was UNADDRESSABLE by lockstep
            // commands — the AI's later "upgrade tower to L3" queued with an
            // invalid target id, applied on the host and rejected on clients,
            // forking the bank (host spent 133 supplies + 60 iron nobody else
            // did, tick 9540). BuildingFactory.Create assigns the
            // deterministic NetworkIdGenerator id; this method runs inside
            // SectPower command playback on every peer at the same tick, so
            // all peers agree on it.
            //
            // THREE SEPARATE BUILDINGS, not one tower scaled up. Each carries
            // its own SO, so the ladder's stats are authored data a designer
            // can find and tune — rather than an HP multiplier applied at cast
            // time, which is the magic-number pattern the factories were purged
            // of.
            string id = structureLevel switch
            {
                1 => TheWaningBorder.Entities.RenewalTower.Id,
                2 => TheWaningBorder.Entities.RenewalFortification.Id,
                _ => TheWaningBorder.Entities.RenewalFortress.Id,
            };

            TheWaningBorder.Entities.BuildingFactory.Create(em, id, position, faction);

            // No SectConjuredTower and no BuildingUpgradeState. The first was
            // the expiry timer these structures no longer have; the second
            // belongs to the Watch Tower's Lv 1-3 ladder, which this power no
            // longer rides. What is raised is simply a building — it lives or
            // dies like any other.
        }

        /// <summary>Second Wind. Allied units in the circle cannot drop below 1 HP.</summary>
        private static void ApplyDeathWard(EntityManager em, Faction faction,
            float3 center, float radius, float healOnExpiry, float duration, float damageTaken)
        {
            StampOnAlliedUnits(em, faction, center, radius, (ecb, e) =>
            {
                var ward = new SectDeathWard
                {
                    TimeRemaining   = duration,
                    HealOnExpiry    = healOnExpiry,
                    DamageTakenMult = damageTaken,
                };
                TransientState.Set(ecb, e, ward);
            });
        }

        // ── Fortitude ───────────────────────────────────────────────────────

        /// <summary>
        /// Stoneveil. Veiled units keep moving — faster — but are invisible,
        /// untargetable and unable to interact with anything. StealthTag does
        /// the invisibility; SectVeiled carries the rest.
        /// </summary>
        private static void ApplyVeil(EntityManager em, Faction faction,
            float3 center, float radius, float damageOnExpiry, float duration)
        {
            // The move bonus is not in the design text as a number; 25% is the
            // same step the game's other speed buffs use, and it is what makes
            // "you may reposition, you may not fight" a real choice.
            const float VeilSpeedBonus = 0.25f;

            StampOnAlliedUnits(em, faction, center, radius, (ecb, e) =>
            {
                var veil = new SectVeiled
                {
                    TimeRemaining  = duration,
                    SpeedBonus     = VeilSpeedBonus,
                    DamageOnExpiry = damageOnExpiry,
                };
                TransientState.Set(ecb, e, veil);

                var stealth = new StealthTag { TimeRemaining = duration };
                TransientState.Set(ecb, e, stealth);

                // The move bonus rides the ordinary speed buff rather than a
                // bespoke path, so the movement stack needs no knowledge of
                // veiling at all.
                var speed = new SpellBuff
                {
                    SpeedMultiplier = 1f + VeilSpeedBonus,
                    TimeRemaining   = duration,
                };
                TheWaningBorder.Combat.CombatDamageHelper.MergeSpellBuff(em, ecb, e, speed);
            });
        }

        /// <summary>
        /// Bulwark. Allied buildings gain a temporary HP grant; Lv III also
        /// reflects melee damage. The grant is recorded so expiry can take back
        /// exactly what it gave.
        /// </summary>
        private static void ApplyBulwark(EntityManager em, Faction faction,
            float3 center, float radius, float hpFraction, float duration, byte level)
        {
            bool single = IsSingleTarget(radius);
            float reflect = level >= 3 ? 0.20f : 0f;
            float r2 = radius * radius;

            var query = QC_BuildingTagHealthLocalTransformFactionTag.Get(em, QT_BuildingTagHealthLocalTransformFactionTag);
            using var entities = query.ToEntityArray(Allocator.Temp);
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            for (int i = 0; i < entities.Length; i++)
            {
                var e = entities[i];
                // Friendly-only power: reaches allies too. docs/Design/Teams.md
                if (!Alliances.AreAllied(faction, em.GetComponentData<FactionTag>(e).Value)) continue;
                // Already bulwarked: refreshing would grant a second block of HP
                // on top of the first and never give it back.
                if (TransientState.Active<SectBulwark>(em, e)) continue;

                float3 p = em.GetComponentData<LocalTransform>(e).Position;
                float dx = p.x - center.x, dz = p.z - center.z;
                if (dx * dx + dz * dz > r2) continue;

                var hp = em.GetComponentData<Health>(e);
                if (hp.Value <= 0) continue;
                int granted = (int)(hp.Max * hpFraction);
                hp.Max   += granted;
                hp.Value += granted;
                em.SetComponentData(e, hp);

                TransientState.Set(ecb, e, new SectBulwark
                {
                    TimeRemaining = duration,
                    GrantedHp     = granted,
                    MeleeReflect  = reflect,
                });

                if (reflect > 0f)
                {
                    var buff = new SpellBuff { DamageReflect = reflect, TimeRemaining = duration };
                    TheWaningBorder.Combat.CombatDamageHelper.MergeSpellBuff(em, ecb, e, buff);
                }

                if (single) break;
            }

            ecb.Playback(em);
            ecb.Dispose();
        }

        /// <summary>Immovable III. Allied units take no damage for the duration.</summary>
        private static void ApplyInvulnerable(EntityManager em, Faction faction,
            float3 center, float radius, float duration)
        {
            StampOnAlliedUnits(em, faction, center, radius, (ecb, e) =>
            {
                var inv = new Invulnerable { TimeRemaining = duration };
                TransientState.Set(ecb, e, inv);
            });
        }

        // ── Reclamation ─────────────────────────────────────────────────────

        /// <summary>
        /// Harvest the Veil. The nearest resource node to the aim point
        /// over-yields on a 5 s tick for the duration. Always single-target —
        /// the escalation is in the yield, not the reach.
        /// </summary>
        private static void ApplyNodeOverYield(EntityManager em, Faction faction,
            float3 center, float radius, float duration, byte level)
        {
            // Generous pick radius: the player aims at a node, and asking them
            // to click within 1.5 m of its centre would be a precision test,
            // not a decision.
            const float PickRadius = 6f;
            float r2 = PickRadius * PickRadius;

            var query = QC_IronDepositStateLocalTransform.Get(em, QT_IronDepositStateLocalTransform);
            using var entities = query.ToEntityArray(Allocator.Temp);

            Entity best = Entity.Null;
            float bestD2 = float.MaxValue;
            for (int i = 0; i < entities.Length; i++)
            {
                var e = entities[i];
                float3 p = em.GetComponentData<LocalTransform>(e).Position;
                float dx = p.x - center.x, dz = p.z - center.z;
                float d2 = dx * dx + dz * dz;
                if (d2 > r2 || d2 >= bestD2) continue;
                bestD2 = d2;
                best = e;
            }

            if (best == Entity.Null) return;

            var stamp = new SectNodeOverYield
            {
                TimeRemaining = duration,
                // Pay the first tick immediately rather than after 5 s of
                // nothing — a 30 s power that looks dead for its first sixth
                // reads as broken.
                TickTimer     = 0f,
                Level         = level,
                Beneficiary   = faction,
            };
            if (em.HasComponent<SectNodeOverYield>(best)) em.SetComponentData(best, stamp);
            else                                          em.AddComponentData(best, stamp);
        }

        /// <summary>
        /// Cleanse. Spawns an effect entity that pumps player influence into
        /// the circle for its duration — the curse recedes wherever player
        /// influence wins, so this pushes the border back and claims ground in
        /// one motion. Lv III also heals allies standing in it.
        /// </summary>
        private static void SpawnInfluenceBurst(EntityManager em, Faction faction,
            float3 center, float radius, float perSecond, float duration, byte level)
        {
            var e = em.CreateEntity(
                typeof(SectInfluenceBurst), typeof(LocalTransform), typeof(FactionTag));

            em.SetComponentData(e, new SectInfluenceBurst
            {
                TimeRemaining = duration,
                Radius        = radius,
                PerSecond     = perSecond,
                HealsAllies   = level >= 3,
                Owner         = faction,
            });
            em.SetComponentData(e, LocalTransform.FromPositionRotationScale(
                center, quaternion.identity, 1f));
            em.SetComponentData(e, new FactionTag { Value = faction });
        }

        /// <summary>Veil-Touched. Allied units take no curse damage.</summary>
        private static void ApplyCurseWard(EntityManager em, Faction faction,
            float3 center, float radius, float speedBonus, float duration)
        {
            StampOnAlliedUnits(em, faction, center, radius, (ecb, e) =>
            {
                var ward = new SectCurseWard
                {
                    TimeRemaining          = duration,
                    CursedGroundSpeedBonus = speedBonus,
                };
                TransientState.Set(ecb, e, ward);
            });
        }

        // ── Shared ──────────────────────────────────────────────────────────

        /// <summary>
        /// Walk allied units inside the circle and let the caller stamp each
        /// one through an ECB. Six of the ten canon effects differ only in
        /// what they stamp; this is that loop, written once.
        /// </summary>
        private static void StampOnAlliedUnits(EntityManager em, Faction faction,
            float3 center, float radius, System.Action<EntityCommandBuffer, Entity> stamp)
        {
            float r2 = radius * radius;

            var query = QC_UnitTagLocalTransformFactionTag.Get(em, QT_UnitTagLocalTransformFactionTag);
            using var entities = query.ToEntityArray(Allocator.Temp);
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            for (int i = 0; i < entities.Length; i++)
            {
                var e = entities[i];
                // Friendly-only power: reaches allies too. docs/Design/Teams.md
                if (!Alliances.AreAllied(faction, em.GetComponentData<FactionTag>(e).Value)) continue;

                float3 p = em.GetComponentData<LocalTransform>(e).Position;
                float dx = p.x - center.x, dz = p.z - center.z;
                if (dx * dx + dz * dz > r2) continue;

                stamp(ecb, e);
            }

            ecb.Playback(em);
            ecb.Dispose();
        }
    }
}
