// SectWards.cs
// EVERY HOUSE EMPOWERS ITS LITHARCHS WITH A WARD (docs/Design/Sects.md § The
// Litharch's ward, decision 125, 2026-11-29). A Litharch SERVES one sect, for
// life (LitharchService), and may then plant that sect's ward:
//
//   Renewal     Healing Ward      heals allied units around it (HealingWard.cs)
//   Antiquity   Celestar Lookout  each pulse, a chance to reveal every hostile
//                                 unit standing in a territory that borders
//                                 the one the lookout stands in
//   Prosperity  Bounty Ward       an allied unit that dies inside its circle
//                                 pays its owner back a share of its price
//   Fortitude   Repair Ward       slowly repairs allied buildings around it
//   War         War Drum          allied units in its circle attack faster
//   Ash         Ember Ward        enemy units in its circle lose health each pulse
//   Ruin        Rust Ward         enemy buildings in its circle cannot be repaired
//   Wrath       Grudge Ward       an enemy unit that kills one of yours in its
//                                 circle is hurt
//
// The Healing Ward keeps its own files (it came first); the others are
// made, placed and judged here, on the same rules: a one-cell building the
// Litharch places within the card's reach, finished at once, standing until
// destroyed, no territory gate, a cap per team and a least spacing per KIND
// (SectWardSystem.asset). Every stat is the ward's building SO's; the circle
// and the cooldown are its card's; what it does is SectWardSystem's, and for the
// four Feraldis sects FeraldisWards'.

using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Entities;
using Unity.Collections;
using Unity.Entities;
using TheWaningBorder.Economy;
using Unity.Mathematics;
using Unity.Transforms;

/// <summary>Which ward (the value of a card's DeploySectWard effect).</summary>
public enum SectWardKind : byte
{
    Healing = 0,
    Lookout = 1,
    Bounty = 2,
    Repair = 3,
    Drum = 4,
    Ember = 5,
    Rust = 6,
    Grudge = 7,
}

/// <summary>Marks every sect's ward but the Healing Ward, which carries
/// HealingWardTag.</summary>
public struct SectWard : IComponentData
{
    public byte Kind;      // SectWardKind
    public int Pulses;     // pulses so far (the lookout's dice)
}

namespace TheWaningBorder.Sects
{
    public static class SectWards
    {
        public const int Kinds = 8;

        // Indexed by SectWardKind.
        private static readonly string[] SectIds =
            { SectConfig.Renewal, SectConfig.Antiquity, SectConfig.Prosperity, SectConfig.Fortitude,
              SectConfig.War, SectConfig.Ash, SectConfig.Ruin, SectConfig.Wrath };
        private static readonly string[] BuildingIds =
            { HealingWard.Id, "Antiquity_CelestarLookout", "Prosperity_BountyWard", "Fortitude_RepairWard",
              "War_WarDrum", "Ash_EmberWard", "Ruin_RustWard", "Wrath_GrudgeWard" };
        private static readonly string[] CardNames =
            { HealingWard.CardName, "Celestar Lookout", "Bounty Ward", "Repair Ward",
              "War Drum", "Ember Ward", "Rust Ward", "Grudge Ward" };
        private static readonly int[] PresentationIds = { HealingWard.PresentationID, 594, 595, 597, 604, 605, 606, 607 };

        public static string SectOf(SectWardKind kind) => SectIds[(int)kind];
        public static string BuildingId(SectWardKind kind) => BuildingIds[(int)kind];
        public static string CardName(SectWardKind kind) => CardNames[(int)kind];

        /// <summary>The ward of a sect; false for a sect that has none.</summary>
        public static bool TryKindOf(string sectId, out SectWardKind kind)
        {
            for (int k = 0; k < Kinds; k++)
                if (SectIds[k] == sectId) { kind = (SectWardKind)k; return true; }
            kind = default;
            return false;
        }

        public static int2 SizeMeters(SectWardKind kind) => BuildingSizeConfig.GetSize(BuildingId(kind));

        /// <summary>Where a ward aimed at <paramref name="aim"/> stands.</summary>
        public static float3 SiteFor(SectWardKind kind, float3 aim) => AbilityBuildingSite.Snap(aim, SizeMeters(kind));

        static readonly ComponentType[] QT_Standing =
        {
            ComponentType.ReadOnly<SectWard>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<Health>(),
            ComponentType.ReadOnly<LocalTransform>(),
        };
        static TheWaningBorder.Core.CachedEntityQuery QC_Standing;

