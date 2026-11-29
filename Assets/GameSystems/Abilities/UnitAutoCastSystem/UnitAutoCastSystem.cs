// UnitAutoCastSystem.cs
// NORMAL UNITS USE THEIR CAST SKILLS BY THEMSELVES (2026-11-29; the
// "automatic Choreographed Volleys" of decision 71, extended to the cavalry
// horns and Ranging Shot). Each skill's automatic use is on by default and
// can be switched off per unit (UnitSkillSwitches; right-click on the skill's
// button, the SetSkillAutoCast command).
//
// When each fires:
//   * Choreographed Volleys - the archer is shooting at something;
//   * War Horn              - the rider is closing on a target;
//   * Full Gallop (sprint)  - a plain move with a long way to go, no target
//                             and no enemy in the rider's sight (the riders
//                             cannot attack while it lasts);
//   * Ranging Shot          - a planted engine of the faction is shooting.
// One unit casts for its group: a cast whose area already covers a unit this
// pass, or whose effect it already carries, is not repeated, and every unit a
// cast reaches shares its cooldown (AbilityCooldownUtil.Share).
//
// AI factions are left to AITacticsMicroSystem, which casts by difficulty
// tier (docs/Design/Game_AI.md § 2a); this system drives the players' units.
// Heroes have their own (HeroAutoCastSystem).
//
// A deterministic consequence of the tick on every lockstep peer: no command
// travels. Sim state only, in query order.

