// BoundGlowSystem.cs
// Runs a Bound's Glow (docs/Design/Feraldis_The_Bound.md): refill, drain while
// fighting, then when it is dry the Thirst, Unravelling or Stiffening, in that
// order. Also the bindings that act on a timer (hook, censer, Unbinding) and
// binding research. BloodMap is main-thread managed state, hence SystemBase.

using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Entities;
using TheWaningBorder.Influence;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace TheWaningBorder.Feraldis
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(MeleeCombatSystem))]
    public partial class BoundGlowSystem : SystemBase
    {
        private EntityQuery _bound, _hooked, _research;

        protected override void OnCreate()
        {
            _bound = GetEntityQuery(ComponentType.ReadWrite<BoundGlow>(), ComponentType.ReadOnly<BoundLoadout>(),
                ComponentType.ReadWrite<BoundTimers>(), ComponentType.ReadWrite<Health>(), ComponentType.ReadOnly<LocalTransform>());
            _hooked = GetEntityQuery(ComponentType.ReadWrite<BoundHooked>(), ComponentType.ReadWrite<LocalTransform>());
            _research = GetEntityQuery(ComponentType.ReadWrite<BoundResearch>());
        }

        protected override void OnUpdate()
        {
            if (_bound.IsEmptyIgnoreFilter && _hooked.IsEmptyIgnoreFilter && _research.IsEmptyIgnoreFilter) return;
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0f) return;
            CompleteDependency();
            var em = EntityManager;

            using (var units = _bound.ToEntityArray(Allocator.Temp))
                foreach (var e in units) Tick(em, e, dt);
            Drag(em, dt);
            TickResearch(em, dt);
        }

        private static void Tick(EntityManager em, Entity e, float dt)
        {
            var c = BoundBindings.Cfg;
            var g = em.GetComponentData<BoundGlow>(e);
            var l = em.GetComponentData<BoundLoadout>(e);
            var t = em.GetComponentData<BoundTimers>(e);
            var hp = em.GetComponentData<Health>(e);
            var at = em.GetComponentData<LocalTransform>(e).Position;

            if (hp.Value <= 0) { Unbind(em, e, l, t, at); return; }

            // Fighting: it has struck or been hurt a moment ago.
            g.Fighting = hp.Value < g.LastHealth ? c.fightingLinger : math.max(0f, g.Fighting - dt);

            bool great = em.HasComponent<GreatUnit>(e);
            // The runes of a great unit: their clocks first, so what follows reads this frame's.
            var gu = great ? em.GetComponentData<GreatUnit>(e) : default;
            bool runes = great && em.HasComponent<RuneState>(e);
            var rs = runes ? em.GetComponentData<RuneState>(e) : default;
            if (runes) GreatRunes.Clock(em, e, l, g, ref rs, ref hp, dt);
            var own = Base(em, e, l, ref g, ref hp);
            g.Refill = great ? gu.Refill : c.baseRefill + c.refillPerForgeLevel * BoundBindings.TrialForgeLevel
                + c.refillPerVeilstoneTerritory * math.min(c.veilstoneTerritoryCap, BoundBindings.TrialVeilstoneTerritories);
            // A stiff Bound's bindings are asleep and cost nothing.
            g.Drain = g.Fighting > 0f && g.Stiff == 0 ? own.Drain + BoundBindings.Sum(l, b => b.drain) : 0f;
            if (runes)
            {
                g.Refill = rs.Starved > 0f ? 0f : g.Refill + GreatRunes.RestRefill(l, rs);
                if (GreatRunes.FreeFight(l, rs)) g.Drain = 0f;
            }
            // Bloodfury (Sects.md § 6).
            if (great && TransientState.Active<GlowSpared>(em, e)) g.Drain = 0f;
            g.Value += (g.Refill - g.Drain) * dt;

            if (great) g.Max = c.baseGlow + BoundBindings.Sum(l, x => x.extraGlow) + gu.GlowStore;
            g.Drinking = 0;
            g.Burning = 0;
            float limit = great ? math.max(Rituals.Cfg.burnHealthCap, gu.BurnCap) : hp.Max * c.burnLimitShare;
            bool spent = false;
            if (great)
            {
                // A great unit that fights with no Glow pays in health, up to
                // the cap, and soaks up the blood it stands on whenever it has room.
                if (g.Value < 0f)
                {
                    float owed = -g.Value / c.glowPerHealth;
                    float burn = g.Unravel != 0 ? math.min(owed, math.max(0f, limit - g.Burned)) : 0f;
                    g.Value = 0f;
                    if (burn > 0f) { g.Burning = 1; g.Burned += burn; g.HealthAccumulator -= burn; }
                    spent = burn < owed;
                }
                g.Hungry = (byte)(g.Value < g.Max && rs.Starved <= 0f ? 1 : 0);
            }
            // A Bound (prototype) feeds only once dry: on blood, else on itself, else it stiffens.
            else
            {
                if (g.Value <= 0f) { g.Value = 0f; g.Hungry = 1; }
                if (g.Value >= g.Max * c.feedUntilShare) g.Hungry = 0;
            }
            if (g.Hungry != 0)
            {
                // Long Reach drinks from blood it does not stand on.
                bool wet = BloodMap.SampleWorld(at.x, at.z) >= c.minimumBlood
                    || gu.DrinkReach > 0f && BloodMap.AnyWithin(at.x, at.z, c.drinkRadius + gu.DrinkReach, c.minimumBlood);
                // With an Ash Pyre standing, blood that burns feeds a giant all the same.
                bool burning = !wet && great && em.HasComponent<FactionTag>(e) && Sects.FeraldisSects.BurningBloodNear(
                    em, em.GetComponentData<FactionTag>(e).Value, at, gu.DrinkReach);
                if (wet || burning)
                {
                    g.Drinking = 1;
                    g.DrinkTimer -= dt;
                    if (g.DrinkTimer <= 0f)
                    {
                        g.DrinkTimer = c.drinkInterval;
                        float blood = burning
                            ? Sects.FeraldisSects.DrinkBurningBlood(em, em.GetComponentData<FactionTag>(e).Value, at, gu.DrinkReach, c.drinkShare)
                            : BloodMap.Consume(at.x, at.z, c.drinkRadius + gu.DrinkReach, c.drinkShare);
                        // Consume gives the mean of the circle: a wider one counts for its size,
                        // so reaching further never yields less than standing in it did.
                        if (gu.DrinkReach > 0f && !burning)
                        {
                            float wider = 1f + gu.DrinkReach / c.drinkRadius;
                            blood = math.min(1f, blood * wider * wider);
                        }
                        if (great) blood *= math.max(1f, gu.BloodShare);
                        g.Value += blood * c.glowPerDrink * GreatRunes.Thirst(l, g, rs);
                    }
                }
                else if (!great && g.Unravel != 0 && g.Burned < limit && hp.Value > limit)
                {
                    g.Burning = 1;
                    float burn = math.min(c.burnHealthPerSecond * dt, limit - g.Burned);
                    g.Burned += burn;
                    g.HealthAccumulator -= burn;
                    g.Value += burn * c.glowPerHealth;
                }
            }
            g.Value = math.min(g.Value, g.Max);
            // A great unit stiffens only when it fought dry with no health left to spend.
            if (great ? spent : g.Value <= 0f) g.Stiff = 1;
            else if (g.Value >= g.Max * c.wakeShare) g.Stiff = 0;

            // Burned health comes back only beside a Great Forge, or for a great
            // unit beside its own ritual building.
            if (g.Burned > 0f && g.Fighting <= 0f
                && (great ? gu.AtHome != 0 : BoundBindings.AtForge(em, e)))
            {
                float back = math.min(g.Burned, (great ? Rituals.Cfg.homeRestorePerSecond * RitualSystem.HomeMend(em.GetComponentData<FactionTag>(e).Value) : c.forgeRestorePerSecond) * dt);
                g.Burned -= back;
                g.HealthAccumulator += back;
            }
            int runeArmour = 0;
            if (runes)
            {
                GreatRunes.Running(l, rs, out runeArmour, out float mend);
                g.HealthAccumulator += mend * dt;
            }
            int whole = (int)g.HealthAccumulator;
            g.HealthAccumulator -= whole;
            hp.Value = math.clamp(hp.Value + whole, 1, math.max(1, hp.Max - (int)g.Burned));
            g.LastHealth = hp.Value;
            em.SetComponentData(e, hp);

            t.RelicActive = math.max(0f, t.RelicActive - dt);
            t.RelicCooldown = math.max(0f, t.RelicCooldown - dt);
            t.Hook = math.max(0f, t.Hook - dt);
            t.Fire = math.max(0f, t.Fire - dt);

            g.SpeedMult = BoundBindings.Product(l, g, b => b.speedMultiplier);
            g.DamageMult = BoundBindings.Product(l, g, b => b.damageMultiplier);
            if (g.Stiff != 0) { g.SpeedMult *= c.stiffSpeed; g.DamageMult *= c.stiffDamage; }
            else if (t.RelicActive > 0f)
            {
                var relic = BoundBindings.Get(l.Relic);
                if (relic != null && relic.castSpeedMultiplier > 0f) g.SpeedMult *= relic.castSpeedMultiplier;
                if (relic != null && relic.castDamageMultiplier > 0f) g.DamageMult *= relic.castDamageMultiplier;
            }
            if (runes && g.Stiff == 0) GreatRunes.Multipliers(l, ref g, rs);
            em.SetComponentData(e, g);
            if (runes) em.SetComponentData(e, rs);

            Armour(em, e, own, l, g, runeArmour);
            Act(em, e, l, g, ref t, at);
            em.SetComponentData(e, t);
        }

        /// <summary>The Bound's own numbers, read off it the first time; what a new
        /// loadout changes for good (health, splash, riders on its shots) is set here.</summary>
        private static BoundBase Base(EntityManager em, Entity e, in BoundLoadout l, ref BoundGlow g, ref Health hp)
        {
            var b = em.GetComponentData<BoundBase>(e);
            if (b.Ready == 0)
            {
                b.Ready = 1;
                b.Defense = em.GetComponentData<Defense>(e);
                b.DamageType = em.GetComponentData<DamageTypeData>(e).Value;
                b.MaxHealth = hp.Max;
                b.Cooldown = em.GetComponentData<AttackCooldown>(e).Cooldown;
                b.AoeRadius = em.HasComponent<AOEShooterData>(e) ? em.GetComponentData<AOEShooterData>(e).Radius : 0f;
            }
            else if (b.Worn.Equals(l)) return b;
            b.Worn = l;
            em.SetComponentData(e, b);

            int max = (int)(b.MaxHealth * BoundBindings.Product(l, default, x => x.maxHealthMultiplier));
            if (max != hp.Max)
            {
                hp.Value = math.max(1, (int)((long)hp.Value * max / hp.Max));
                hp.Max = max;
                g.LastHealth = hp.Value;
            }
            g.Max = BoundBindings.Cfg.baseGlow + BoundBindings.Sum(l, x => x.extraGlow);
            if (b.AoeRadius > 0f)
                em.SetComponentData(e, new AOEShooterData { Radius = b.AoeRadius + BoundBindings.Sum(l, x => x.splashRadius) });

            int walls = (int)BoundBindings.Sum(l, x => x.bonusVsBuilding);
            var bonus = UnitTagParse.Bonus(TechCatalog.Unit(em.GetComponentData<UnitTypeId>(e).Value.ToString()).bonusVsTags);
            if (walls > 0) { bonus.Mask3 = UnitTagParse.Tag("Building"); bonus.Amount3 = walls; }
            Rider(em, e, !bonus.IsEmpty, bonus);
            if (em.HasComponent<ArcherState>(e))
            {
                float bleed = BoundBindings.Sum(l, x => x.bleedDamagePerSecond);
                Rider(em, e, bleed > 0f, new InflictsBleed
                    { DamagePerSecond = bleed, Duration = BoundBindings.Sum(l, x => x.bleedSeconds) });
                float ignite = BoundBindings.Sum(l, x => x.igniteRadius);
                Rider(em, e, ignite > 0f, new IgnitesBlood
                {
                    Radius = ignite, DamagePerSecond = BoundBindings.Sum(l, x => x.igniteDamagePerSecond),
                    Duration = BoundBindings.Sum(l, x => x.igniteSeconds),
                });
            }
            return b;
        }

        private static void Rider<T>(EntityManager em, Entity e, bool on, T value) where T : unmanaged, IComponentData
        {
            if (!on) { if (em.HasComponent<T>(e)) em.RemoveComponent<T>(e); }
            else if (em.HasComponent<T>(e)) em.SetComponentData(e, value);
            else em.AddComponentData(e, value);
        }

        /// <summary>Armour, damage type and rate of attack follow what works this moment.</summary>
        private static void Armour(EntityManager em, Entity e, in BoundBase own, in BoundLoadout l, in BoundGlow g, int cast)
        {
            var d = own.Defense;
            d.Melee += cast;
            d.Ranged += cast;
            d.Siege += cast;
            bool siege = false;
            var cd = em.GetComponentData<AttackCooldown>(e);
            cd.Cooldown = own.Cooldown / BoundBindings.Product(l, g, b => b.attackRateMultiplier);
            em.SetComponentData(e, cd);
            for (int i = 0; i < BoundBindings.SlotCount; i++)
            {
                var b = BoundBindings.Get(BoundBindings.In(l, (BoundSlot)i));
                if (!BoundBindings.Works(b, g)) continue;
                d.Melee += b.armourMelee;
                d.Ranged += b.armourRanged;
                d.Siege += b.armourSiege;
                siege |= b.siegeDamage;
            }
            em.SetComponentData(e, d);
            em.SetComponentData(e, new DamageTypeData { Value = siege ? DamageType.Siege : own.DamageType });
        }

        private static void Act(EntityManager em, Entity e, in BoundLoadout l, in BoundGlow g, ref BoundTimers t, float3 at)
        {
            var c = BoundBindings.Cfg;
            for (int i = 0; i < BoundBindings.SlotCount; i++)
            {
                var b = BoundBindings.Get(BoundBindings.In(l, (BoundSlot)i));
                if (!BoundBindings.Works(b, g)) continue;

                if (b.fireInterval > 0f && t.Fire <= 0f && g.Fighting > 0f)
                {
                    t.Fire = b.fireInterval;
                    BoundBindings.Blast(em, e, b.fireRadius, b.fireDamage);
                    BloodMap.Consume(at.x, at.z, b.fireRadius, b.fireBurnsBlood);
                }
                if (b.hookInterval > 0f && t.Hook <= 0f && em.HasComponent<Target>(e))
                {
                    var prey = em.GetComponentData<Target>(e).Value;
                    if (prey == Entity.Null || !em.Exists(prey) || !em.HasComponent<UnitTag>(prey)
                        || !em.HasComponent<LocalTransform>(prey) || em.HasComponent<BoundHooked>(prey)) continue;
                    float dist = math.distance(em.GetComponentData<LocalTransform>(prey).Position.xz, at.xz);
                    if (dist > b.hookRange || dist < c.hookStopDistance * 2f) continue;
                    t.Hook = b.hookInterval;
                    em.AddComponentData(prey, new BoundHooked { By = e, Remaining = dist / c.hookSpeed + 0.5f });
                }
            }
        }

        private void Drag(EntityManager em, float dt)
        {
            if (_hooked.IsEmptyIgnoreFilter) return;
            using var list = _hooked.ToEntityArray(Allocator.Temp);
            var c = BoundBindings.Cfg;
            foreach (var e in list)
            {
                var h = em.GetComponentData<BoundHooked>(e);
                h.Remaining -= dt;
                bool done = h.Remaining <= 0f || !em.Exists(h.By) || !em.HasComponent<LocalTransform>(h.By);
                if (!done)
                {
                    var xf = em.GetComponentData<LocalTransform>(e);
                    var to = em.GetComponentData<LocalTransform>(h.By).Position;
                    float dist = math.distance(xf.Position.xz, to.xz);
                    done = dist <= c.hookStopDistance;
                    if (!done)
                    {
                        xf.Position = math.lerp(xf.Position, to, math.min(1f, c.hookSpeed * dt / dist));
                        em.SetComponentData(e, xf);
                        em.SetComponentData(e, h);
                    }
                }
                if (done) em.RemoveComponent<BoundHooked>(e);
            }
        }

        /// <summary>Unbinding: the dead Bound goes off once and leaves a pool.</summary>
        private static void Unbind(EntityManager em, Entity e, in BoundLoadout l, BoundTimers t, float3 at)
        {
            if (t.Unbound != 0) return;
            t.Unbound = 1;
            em.SetComponentData(e, t);
            GreatRunes.OnFall(em, e, l);
            for (int slot = 0; slot < BoundBindings.SlotCount; slot++)
            {
                // The relic of a Bound, or a rune of a great unit.
                if (slot == (int)BoundSlot.Arms || slot == (int)BoundSlot.Armour) continue;
                var b = BoundBindings.Get(BoundBindings.In(l, (BoundSlot)slot));
                if (b == null || b.deathDamage <= 0) continue;
                BoundBindings.Blast(em, e, b.deathRadius, b.deathDamage);
                for (int i = 0; i < 8; i++)
                {
                    math.sincos(i * math.PI / 4f, out float s, out float o);
                    float r = b.deathRadius * 0.5f;
                    BloodMap.AddBlood(new Vector3(at.x + o * r, at.y, at.z + s * r), b.deathBlood);
                }
            }
        }

        private void TickResearch(EntityManager em, float dt)
        {
            if (_research.IsEmptyIgnoreFilter) return;
            using var list = _research.ToEntityArray(Allocator.Temp);
            foreach (var e in list)
            {
                var r = em.GetComponentData<BoundResearch>(e);
                r.Remaining -= dt;
                if (r.Remaining > 0f) { em.SetComponentData(e, r); continue; }
                BoundBindings.CompleteResearch(r.Faction, r.Binding);
                em.DestroyEntity(e);
            }
        }
    }
}
