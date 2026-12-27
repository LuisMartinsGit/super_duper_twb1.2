// FeraldisSectsCheck.cs
// The rules of the four Feraldis sects (docs/Design/Sects.md § 6), measured in a
// running match: FeraldisPlayProbe's order "sects <step>". The steps go in the
// order of the cases; "a", "b" and "c" need a second of play between them.

using System.Text;
using TheWaningBorder.Combat;
using TheWaningBorder.Entities;
using TheWaningBorder.Sects;
using TheWaningBorder.World.Terrain;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.EditorTools
{
    static class FeraldisSectsCheck
    {
        static Entity _muster, _pyre, _ruin, _altar, _hut, _hut2, _far, _war, _null, _caster, _t1, _t2, _t3, _t4, _hero, _hot, _cold, _own, _wound1, _wound2;
        static float3 _at;

        static float3 P(float x, float z) => TerrainUtility.SnapToTerrain(_at + new float3(x, 0, z));
        static Entity Unit(EntityManager em, string id, float x, float z, Faction f)
        {
            var e = UnitFactory.Create(em, id, P(x, z), f);
            if (f != Faction.Blue && id == "Spearman") em.SetComponentData(e, new Health { Value = 5000, Max = 5000 });
            return e;
        }
        static Entity Building(EntityManager em, string id, float x, float z, Faction f)
        {
            var e = BuildingFactory.Create(em, id, P(x, z), f);
            if (em.HasComponent<UnderConstruction>(e)) em.RemoveComponent<UnderConstruction>(e);
            return e;
        }
        static int Hp(EntityManager em, Entity e) => em.Exists(e) ? em.GetComponentData<Health>(e).Value : -1;
        static int Max(EntityManager em, Entity e) => em.GetComponentData<Health>(e).Max;
        static void SetHp(EntityManager em, Entity e, int v) { var h = em.GetComponentData<Health>(e); h.Value = v; em.SetComponentData(e, h); }
        static void KilledBy(EntityManager em, Entity e, Faction by)
        {
            TransientState.Set(em, e, new LastDamagedByFaction { Value = by });
            SetHp(em, e, 0);
        }
        static int Torch(EntityManager em, Entity by, Entity at) => CombatDamageHelper.ScaleVsBuilding(em, by, at, 10, DamageType.Melee);
        static int Blow(EntityManager em, Entity by, Entity at)
        {
            var ecb = new EntityCommandBuffer(Unity.Collections.Allocator.Temp);
            int d = CombatDamageHelper.ApplyBonusDamageOnHit(em, ecb, by, at, 100);
            ecb.Playback(em); ecb.Dispose();
            return d;
        }
        static string Lives(EntityManager em, Faction me)
            => $"{FeraldisSects.Lives(em, me, 10)} {FeraldisSects.Lives(em, me, 12)} {FeraldisSects.Lives(em, me, 15)} {FeraldisSects.Lives(em, me, 30)}";

        public static string Run(EntityManager em, string step, Faction me)
        {
            const Faction foe = Faction.Red;
            var s = new StringBuilder();
            switch (step)
            {
                case "a":   // before any of the four stands
                {
                    foreach (var e in FeraldisPlayProbe.All(em, typeof(HallTag), typeof(FactionTag)))
                        if (em.GetComponentData<FactionTag>(e).Value == me) { _at = em.GetComponentData<LocalTransform>(e).Position; _at += math.normalizesafe(-new float3(_at.x, 0, _at.z)) * 110f; }
                    _hut = Building(em, "Hut", 0, -60, foe); _hut2 = Building(em, "Hut", 4, -60, foe); _far = Building(em, "Hut", 30, -60, foe);
                    _war = Unit(em, "Sect_Warbreaker", -70, 0, me); _null = Unit(em, "Sect_Nullblade", -70, -30, me);
                    s.Append($"lives {Lives(em, me)} (10 12 15 30); torch on a hut: Warbreaker {Torch(em, _war, _hut)} Nullblade {Torch(em, _null, _hut)}; blow of 100 alone {Blow(em, _war, _hut)}");
                    _muster = Building(em, "Sect_MusterYard", -70, 40, me); _pyre = Building(em, "Sect_AshPyre", 0, 0, me);
                    _ruin = Building(em, "Sect_Ruinworks", -90, 40, me); _altar = Building(em, "Sect_ChainAltar", -110, 40, me);
                    for (int i = 0; i < 6; i++) Unit(em, "Sect_Warbreaker", -70 + i, 2, me);
                    _hot = Unit(em, "Spearman", 0, 10, foe); _cold = Unit(em, "Spearman", 0, 26, foe); _own = Unit(em, "Sect_Ashblade", -70, -36, me);
                    TransientState.Set(em, _hot, new SpellDebuff { SpeedReduction = 1f, TimeRemaining = 9f });
                    TransientState.Set(em, _cold, new SpellDebuff { SpeedReduction = 1f, TimeRemaining = 9f });
                    return s.ToString();
                }
                case "b":
                {
                    s.Append($"lives {Lives(em, me)} (8 10 12 24); torch: Warbreaker with 6 beside it {Torch(em, _war, _hut)} Nullblade {Torch(em, _null, _hut)}; ");
                    s.Append($"fire share own {DamageOverTime.IncomingScale(em, _own, true)} heat share {DamageOverTime.IncomingScale(em, _own, false)} enemy {DamageOverTime.IncomingScale(em, _hot, true)}; ");
                    s.Append($"heat: near {Hp(em, _hot)}/{Max(em, _hot)} far {Hp(em, _cold)}/{Max(em, _cold)}; ");
                    // Chaincaster: 100 on t1 goes on to the two nearest.
                    _caster = Unit(em, "Sect_Chaincaster", 60, 30, me);
                    _t1 = Unit(em, "Spearman", 70, 30, foe); _t2 = Unit(em, "Spearman", 72, 30, foe); _t3 = Unit(em, "Spearman", 70, 33, foe); _t4 = Unit(em, "Spearman", 70, 35, foe);
                    int hit = Blow(em, _caster, _t1);
                    s.Append($"chain of {hit}: beside {Max(em, _t2) - Hp(em, _t2)} {Max(em, _t3) - Hp(em, _t3)} third {Max(em, _t4) - Hp(em, _t4)}; ");
                    // Ashblade sets alight.
                    Blow(em, _own, _cold);
                    s.Append($"alight {em.HasComponent<AshBurn>(_cold)}; ");
                    // Three of mine fall to the enemy, one by my own hand.
                    for (int i = 0; i < 3; i++) KilledBy(em, Unit(em, "Spearman", -110 + i, 20, me), foe);
                    SetHp(em, Unit(em, "Spearman", -110, 24, me), 0);
                    return s.ToString();
                }
                case "c":
                {
                    var g = em.GetComponentData<AltarGrief>(_altar);
                    s.Append($"grief {g.Deaths} deaths, {g.Left:0.0} s left; blow of 100 {Blow(em, _null, _cold)}; burning {Max(em, _cold) - Hp(em, _cold)} lost; rooted {Rooted(em, _t1)} {Rooted(em, _t2)} {Rooted(em, _t3)} {Rooted(em, _t4)}, cooldown {em.GetComponentData<ChaincasterTrait>(_caster).Cooldown:0.0}; ");
                    TheWaningBorder.Economy.FactionResearchState.Instance.CompleteResearch(me, "Debris");
                    TheWaningBorder.Economy.FactionResearchState.Instance.CompleteResearch(me, "BloodDebt");
                    TheWaningBorder.Economy.FactionResearchState.Instance.CompleteResearch(me, "Everburning");
                    _hot = Unit(em, "Spearman", 0, -66, foe);
                    _wound1 = Unit(em, "Sect_Warbreaker", -100, 0, me); _wound2 = Unit(em, "Sect_Ashblade", -98, 0, me);
                    SetHp(em, _wound1, 200); SetHp(em, _wound2, 340);
                    s.Append($"before: hut2 {Hp(em, _hut2)}/{Max(em, _hut2)} far {Hp(em, _far)} spearman {Hp(em, _hot)}; wounded 200 340, (a Spearman of mine dies beside them)");
                    KilledBy(em, _hut, me);
                    KilledBy(em, Unit(em, "Spearman", -100, 2, me), foe);
                    return s.ToString();
                }
                case "d":
                    s.Append($"after: hut2 {Hp(em, _hut2)} far {Hp(em, _far)} spearman {Hp(em, _hot)}; wounded {Hp(em, _wound1)} {Hp(em, _wound2)}; ");
                    var fire = FeraldisSects.Feed(me, new BurningGround { DPS = 8, TimeRemaining = 10, Radius = 2 });
                    s.Append($"fire of 8 for 10 s: {fire.DPS} for {fire.TimeRemaining}; grief {em.GetComponentData<AltarGrief>(_altar).Deaths}");
                    return s.ToString();
                case "f":   // blood set alight, with the Pyre standing
                {
                    var at = P(-140, 0);
                    TheWaningBorder.Influence.BloodMap.AddBlood(at, 1f);
                    float wet = TheWaningBorder.Influence.BloodMap.SampleWorld(at.x, at.z);
                    var ecb = new EntityCommandBuffer(Unity.Collections.Allocator.Temp);
                    bool lit = FeraldisIgnition.TryIgnite(em, ecb, new IgnitesBlood { Radius = 3f, Duration = 5f, DamagePerSecond = 8f }, at, me);
                    ecb.Playback(em); ecb.Dispose();
                    float left = TheWaningBorder.Influence.BloodMap.SampleWorld(at.x, at.z);
                    bool near = FeraldisSects.BurningBloodNear(em, me, at, 2f), theirs = FeraldisSects.BurningBloodNear(em, foe, at, 2f);
                    float first = FeraldisSects.DrinkBurningBlood(em, me, at, 2f, .5f), second = FeraldisSects.DrinkBurningBlood(em, me, at, 2f, .5f);
                    return $"blood {wet} lit {lit}, left on the ground {left}; drinkable by me {near} by the enemy {theirs}; two drinks of half {first} {second}";
                }
                case "e": return $"grief {em.GetComponentData<AltarGrief>(_altar).Deaths}, {em.GetComponentData<AltarGrief>(_altar).Left:0.0} s";
            }
            return "no step " + step;
        }

        static string Rooted(EntityManager em, Entity e)
            => em.Exists(e) && TransientState.Active<SpellDebuff>(em, e) ? em.GetComponentData<SpellDebuff>(e).SpeedReduction + "" : "no";
    }
}
