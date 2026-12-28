// FeraldisSects.cs
// What the four Feraldis sects' buildings do while they stand, what their
// research does and what their units do when they strike
// (docs/Design/Sects.md § 6). One building per sect:
//
//   War    Muster Yard   rituals and revivals cost fewer lives
//   Ash    Ash Pyre      fire hurts its owner's units less; giants drink burning blood
//   Ruin   Ruinworks     its owner's units hurt buildings more
//   Wrath  Chain Altar   its owner's dead make the living hit harder
//
// Everything here reads replicated state only, so every peer gets the same answer.

using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Economy;
using Unity.Collections;
using Unity.Entities;
using TheWaningBorder.Core.Multiplayer;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Sects
{
    public static class FeraldisSects
    {
        private static FeraldisSectsConfig _cfg;
        public static FeraldisSectsConfig Cfg => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<FeraldisSectsConfig>());

        static readonly ComponentType[] QT_Bodies =
        {
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<Health>(),
            ComponentType.ReadOnly<UnitTag>(),
        };
        static CachedEntityQuery QC_Bodies;

        static readonly ComponentType[] QT_Buildings =
        {
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<Health>(),
            ComponentType.ReadOnly<BuildingTag>(),
        };
        static CachedEntityQuery QC_Buildings;

        static readonly ComponentType[] QT_BurningBlood =
        {
            ComponentType.ReadWrite<BurningBlood>(),
            ComponentType.ReadOnly<BurningGround>(),
            ComponentType.ReadOnly<LocalTransform>(),
        };
        static CachedEntityQuery QC_BurningBlood;

        // ── War ───────────────────────────────────────────────────────────

        /// <summary>Lives a ritual costs this faction, out of <paramref name="lives"/>.</summary>
        public static int Lives(EntityManager em, Faction faction, int lives)
            => lives > 0 && SectQuery.HasStandingSectBuilding(em, faction, Entities.MusterYard.BuildingId)
                // The epsilon keeps 10 x 0.8 at 8: a float product may land just above it.
                ? math.max(1, (int)math.ceil(lives * Cfg.musterLivesShare - 0.001f)) : lives;

        // ── Ash ───────────────────────────────────────────────────────────

        /// <summary>Share of fire damage a unit or building takes: less with an Ash Pyre, more near a hostile Cinderwife.</summary>
        public static float FireShare(EntityManager em, Entity victim)
            => FeraldisHeroes.FireShare(em, victim)
               * (em.HasComponent<UnitTag>(victim) && em.HasComponent<FactionTag>(victim)
                  && SectQuery.HasStandingSectBuilding(em, em.GetComponentData<FactionTag>(victim).Value, Entities.AshPyre.BuildingId)
                    ? Cfg.pyreFireShare : 1f);

        /// <summary>Everburning: a fire this faction lights burns longer and hotter.</summary>
        public static BurningGround Feed(Faction faction, BurningGround fire)
        {
            if (!SectResearchEffects.Has(faction, SectResearchEffects.Everburning)) return fire;
            fire.DPS *= Cfg.everburningDamage;
            fire.TimeRemaining *= Cfg.everburningTime;
            return fire;
        }

        /// <summary>Is there burning blood within reach that this faction's giants can drink?</summary>
        public static bool BurningBloodNear(EntityManager em, Faction faction, float3 at, float reach)
            => FindBurningBlood(em, faction, at, reach) != Entity.Null;

        /// <summary>One drink out of burning blood: the share of what is left in it.</summary>
        public static float DrinkBurningBlood(EntityManager em, Faction faction, float3 at, float reach, float share)
        {
            var fire = FindBurningBlood(em, faction, at, reach);
            if (fire == Entity.Null) return 0f;
            var blood = em.GetComponentData<BurningBlood>(fire);
            float drunk = blood.Left * share;
            blood.Left -= drunk;
            em.SetComponentData(fire, blood);
            return drunk;
        }

        /// <summary>The fire with the most blood left in it, within reach.</summary>
        private static Entity FindBurningBlood(EntityManager em, Faction faction, float3 at, float reach)
        {
            var q = QC_BurningBlood.Get(em, QT_BurningBlood);
            if (q.IsEmptyIgnoreFilter
                || !SectQuery.HasStandingSectBuilding(em, faction, Entities.AshPyre.BuildingId)) return Entity.Null;
            using var fires = q.ToEntityArray(Allocator.Temp);
            var best = Entity.Null;
            float most = 0.01f;
            for (int i = 0; i < fires.Length; i++)
            {
                float left = em.GetComponentData<BurningBlood>(fires[i]).Left;
                float r = em.GetComponentData<BurningGround>(fires[i]).Radius + reach;
                if (left <= most
                    || math.distancesq(em.GetComponentData<LocalTransform>(fires[i]).Position.xz, at.xz) > r * r) continue;
                most = left;
                best = fires[i];
            }
            return best;
        }

        // ── what a blow is worth ──────────────────────────────────────────

        /// <summary>Everything that makes this attacker's blow harder: the Chain
        /// Altar's anger, a Warbreaker's company and, on a building, the Ruinworks.</summary>
        private static float Strength(EntityManager em, Entity attacker, Entity target)
        {
            if (!em.HasComponent<UnitTag>(attacker) || !em.HasComponent<FactionTag>(attacker)) return 1f;
            var faction = em.GetComponentData<FactionTag>(attacker).Value;
            float mult = 1f;

            var altar = SectQuery.StandingSectBuilding<ChainAltarTag>(em, faction);
            if (altar != Entity.Null && em.HasComponent<AltarGrief>(altar))
                mult += math.min(Cfg.altarMaxDamage, em.GetComponentData<AltarGrief>(altar).Deaths * Cfg.altarDamagePerDeath);

            if (em.HasComponent<BuildingTag>(target)
                && SectQuery.HasStandingSectBuilding(em, faction, Entities.Ruinworks.BuildingId))
                mult *= Cfg.ruinworksBuildingDamage;

            mult *= FeraldisHeroes.Strength(em, attacker, faction);
            if (em.HasComponent<WarbreakerTrait>(attacker))
                mult *= 1f + math.min(Cfg.warbreakerMaxDamage, AlliesNear(em, attacker, faction) * Cfg.warbreakerDamagePerAlly);
            return mult;
        }

        private static int AlliesNear(EntityManager em, Entity unit, Faction faction)
        {
            var at = em.GetComponentData<LocalTransform>(unit).Position.xz;
            float r2 = Cfg.warbreakerRadius * Cfg.warbreakerRadius;
            int enough = (int)math.ceil(Cfg.warbreakerMaxDamage / math.max(0.001f, Cfg.warbreakerDamagePerAlly));
            var q = QC_Bodies.Get(em, QT_Bodies);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            int n = 0;
            for (int i = 0; i < ents.Length && n < enough; i++)
                if (ents[i] != unit && hps[i].Value > 0 && Alliances.AreAllied(faction, facs[i].Value)
                    && math.distancesq(xfs[i].Position.xz, at) <= r2) n++;
            return n;
        }

        /// <summary>
        /// The Feraldis half of the on-hit door (CombatDamageHelper): melee blows
        /// and shots both pass through it.
        /// </summary>
        public static int OnHit(EntityManager em, EntityCommandBuffer ecb, Entity attacker, Entity target, int damage)
        {
            if (attacker == Entity.Null || !em.Exists(attacker)) return damage;
            float mult = Strength(em, attacker, target);
            if (mult != 1f) damage = (int)math.round(damage * mult);
            if (!em.HasComponent<UnitTag>(target)) return damage;

            if (em.HasComponent<AshbladeTrait>(attacker))
                SetAlight(em, ecb, target, em.GetComponentData<FactionTag>(attacker).Value);
            if (em.HasComponent<ChaincasterTrait>(attacker))
                PassOn(em, attacker, target, damage);
            return damage;
        }

        /// <summary>
        /// A torch thrown at a building: its damage takes the place of the blow's
        /// own (CombatDamageHelper.ScaleVsBuilding), so what makes a blow harder has
        /// to be counted here again. <paramref name="armour"/> is the building's.
        /// </summary>
        public static int Torch(EntityManager em, Entity attacker, Entity target, int torch, int armour)
        {
            bool nullblade = em.HasComponent<NullbladeTrait>(attacker) && em.HasComponent<BuildingTag>(target);
            int damage = nullblade ? torch + Cfg.nullbladeBuildingDamage : math.max(0, torch - armour);
            return damage <= 0 ? 0 : (int)math.round(damage * Strength(em, attacker, target));
        }

        private static void SetAlight(EntityManager em, EntityCommandBuffer ecb, Entity victim, Faction source)
        {
            if (TransientState.Active<Invulnerable>(em, victim) || em.HasComponent<FireImmune>(victim)
                || TransientState.Active<PyreWalker>(em, victim)) return;
            bool ever = SectResearchEffects.Has(source, SectResearchEffects.Everburning);
            var burn = em.HasComponent<AshBurn>(victim) ? em.GetComponentData<AshBurn>(victim) : default;
            float dps = Cfg.ashbladeBurnPerSecond * (ever ? Cfg.everburningDamage : 1f);
            if (burn.Remaining > 0f && burn.DamagePerSecond > dps) return;   // it burns worse already
            burn.DamagePerSecond = dps;
            burn.Remaining = Cfg.ashbladeBurnSeconds * (ever ? Cfg.everburningTime : 1f);
            burn.Source = source;
            if (em.HasComponent<AshBurn>(victim)) em.SetComponentData(victim, burn);
            else ecb.AddComponent(victim, burn);
        }

        /// <summary>Sets a unit alight outside a blow. A worse fire on it already stays.</summary>
        internal static void Alight(EntityManager em, Entity victim, float dps, float seconds, Faction source)
        {
            if (TransientState.Active<Invulnerable>(em, victim) || em.HasComponent<FireImmune>(victim)
                || TransientState.Active<PyreWalker>(em, victim)) return;
            var burn = em.HasComponent<AshBurn>(victim) ? em.GetComponentData<AshBurn>(victim) : default;
            if (burn.Remaining * burn.DamagePerSecond > dps * seconds) return;
            burn.DamagePerSecond = dps;
            burn.Remaining = seconds;
            burn.Source = source;
            if (em.HasComponent<AshBurn>(victim)) em.SetComponentData(victim, burn);
            else em.AddComponentData(victim, burn);
        }

        /// <summary>The Chaincaster's damage runs on to the enemies nearest its
        /// target. It lands as a spell, so it never runs on a second time.</summary>
        private static void PassOn(EntityManager em, Entity attacker, Entity target, int damage)
        {
            int share = (int)math.round(damage * Cfg.chaincasterShare);
            if (share <= 0) return;
            var source = em.GetComponentData<FactionTag>(attacker).Value;
            var at = em.GetComponentData<LocalTransform>(target).Position.xz;
            var q = QC_Bodies.Get(em, QT_Bodies);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            var taken = new FixedList64Bytes<int>();
            for (int n = 0; n < Cfg.chaincasterTargets && n < taken.Capacity; n++)
            {
                int best = -1;
                float near = Cfg.chaincasterReach * Cfg.chaincasterReach;
                for (int i = 0; i < ents.Length; i++)
                {
                    if (ents[i] == target || hps[i].Value <= 0 || taken.Contains(i)
                        || !Alliances.AreHostile(source, facs[i].Value)) continue;
                    float d = math.distancesq(xfs[i].Position.xz, at);
                    // Ties go to the first in query order, the same on every peer.
                    if (d < near) { near = d; best = i; }
                }
                if (best < 0) return;
                taken.Add(best);
                NoteChainHarm(em, ents[best], SpellDamage.Apply(em, ents[best], share, DamageType.True, source));
                CombatVfxSignals.Post(ents[best], HitSource.Bolt, false, source);
            }
        }

        /// <summary>Harm that came through a chain: One Chain does not pass it on.</summary>
        private static void NoteChainHarm(EntityManager em, Entity victim, int harm)
        {
            if (harm <= 0 || !TransientState.Active<Chained>(em, victim)) return;
            var c = em.GetComponentData<Chained>(victim);
            c.LastHealth = math.max(em.GetComponentData<Health>(victim).Value, c.LastHealth - harm);
            em.SetComponentData(victim, c);
        }

        // ── what the powers do to a blow ──────────────────────────────────

        /// <summary>Seconds Final Hour's death ward outlasts it.</summary>
        internal const float WardMargin = 1f;

        /// <summary>A seized building its owner could not have built: it trains,
        /// researches and levels nothing.</summary>
        public static bool IsForeign(EntityManager em, Entity building)
            => em.HasComponent<SeizedBuilding>(building) && em.GetComponentData<SeizedBuilding>(building).Foreign != 0;

        /// <summary>Sunder III: siege does more to the building it is on.</summary>
        public static int SunderedSiege(EntityManager em, Entity target, int damage, DamageType type)
            => type == DamageType.Siege && TransientState.Active<Sundered>(em, target)
                ? (int)math.round(damage * em.GetComponentData<Sundered>(target).SiegeMultiplier) : damage;

        static readonly ComponentType[] QT_Smoke = { ComponentType.ReadOnly<SmokeCloud>(), ComponentType.ReadOnly<LocalTransform>() };
        static CachedEntityQuery QC_Smoke;

        /// <summary>
        /// Does this shot at a unit miss it in an Ashen Veil? Arrows and bolts only;
        /// a siege engine's blast needs no aim. The die is cast from who shoots whom
        /// and when, so every peer sees the same shot miss.
        /// </summary>
        public static bool LostInSmoke(EntityManager em, Entity target, Entity shooter, DamageType type, double time)
        {
            if (type == DamageType.Siege || !em.HasComponent<UnitTag>(target)) return false;
            var q = QC_Smoke.Get(em, QT_Smoke);
            if (q.IsEmptyIgnoreFilter) return false;
            using var clouds = q.ToComponentDataArray<SmokeCloud>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            var at = em.GetComponentData<LocalTransform>(target).Position.xz;
            float miss = 0f;
            for (int i = 0; i < clouds.Length; i++)
                if (math.distancesq(xfs[i].Position.xz, at) <= clouds[i].Radius * clouds[i].Radius)
                    miss = math.max(miss, clouds[i].MissShare);
            if (miss <= 0f) return false;
            uint die = math.hash(new uint3(NetId(em, target), NetId(em, shooter), (uint)math.round(time * 1000.0)));
            return die % 1000u < (uint)math.round(miss * 1000f);
        }

        private static uint NetId(EntityManager em, Entity e)
            => e != Entity.Null && em.Exists(e) && em.HasComponent<NetworkedEntity>(e)
                ? (uint)em.GetComponentData<NetworkedEntity>(e).NetworkId : 0u;

        // ── what a death is worth ─────────────────────────────────────────

        /// <summary>
        /// Called by DeathSystem for every unit and building, once, as it falls.
        /// Writes values only: nothing is added or destroyed here.
        /// </summary>
        public static void NoteDeath(EntityManager em, Entity dead, bool isBuilding)
        {
            // An own sacrifice, an own fire: nobody is credited, nothing follows.
            if (!TransientState.Active<LastDamagedByFaction>(em, dead) || !em.HasComponent<FactionTag>(dead)
                || !em.HasComponent<LocalTransform>(dead)) return;
            var owner = em.GetComponentData<FactionTag>(dead).Value;
            var killer = em.GetComponentData<LastDamagedByFaction>(dead).Value;
            if (!Alliances.AreHostile(killer, owner)) return;

            if (isBuilding)
            {
                if (SectResearchEffects.Has(killer, SectResearchEffects.Debris)
                    && !em.HasComponent<UnderConstruction>(dead) && !em.HasComponent<WallTag>(dead))
                    Burst(em, dead, killer);
                return;
            }

            FeraldisWards.Answer(em, dead, owner, killer);

            var altar = SectQuery.StandingSectBuilding<ChainAltarTag>(em, owner);
            if (altar != Entity.Null && em.HasComponent<AltarGrief>(altar))
            {
                var g = em.GetComponentData<AltarGrief>(altar);
                g.Deaths = math.min(g.Deaths + 1, (int)math.round(Cfg.altarMaxDamage / math.max(0.0001f, Cfg.altarDamagePerDeath)));
                g.Left = Cfg.altarMemorySeconds;
                em.SetComponentData(altar, g);
            }
            if (SectResearchEffects.Has(owner, SectResearchEffects.BloodDebt)) ShareOut(em, dead, owner);
        }

        /// <summary>Debris: a building that falls to its enemy bursts.</summary>
        private static void Burst(EntityManager em, Entity fallen, Faction killer)
        {
            float2 at = em.GetComponentData<LocalTransform>(fallen).Position.xz;
            float2 half = Half(em, fallen);
            int stone = (int)math.round(em.GetComponentData<Health>(fallen).Max * Cfg.debrisBuildingShare);

            var units = QC_Bodies.Get(em, QT_Bodies);
            using (var ents = units.ToEntityArray(Allocator.Temp))
                foreach (var e in ents)
                    if (FromWalls(em.GetComponentData<LocalTransform>(e).Position.xz, at, half) <= Cfg.debrisReach
                        && SpellDamage.Apply(em, e, Cfg.debrisUnitDamage, DamageType.Siege, killer) > 0)
                        CombatVfxSignals.Post(e, HitSource.Bolt, false, killer);

            var walls = QC_Buildings.Get(em, QT_Buildings);
            using (var ents = walls.ToEntityArray(Allocator.Temp))
                foreach (var e in ents)
                {
                    if (e == fallen || em.HasComponent<WallTag>(e)) continue;
                    // From wall to wall: a big building beside it is as near as a small one.
                    float2 gap = math.max(0f, math.abs(em.GetComponentData<LocalTransform>(e).Position.xz - at) - half - Half(em, e));
                    if (math.length(gap) > Cfg.debrisReach) continue;
                    // The one Fortress takes of it what it takes of any siege.
                    int damage = Combat.FortressFallSystem.ScaleHit(em, e, stone, DamageType.Siege, out _);
                    SpellDamage.Apply(em, e, damage, DamageType.True, killer);
                }
        }

        /// <summary>Final Hour: one of the caster's side dies and takes enemies with it.</summary>
        internal static void HourBurst(EntityManager em, Entity dying, in FinalHour hour)
        {
            float3 at = em.GetComponentData<LocalTransform>(dying).Position;
            if (hour.Bleeds != 0) Influence.BloodMap.AddBlood(at, Cfg.finalHourBlood);
            float r2 = Cfg.finalHourBurstRadius * Cfg.finalHourBurstRadius;
            using var ents = QC_Bodies.Get(em, QT_Bodies).ToEntityArray(Allocator.Temp);
            foreach (var e in ents)
                if (math.distancesq(em.GetComponentData<LocalTransform>(e).Position.xz, at.xz) <= r2)
                    SpellDamage.Apply(em, e, hour.BurstDamage, DamageType.Magic, hour.Source);
        }

        private static float2 Half(EntityManager em, Entity building)
        {
            if (!em.HasComponent<BuildingSize>(building)) return float2.zero;
            var s = em.GetComponentData<BuildingSize>(building);
            return new float2(s.Width, s.Height) * 0.5f;
        }

        /// <summary>Metres from a point to the walls of a building; 0 inside.</summary>
        public static float FromWalls(float2 point, float2 centre, float2 half)
            => math.length(math.max(0f, math.abs(point - centre) - half));

        /// <summary>The walls of a building, as half its width and depth.</summary>
        public static float2 HalfSize(EntityManager em, Entity building) => Half(em, building);

        /// <summary>Blood Debt: the fallen unit's full health, shared out evenly among
        /// its owner's wounded near it. What one of them has no room for goes to the others.</summary>
        private static void ShareOut(EntityManager em, Entity dead, Faction owner)
        {
            float2 at = em.GetComponentData<LocalTransform>(dead).Position.xz;
            float r2 = Cfg.bloodDebtRadius * Cfg.bloodDebtRadius;
            int left = em.GetComponentData<Health>(dead).Max;
            var q = QC_Bodies.Get(em, QT_Bodies);
            using var ents = q.ToEntityArray(Allocator.Temp);
            var wounded = new NativeList<Entity>(Allocator.Temp);
            foreach (var e in ents)
            {
                var hp = em.GetComponentData<Health>(e);
                if (hp.Value > 0 && hp.Value < hp.Max && em.GetComponentData<FactionTag>(e).Value == owner
                    && math.distancesq(em.GetComponentData<LocalTransform>(e).Position.xz, at) <= r2) wounded.Add(e);
            }
            while (left > 0 && wounded.Length > 0)
            {
                int share = math.max(1, left / wounded.Length);
                for (int i = wounded.Length - 1; i >= 0 && left > 0; i--)
                {
                    var hp = em.GetComponentData<Health>(wounded[i]);
                    int mend = math.min(math.min(share, left), hp.Max - hp.Value);
                    hp.Value += mend;
                    left -= mend;
                    em.SetComponentData(wounded[i], hp);
                    if (hp.Value >= hp.Max) wounded.RemoveAtSwapBack(i);
                }
            }
            wounded.Dispose();
        }
    }
}