using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Abilities
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(AbilityLifecycleSystem))]
    public partial class UnitAutoCastSystem : SystemBase
    {
        /// <summary>Array dimension, not tuning: one entry per Faction value.</summary>
        private const int MaxFactions = 8;

        static UnitAutoCastSystemConfig _cfg;
        static UnitAutoCastSystemConfig Cfg
            => _cfg != null ? _cfg : (_cfg = TheWaningBorder.Core.Settings.ComponentConfig.Require<UnitAutoCastSystemConfig>());

        private SimCadence.Periodic _cadence;

        static readonly ComponentType[] QT_Casters =
        {
            ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<UnitAbilities>(),
            ComponentType.ReadOnly<AbilityCooldowns>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<Health>(), ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<Target>(), ComponentType.Exclude<HeroLevel>(),
        };
        static CachedEntityQuery QC_Casters;

        static readonly ComponentType[] QT_Units =
        {
            ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<Health>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<FactionTag>(),
        };
        static CachedEntityQuery QC_Units;

        static readonly ComponentType[] QT_Engines =
        {
            ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<UnitTypeId>(),
            ComponentType.ReadOnly<FactionTag>(), ComponentType.ReadOnly<Target>(),
            ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_Engines;

        /// <summary>Casts made this pass: faction, skill, where, how far.</summary>
        private readonly List<(int F, UnitSkillId Id, float2 P, float R)> _cast
            = new List<(int, UnitSkillId, float2, float)>(16);

        /// <summary>Per faction, this pass: 0 unknown, 1 a player's, 2 an AI's.</summary>
        private readonly byte[] _driver = new byte[MaxFactions];

        protected override void OnUpdate()
        {
            if (!_cadence.Due(SystemAPI.Time.DeltaTime, Cfg.interval)) return;
            var em = EntityManager;
            for (int f = 0; f < MaxFactions; f++) _driver[f] = 0;
            _cast.Clear();

            TickCards(em);
            TickRangingShot(em);
        }

        /// <summary>True for a faction this system casts for: not an AI's.</summary>
        private bool Drives(EntityManager em, Faction faction)
        {
            int f = (int)faction;
            if (f < 0 || f >= MaxFactions) return false;
            if (_driver[f] == 0)
                _driver[f] = (byte)(TheWaningBorder.AI.AITactics.TryGetSkill(em, faction, out _) ? 2 : 1);
            return _driver[f] == 1;
        }

        private void TickCards(EntityManager em)
        {
            var q = QC_Casters.Get(em, QT_Casters);
            if (q.IsEmpty) return;
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var abil = q.ToComponentDataArray<UnitAbilities>(Allocator.Temp);
            using var cds = q.ToComponentDataArray<AbilityCooldowns>(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var tgts = q.ToComponentDataArray<Target>(Allocator.Temp);
            float gallopMin = Cfg.gallopMinDistance;

            for (int i = 0; i < ents.Length; i++)
            {
                if (hps[i].Value <= 0) continue;
                var ua = abil[i];
                // The cheap test first: a ready slot holding one of the cards.
                int slot = -1;
                UnitSkillId id = default;
                for (int s = 0; s < UnitAbilities.Count; s++)
                {
                    if (cds[i].Get(s) > 0f) continue;
                    if (!UnitSkills.TrySkillOfCard(ua.Get(s), out var sid)) continue;
                    var e0 = ents[i];
                    if (!UnitSkills.IsOn(em, e0, sid)) continue;
                    if (!Wants(em, e0, sid, tgts[i].Value, xfs[i].Position, gallopMin)) continue;
                    slot = s; id = sid;
                    break;
                }
                if (slot < 0) continue;

                var e = ents[i];
                var faction = facs[i].Value;
                if (!Drives(em, faction)) continue;
                if (TransientState.Active<DeathAnimationState>(em, e)) continue;
                if (em.HasComponent<TheWaningBorder.Entities.Launched>(e)) continue;
                if (TransientState.Active<AbilityCastState>(em, e) || TransientState.Active<AbilityActivated>(em, e)) continue;
                if (TransientState.Active<SectDisordered>(em, e)) continue;
                if (em.HasComponent<NotControllableTag>(e)) continue;

                var card = AbilityCatalog.Get(ua.Get(slot));
                if (card == null || !AbilityQuery.IsUnlocked(em, e, card)) continue;
                float2 p = xfs[i].Position.xz;
                if (Covered((int)faction, id, p)) continue;
                // The sprint disarms the riders: never with an enemy in sight.
                if (id == UnitSkillId.FullGallop && HostileInSight(em, e, faction, p)) continue;

                CommandRouter.StampAbilityAim(em, e, null);
                TransientState.Set(em, e, new AbilityActivated { Target = Entity.Null, Slot = slot });
                _cast.Add(((int)faction, id, p, card.Radius));
            }
        }

        /// <summary>Is this the moment for the skill, as far as the caster
        /// alone can tell?</summary>
        private static bool Wants(EntityManager em, Entity e, UnitSkillId id, Entity target, float3 pos, float gallopMin)
        {
            switch (id)
            {
                case UnitSkillId.ChoreographedVolleys:
                    return target != Entity.Null && !TransientState.Active<VolleyBuff>(em, e);
                case UnitSkillId.WarHorn:
                    return target != Entity.Null && !TransientState.Active<NextChargePct>(em, e);
                case UnitSkillId.FullGallop:
                {
                    // The sprint disarms: only on a plain move, far to go.
                    if (target != Entity.Null) return false;
                    if (TransientState.Active<TempDisarm>(em, e)) return false;
                    if (TransientState.Active<AttackMoveCommand>(em, e)) return false;
                    if (!em.HasComponent<DesiredDestination>(e)) return false;
                    var dd = em.GetComponentData<DesiredDestination>(e);
                    return dd.Has != 0 && math.distancesq(dd.Position.xz, pos.xz) >= gallopMin * gallopMin;
                }
            }
            return false;
        }

        /// <summary>Is a living hostile unit inside the unit's line of sight?</summary>
        private static bool HostileInSight(EntityManager em, Entity e, Faction faction, float2 p)
        {
            if (!em.HasComponent<LineOfSight>(e)) return false;
            float los = em.GetComponentData<LineOfSight>(e).Radius;
            float los2 = los * los;
            var q = QC_Units.Get(em, QT_Units);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            for (int i = 0; i < xfs.Length; i++)
            {
                if (hps[i].Value <= 0 || !Alliances.AreHostile(faction, facs[i].Value)) continue;
                if (math.distancesq(xfs[i].Position.xz, p) <= los2) return true;
            }
            return false;
        }

        /// <summary>An earlier cast of this pass already reaches this spot.</summary>
        private bool Covered(int faction, UnitSkillId id, float2 p)
        {
            for (int i = 0; i < _cast.Count; i++)
            {
                var c = _cast[i];
                if (c.F == faction && c.Id == id && math.distancesq(c.P, p) <= c.R * c.R) return true;
            }
            return false;
        }

        /// <summary>Ranging Shot is the faction's: it fires when one of its
        /// planted engines, with the skill on, is shooting.</summary>
        private void TickRangingShot(EntityManager em)
        {
            var research = FactionResearchState.Instance;
            if (research == null) return;
            EntityQuery q = default;
            bool queried = false;
            for (int f = 0; f < MaxFactions; f++)
            {
                var faction = (Faction)f;
                if (!research.HasResearched(faction, "RangingShot")) continue;
                if (AlanthorActiveHelper.RangingShotCooldownRemaining(faction) > 0f) continue;
                if (!Drives(em, faction)) continue;
                if (!queried) { q = QC_Engines.Get(em, QT_Engines); queried = true; }

                using var ents = q.ToEntityArray(Allocator.Temp);
                using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
                using var tgts = q.ToComponentDataArray<Target>(Allocator.Temp);
                using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
                bool fire = false;
                for (int i = 0; i < ents.Length && !fire; i++)
                {
                    if (facs[i].Value != faction || tgts[i].Value == Entity.Null || hps[i].Value <= 0) continue;
                    var e = ents[i];
                    if (!AlanthorActiveHelper.IsSiege(em.GetComponentData<UnitTypeId>(e).Value.ToString())) continue;
                    if (!UnitSkills.IsOn(em, e, UnitSkillId.RangingShot)) continue;
                    if (em.HasComponent<SiegeScreens>(e) && em.GetComponentData<SiegeScreens>(e).Ready == 0) continue;
                    fire = true;
                }
                if (fire) AlanthorActiveHelper.TriggerRangingShot(em, faction, dryRun: false, automatic: true);
            }
        }
    }
}