        /// <summary>The team's cap and spacing for this kind of ward.</summary>
        public static bool CanDeploy(EntityManager em, SectWardKind kind, Faction faction, float3 position, out string reason)
        {
            if (kind == SectWardKind.Healing) return HealingWard.CanDeploy(em, faction, position, out reason);
            reason = null;
            var cfg = TheWaningBorder.Buildings.SectWardSystemConfig.I;
            if (cfg == null) return true;
            float minD2 = cfg.minSpacingMetres * cfg.minSpacingMetres;
            var q = QC_Standing.Get(em, QT_Standing);
            using var wards = q.ToComponentDataArray<SectWard>(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            int standing = 0;
            string name = TheWaningBorder.Core.Localization.Loc.T(CardName(kind));
            for (int i = 0; i < facs.Length; i++)
            {
                if (wards[i].Kind != (byte)kind || hps[i].Value <= 0) continue;
                if (!Alliances.AreAllied(faction, facs[i].Value)) continue;
                standing++;
                float2 d = xfs[i].Position.xz - position.xz;
                if (minD2 > 0f && math.dot(d, d) < minD2)
                {
                    reason = string.Format(TheWaningBorder.Core.Localization.Loc.T(
                        "Too close to another {0} (keep {1} m apart)."), name, (int)cfg.minSpacingMetres);
                    return false;
                }
            }
            if (cfg.capPerTeam > 0 && standing >= cfg.capPerTeam)
            {
                reason = string.Format(TheWaningBorder.Core.Localization.Loc.T(
                    "Your team already has {0} of these standing ({1})."), cfg.capPerTeam, name);
                return false;
            }
            return true;
        }

        /// <summary>The one test of a ward's snapped site (null = it may stand
        /// here): the ghost, the AI and the executor all ask it. The caster
        /// must SERVE the ward's sect.</summary>
        public static string SiteRefusal(EntityManager em, SectWardKind kind, Entity caster,
            TheWaningBorder.Abilities.AbilityCard card, float3 site, float reachSlack = 0f)
        {
            if (!em.HasComponent<LocalTransform>(caster) || !em.HasComponent<FactionTag>(caster))
                return TheWaningBorder.Core.Localization.Loc.T("The caster is gone");
            if (LitharchServiceRules.ServedSect(em, caster) != SectOf(kind))
                return TheWaningBorder.Core.Localization.Loc.T("This Litharch does not serve that sect");
            if (kind == SectWardKind.Healing) return HealingWard.SiteRefusal(em, caster, card, site, reachSlack);

            float3 here = em.GetComponentData<LocalTransform>(caster).Position;
            if (card != null && card.Range > 0f && math.distance(here.xz, site.xz) > card.Range + reachSlack)
                return TheWaningBorder.Core.Localization.Loc.T("Out of the Litharch's reach");
            var faction = em.GetComponentData<FactionTag>(caster).Value;
            string why = AbilityBuildingSite.Refusal(em, faction, site, SizeMeters(kind), BuildingId(kind),
                AbilityBuildingSite.Ground.Buildable);
            if (why != null) return why;
            return CanDeploy(em, kind, faction, site, out why) ? null : why;
        }

        /// <summary>Raise the ward, finished. The Healing Ward goes to its own factory.</summary>
        public static Entity Create(EntityManager em, SectWardKind kind, float3 position, Faction faction)
        {
            if (kind == SectWardKind.Healing) return HealingWard.Create(em, position, faction);

            string id = BuildingId(kind);
            var def = TechCatalog.Building(id);
            int hp = (int)math.max(1f, def.hp);

            Entity e = em.CreateEntity();
            em.AddComponentData(e, new PresentationId { Id = PresentationIds[(int)kind] });
            em.AddComponentData(e, LocalTransform.FromPositionRotationScale(position, quaternion.identity, 1f));
            em.AddComponentData(e, new FactionTag { Value = faction });
            em.AddComponentData(e, new BuildingTag { IsBase = 0 });
            em.AddComponentData(e, new SectWard { Kind = (byte)kind });
            em.AddComponentData(e, new Health { Value = hp, Max = hp });
            em.AddComponentData(e, new Radius { Value = def.radius });
            var size = SizeMeters(kind);
            em.AddComponentData(e, new BuildingSize { Width = size.x, Height = size.y });
            em.AddComponentData(e, new LineOfSight { Radius = def.lineOfSight });
            em.AddComponentData(e, new ArmorTypeData
            {
                Value = CombatTypeParse.Armor(def.armorType, ArmorType.StructureHuman)
            });
            em.AddComponentData(e, new Defense
            {
                Melee = def.defense.melee,
                Ranged = def.defense.ranged,
                Siege = def.defense.siege,
                Magic = def.defense.magic,
            });
            // Conjured by a replicated cast: the id it draws is the same on
            // every peer (the Healing Ward's lesson).
            em.AddComponentData(e, new NetworkedEntity
            {
                NetworkId = NetworkIdGenerator.GetNextId(),
                SpawnTick = NetworkIdGenerator.CurrentTick
            });
            em.AddComponentData(e, new DisplayName
            {
                Value = TheWaningBorder.Core.DisplayNames.ForBuildingFixed(id)
            });
            TheWaningBorder.Core.SimSignals.Ward(e, TheWaningBorder.Core.SimWardEvent.Raised);
            return e;
        }
    }
}
