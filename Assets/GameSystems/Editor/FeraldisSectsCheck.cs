// FeraldisSectsCheck.cs
// The rules of the four Feraldis sects (docs/Design/Sects.md § 6), measured in a
// running match: FeraldisPlayProbe's order "sects <step>". The steps go in the
// order of the cases; "a", "b" and "c" need a second of play between them.

using System.Text;
using TheWaningBorder.Combat;
using TheWaningBorder.Economy;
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
                // ── the powers; h to q each stand alone, in any order ──
                case "h":   // War
                {
                    Here(em, me);
                    _hero = Unit(em, GreatUnits.Berserker, 0, 0, me); _wound1 = Unit(em, GreatUnits.Berserker, 3, 0, me); _wound2 = Unit(em, "Sect_Warbreaker", 0, 4, me);
                    _own = Unit(em, FeraldisThralls.Ids[0], 2, 3, me);
                    foreach (var e in new[] { _hero, _wound1, _wound2 }) SetHp(em, e, Max(em, e) / 4);
                    foreach (var e in new[] { _hero, _wound1 })
                    {
                        var g = em.GetComponentData<GreatUnit>(e); g.Home = FeraldisPlayProbe.Capital(em); em.SetComponentData(e, g);
                        var glow = em.GetComponentData<BoundGlow>(e); glow.Value = 60f; em.SetComponentData(e, glow);
                    }
                    s.Append($"before {Hp(em, _hero)} {Hp(em, _wound1)} of {Max(em, _hero)}, Warbreaker {Hp(em, _wound2)} of {Max(em, _wound2)}, Glow {Glow(em)}; ");
                    Cast(em, me, SectConfig.War, 2, 3, P(0, 0)); Cast(em, me, SectConfig.War, 1, 3, P(0, 0));
                    return s.ToString();
                }
                case "i":
                    return $"Levy III with one Thrall: {Hp(em, _hero)} {Hp(em, _wound1)}, Warbreaker {Hp(em, _wound2)}, the Thrall {Hp(em, _own)}; Bloodfury: spared {TransientState.Active<GlowSpared>(em, _hero)}, blow of 100 {Blow(em, _wound2, _wound2)}, armour {CombatDamageHelper.GetSpellBuffArmorBonus(em, _wound2)}, Glow {Glow(em)}";
                case "j":   // Ash
                {
                    Here(em, me); _at += new float3(0, 0, 45);
                    _hot = Unit(em, "Spearman", 0, 0, foe); _own = Unit(em, "Sect_Warbreaker", -9, 0, me); Hold(em, _own, 30f); _cold = Unit(em, "Spearman", 40, 0, foe);
                    Hold(em, _hot, 30f);
                    SetHp(em, _own, 200);
                    Cast(em, me, SectConfig.Ash, 1, 3, P(0, 0)); Cast(em, me, SectConfig.Ash, 2, 2, P(0, 0)); Cast(em, me, SectConfig.Ash, 3, 2, P(0, 0));
                    return "cast";
                }
                case "k":
                {
                    int lost = 0, siege = 0, open = 0;
                    for (int i = 0; i < 1000; i++)
                    {
                        if (FeraldisSects.LostInSmoke(em, _hot, _own, DamageType.Ranged, i * .1)) lost++;
                        if (FeraldisSects.LostInSmoke(em, _hot, _own, DamageType.Siege, i * .1)) siege++;
                        if (FeraldisSects.LostInSmoke(em, _cold, _own, DamageType.Ranged, i * .1)) open++;
                    }
                    return $"of 1000 shots into the smoke {lost} miss, siege {siege}, outside {open}; in the fire: enemy {Hp(em, _hot)} of {Max(em, _hot)}, mine {Hp(em, _own)} from 200, fire share {DamageOverTime.IncomingScale(em, _own, true)}";
                }
                case "l":   // Ruin
                {
                    Here(em, me);
                    _hut = Building(em, "Barracks", 0, 0, foe); _hut2 = Building(em, "Hut", 14, 0, foe); _far = Building(em, "Hut", 60, 0, foe);
                    _null = Unit(em, "Sect_Warbreaker", -20, 0, me);
                    s.Append($"armour {CombatDamageHelper.BaseDefense(em, _hut, DamageType.Melee)}, siege of 100 {Siege(em, _null, _hut)}, threshold {SectActivePowerHelper.SeizureThreshold(em, me)}; ");
                    Cast(em, me, SectConfig.Ruin, 1, 3, P(0, 0));
                    SetHp(em, _hut2, Max(em, _hut2) / 5);
                    foreach (var b in new[] { _hut, _hut2, FeraldisPlayProbe.Capital(em) })
                    {
                        bool ok = SectActivePowerHelper.CheckTarget(em, me, SectActivePowerKind.Seizure, TheWaningBorder.Abilities.CastTargetKind.EnemyBuilding, b, out var why);
                        s.Append($"seize {(ok ? "yes" : why.ToString())}; ");
                    }
                    CastOn(em, me, SectConfig.Ruin, 3, 1, _hut2);
                    return s.ToString();
                }
                case "m":
                {
                    s.Append($"armour {CombatDamageHelper.BaseDefense(em, _hut, DamageType.Melee)}, siege of 100 {Siege(em, _null, _hut)}; old Hut there {em.Exists(_hut2)}; ");
                    foreach (var e in FeraldisPlayProbe.All(em, typeof(SeizedBuilding), typeof(FactionTag)))
                    {
                        var z = em.GetComponentData<SeizedBuilding>(e);
                        s.Append($"seized {BuildingIds.Of(e, em)} by {em.GetComponentData<FactionTag>(e).Value}, {Hp(em, e)}/{Max(em, e)}, {z.TimeLeft:0} s, foreign {z.Foreign}, worth {z.Supplies} {z.Iron} {z.Veilstone}, network id {em.HasComponent<TheWaningBorder.Core.Multiplayer.NetworkedEntity>(e)}; ");
                    }
                    return s.ToString();
                }
                case "hurry":
                    foreach (var e in FeraldisPlayProbe.All(em, typeof(SeizedBuilding)))
                    { var z = em.GetComponentData<SeizedBuilding>(e); z.TimeLeft = 1f; em.SetComponentData(e, z); }
                    return "1 s left";
                case "q":   // arrows at two Huts, one of them sundered
                {
                    Here(em, me);
                    _hut = Building(em, "Hut", 0, 60, foe); _hut2 = Building(em, "Hut", 60, 60, foe);
                    for (int i = 0; i < 6; i++) foreach (float x in new[] { 0f, 60f })
                    {
                        var archer = Unit(em, "Alanthor_Archer", x + i, 48, me);
                        TheWaningBorder.Core.Commands.Types.AttackCommandHelper.Execute(em, archer, x == 0f ? _hut : _hut2);
                    }
                    return $"{Hp(em, _hut)} {Hp(em, _hut2)}";
                }
                case "s": CastOn(em, me, SectConfig.Ruin, 1, 1, _hut); return $"{Hp(em, _hut)} {Hp(em, _hut2)}, then Sunder on the first";
                case "r": return $"sundered Hut {Hp(em, _hut)}, the other {Hp(em, _hut2)}, sundered {TransientState.Active<Sundered>(em, _hut)}";
                case "n":   // Wrath
                {
                    Here(em, me);
                    _own = Unit(em, "Sect_Warbreaker", 0, 0, me); _wound1 = Unit(em, "Sect_Warbreaker", 3, 0, me); _hot = Unit(em, "Spearman", 6, 0, foe); _cold = Unit(em, "Spearman", 20, 0, foe);
                    Hold(em, _own, 30f); Hold(em, _wound1, 30f); Hold(em, _hot, 30f); Hold(em, _cold, 30f);
                    Cast(em, me, SectConfig.Wrath, 1, 1, P(0, 0));
                    _t1 = Unit(em, "Spearman", 0, 22, foe); _t2 = Unit(em, "Spearman", 5, 22, foe); _t3 = Unit(em, "Spearman", 0, 27, foe); _t4 = Unit(em, "Spearman", 0, 50, foe);
                    foreach (var t in new[] { _t1, _t2, _t3, _t4 }) Hold(em, t, 30f);
                    Cast(em, me, SectConfig.Wrath, 3, 2, P(1, 23));
                    return "cast";
                }
                case "o":
                    SpellDamage.Apply(em, _own, 9999, DamageType.True, foe);
                    SetHp(em, _t1, Hp(em, _t1) - 100);
                    return $"9999 on my own leaves {Hp(em, _own)}; 100 taken from one of three chained";
                case "p":
                    s.Append($"mine {Hp(em, _own)}, beside {Hp(em, _wound1)}, enemy {Hp(em, _hot)} far {Hp(em, _cold)}; chained lost {5000 - Hp(em, _t1)} {5000 - Hp(em, _t2)} {5000 - Hp(em, _t3)} outside {5000 - Hp(em, _t4)}, still chained {TransientState.Active<Chained>(em, _t1)}");
                    if (em.Exists(_t2) && TransientState.Active<Chained>(em, _t2)) SetHp(em, _t2, Hp(em, _t2) - 1000);
                    return s.ToString();
                // The wards: "wa", a breath of play, "wb", then "wc", a few seconds, "wd"
                case "wa":
                {
                    Here(em, me);
                    _own = Unit(em, "Sect_Warbreaker", 0, 0, me); _wound1 = Unit(em, "Sect_Warbreaker", 60, 0, me); _hot = Unit(em, "Worker", 0, 34, foe); _cold = Unit(em, "Worker", 60, 34, foe);      // unarmed: a Spearman breaks the wards first
                    foreach (var u in new[] { _hot, _cold }) em.SetComponentData(u, new Health { Value = 5000, Max = 5000 });
                    foreach (var u in new[] { _own, _wound1, _hot, _cold }) Hold(em, u, 40f);
                    foreach (float x in new[] { -3f, 3f }) { Ward(em, SectWardKind.Drum, x, 5, me); Ward(em, SectWardKind.Ember, x, 38, me); }
                    _hut = Building(em, "Hut", 0, 70, foe); _hut2 = Building(em, "Hut", 60, 70, foe);
                    SetHp(em, _hut, 100); SetHp(em, _hut2, 100);
                    Ward(em, SectWardKind.Rust, 0, 78, me); Ward(em, SectWardKind.Repair, 3, 62, foe); Ward(em, SectWardKind.Repair, 63, 62, foe);
                    return $"two drums and two embers; huts {Hp(em, _hut)} {Hp(em, _hut2)}, barred {FeraldisWards.RepairBarred(em, _hut)} {FeraldisWards.RepairBarred(em, _hut2)}";
                }
                case "wb":
                    return $"drum: in {CombatDamageHelper.GetHasteCooldownMult(em, _own):0.000} out {CombatDamageHelper.GetHasteCooldownMult(em, _wound1):0.000} enemy {CombatDamageHelper.GetHasteCooldownMult(em, _hot):0.000}; ember took {5000 - Hp(em, _hot)} outside {5000 - Hp(em, _cold)}; huts {Hp(em, _hut)} {Hp(em, _hut2)}";
                case "wc":
                {
                    Ward(em, SectWardKind.Grudge, 0, -40, me); Ward(em, SectWardKind.Grudge, 5, -40, me);
                    _t1 = Unit(em, "Sect_Warbreaker", 0, -34, me); _t2 = Unit(em, "Spearman", 1.2f, -34, foe); _t3 = Unit(em, "Sect_Warbreaker", 60, -34, me); _t4 = Unit(em, "Spearman", 61.2f, -34, foe);
                    foreach (var u in new[] { _t1, _t3 }) { SetHp(em, u, 1); Hold(em, u, 40f); }
                    TheWaningBorder.Core.Commands.Types.AttackCommandHelper.Execute(em, _t2, _t1); TheWaningBorder.Core.Commands.Types.AttackCommandHelper.Execute(em, _t4, _t3);
                    _war = Unit(em, "Sect_Warbreaker", 8, -44, me); _null = Unit(em, "Spearman", 9.5f, -44, foe); Hold(em, _null, 40f); Hold(em, _war, 40f);
                    TransientState.Set(em, _war, new LastAttackerEntity { Value = _null });
                    SpellDamage.Apply(em, _war, 99999, DamageType.True, foe);
                    return "a blow in the circle, a blow outside, a power in the circle";
                }
                case "wl":   // orders as the player gives them: a Litharch for each sect plants its ward, Slaves mend a Hut beside an enemy Rust Ward and one that is free; "wm" six seconds later
                {
                    Here(em, me);
                    string[] sects = { SectConfig.War, SectConfig.Ash, SectConfig.Ruin, SectConfig.Wrath };
                    for (int i = 0; i < 4; i++)
                    {
                        if (!SectQuery.IsAdopted(em, me, sects[i])) SectAdoption.ApplyAdoption(em, me, sects[i]);
                        // on my own ground, beside home: elsewhere a ward is refused
                        var at = em.GetComponentData<LocalTransform>(FeraldisPlayProbe.Capital(em)).Position + new float3(-9 + i * 6, 0, -30);
                        var l = UnitFactory.Create(em, "Litharch", TerrainUtility.SnapToTerrain(at), me); at = TerrainUtility.SnapToTerrain(at - new float3(0, 0, 4)); SectWards.TryKindOf(sects[i], out var kind);
                        s.Append($"{sects[i]} serves {LitharchServiceRules.Serve(em, l, sects[i])}, ordered {TheWaningBorder.Core.Commands.CommandRouter.IssueUnitAbility(em, l, Entity.Null, at, slot: SlotOf(em, l, kind))}, refused {SectWards.SiteRefusal(em, kind, l, TheWaningBorder.Abilities.AbilityCatalog.Get(SectWards.CardName(kind)), SectWards.SiteFor(kind, at)) ?? "no"}; ");
                    }
                    _hut = Building(em, "Hut", 0, 40, me); _hut2 = Building(em, "Hut", 60, 40, me); SetHp(em, _hut, 100); SetHp(em, _hut2, 100);
                    Ward(em, SectWardKind.Rust, 0, 50, foe);
                    TheWaningBorder.Core.Commands.CommandRouter.IssueRepair(em, Unit(em, "Feraldis_Slave", 0, 36, me), _hut);
                    TheWaningBorder.Core.Commands.CommandRouter.IssueRepair(em, Unit(em, "Feraldis_Slave", 60, 36, me), _hut2);
                    return s.ToString();
                }
                case "wm":
                    foreach (var e in FeraldisPlayProbe.All(em, typeof(SectWard), typeof(FactionTag)))
                        s.Append((SectWardKind)em.GetComponentData<SectWard>(e).Kind + (em.GetComponentData<FactionTag>(e).Value == me ? " mine, " : " theirs, "));
                    return s.Append($"huts {Hp(em, _hut)} {Hp(em, _hut2)}").ToString();
                case "wv":   // the four in a row beside home, to be looked at: "cam War_WarDrum 14"
                {
                    var home = em.GetComponentData<LocalTransform>(FeraldisPlayProbe.Capital(em)).Position;
                    for (int i = 0; i < 4; i++) { var kind = (SectWardKind)((int)SectWardKind.Drum + i); SectWards.Create(em, kind, SectWards.SiteFor(kind, TerrainUtility.SnapToTerrain(home + new float3(-9 + i * 6, 0, -30))), me); }
                    return "ok";
                }
                case "wx":   // an enemy kills one of mine beside the Grudge Ward of "wv"; then the four are broken
                case "wy":
                    foreach (var e in FeraldisPlayProbe.All(em, typeof(SectWard), typeof(FactionTag)))
                    {
                        if (em.GetComponentData<FactionTag>(e).Value != me) continue;
                        if (step == "wy") { SetHp(em, e, 0); continue; }
                        if (em.GetComponentData<SectWard>(e).Kind != (byte)SectWardKind.Grudge) continue;
                        var at = em.GetComponentData<LocalTransform>(e).Position;
                        _t2 = UnitFactory.Create(em, "Spearman", TerrainUtility.SnapToTerrain(at + new float3(4, 0, 3)), foe); _t1 = UnitFactory.Create(em, "Sect_Warbreaker", TerrainUtility.SnapToTerrain(at + new float3(3, 0, 4)), me);
                        TransientState.Set(em, _t1, new LastAttackerEntity { Value = _t2 }); KilledBy(em, _t1, foe);
                    }
                    return "ok";
                case "wd":
                    return $"mine alive {Hp(em, _t1)} {Hp(em, _t3)} {Hp(em, _war)}; answered: in {5000 - Hp(em, _t2)}, outside {5000 - Hp(em, _t4)}, for a power {5000 - Hp(em, _null)}";
            }
            return "no step " + step;
        }

        static void Here(EntityManager em, Faction me)
        {
            var home = em.GetComponentData<LocalTransform>(FeraldisPlayProbe.Capital(em)).Position;
            _at = home + math.normalizesafe(-new float3(home.x, 0, home.z)) * 110f;
        }
        static int SlotOf(EntityManager em, Entity l, SectWardKind kind)
        {
            var has = em.GetComponentData<TheWaningBorder.Abilities.UnitAbilities>(l);
            for (int i = 0; i < TheWaningBorder.Abilities.UnitAbilities.Count; i++) if (has.Get(i) == TheWaningBorder.Abilities.AbilityCatalog.IndexOf(SectWards.CardName(kind))) return i;
            return -1;
        }
        static void Ward(EntityManager em, SectWardKind kind, float x, float z, Faction f) => SectWards.Create(em, kind, SectWards.SiteFor(kind, P(x, z)), f);
        static void Hold(EntityManager em, Entity e, float seconds) => TransientState.Set(em, e, new SpellDebuff { SpeedReduction = 1f, TimeRemaining = seconds });
        static float Glow(EntityManager em) => em.GetComponentData<BoundGlow>(_hero).Value;
        static int Siege(EntityManager em, Entity by, Entity at) => CombatDamageHelper.ScaleVsBuilding(em, by, at, 100, DamageType.Siege);
        static void Cast(EntityManager em, Faction me, string sect, int slot, int level, float3 at) => SectActivePowerHelper.FireUnchecked(em, me, sect, slot, level, at);
        static void CastOn(EntityManager em, Faction me, string sect, int slot, int level, Entity target)
        {
            var spec = SectLeverEffects.ActiveOf(sect, slot, level);
            var e = em.CreateEntity(typeof(PendingSectStrike));
            em.SetComponentData(e, new PendingSectStrike
            {
                Kind = (byte)spec.Kind, SectIndex = (byte)SectConfig.IndexOf(sect), Slot = (byte)slot, Level = (byte)level, Caster = me, Radius = spec.Radius,
                Magnitude = spec.Magnitude, Duration = spec.Duration, Secondary = spec.Secondary, DamageKind = spec.DamageType, Windup = .1f,
                TargetKind = (byte)spec.Target, Target = target,
            });
        }

        static string Rooted(EntityManager em, Entity e)
            => em.Exists(e) && TransientState.Active<SpellDebuff>(em, e) ? em.GetComponentData<SpellDebuff>(e).SpeedReduction + "" : "no";
    }
}
