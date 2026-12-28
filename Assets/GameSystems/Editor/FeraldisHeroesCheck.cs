// FeraldisHeroesCheck.cs
// The heroes of the four Feraldis sects (docs/Design/Sects.md § 6), measured in a
// running match: FeraldisPlayProbe's order "heroes <step>", some seconds of play
// between, and "clear" before the next hero, between a step and the one after it (w w2 w3, a a2 a3, r r2 r3, p p2 p3).

using System.Collections.Generic;
using System.Linq;
using System.Text;
using TheWaningBorder.Abilities;
using TheWaningBorder.Combat;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Influence;
using TheWaningBorder.Sects;
using TheWaningBorder.World.Terrain;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.EditorTools
{
    static class FeraldisHeroesCheck
    {
        const Faction Foe = Faction.Red;
        static Entity _h, _g, _g2, _a, _b, _c, _d;
        static readonly List<Entity> _many = new();
        static float3 _at;
        /// <summary>What the step before put on the map: gone when the next hero is tried.</summary>
        static readonly List<Entity> _made = new();
        static void Clear(EntityManager em) { foreach (var e in _made) if (em.Exists(e) && em.HasComponent<Health>(e)) SetHp(em, e, 0); _made.Clear(); _many.Clear(); }

        static float3 P(float x, float z) => TerrainUtility.SnapToTerrain(_at + new float3(x, 0, z));
        static Entity Unit(EntityManager em, string id, float x, float z, Faction f, bool hold = false)
        {
            var e = UnitFactory.Create(em, id, P(x, z), f); _made.Add(e);
            if (f == Foe) em.SetComponentData(e, new Health { Value = 5000, Max = 5000 });
            if (hold) TransientState.Set(em, e, new SpellDebuff { SpeedReduction = 1f, TimeRemaining = 120f });
            return e;
        }
        static Entity Building(EntityManager em, string id, float x, float z, Faction f)
        {
            var e = BuildingFactory.Create(em, id, P(x, z), f); _made.Add(e);
            if (em.HasComponent<UnderConstruction>(e)) em.RemoveComponent<UnderConstruction>(e);
            return e;
        }
        static int Hp(EntityManager em, Entity e) => em.Exists(e) ? em.GetComponentData<Health>(e).Value : -1;
        static void SetHp(EntityManager em, Entity e, int v) { var h = em.GetComponentData<Health>(e); h.Value = v; em.SetComponentData(e, h); }
        static void Level(EntityManager em, Entity e, int level)
        {
            int xp = 0; while (HeroProgressionConfig.LevelForXp(xp) < level) xp += 50;
            em.SetComponentData(e, new HeroExperience { Xp = xp }); em.SetComponentData(e, new HeroLevel { Value = (byte)level });
        }
        static int Blow(EntityManager em, Entity by, Entity at)
        {
            int before = Hp(em, at);
            var ecb = new EntityCommandBuffer(Unity.Collections.Allocator.Temp);
            int d = CombatDamageHelper.ApplyBonusDamageOnHit(em, ecb, by, at, 100);
            ecb.Playback(em); ecb.Dispose(); SetHp(em, at, before);
            return d;
        }
        static string Cool(EntityManager em, Entity e)
        {
            var c = em.GetComponentData<UnitAbilities>(e);
            return "cooldowns " + string.Join(" ", Enumerable.Range(0, 4).Select(i => $"{AbilityCatalog.Get(c.Get(i))?.Name}:{AbilityQuery.CooldownRemaining(em, e, i):0}"));
        }
        static bool Last(EntityManager em, Entity e, float3? aim = null) => CommandRouter.IssueUnitAbility(em, e, Entity.Null, aim, slot: 3);
        static int Count(EntityManager em, string id, Faction f) => FeraldisPlayProbe.All(em, typeof(UnitTypeId), typeof(FactionTag))
            .Count(e => em.GetComponentData<FactionTag>(e).Value == f && em.GetComponentData<UnitTypeId>(e).Value.ToString() == id && Hp(em, e) > 0);
        static float Far(EntityManager em, Entity e, Entity o) => math.distance(em.GetComponentData<LocalTransform>(e).Position.xz, em.GetComponentData<LocalTransform>(o).Position.xz);
        static float2 XZ(EntityManager em, Entity e) => em.GetComponentData<LocalTransform>(e).Position.xz - _at.xz;

        public static string Run(EntityManager em, string step, Faction me)
        {
            var home = em.GetComponentData<LocalTransform>(FeraldisPlayProbe.Capital(em)).Position;
            _at = home + math.normalizesafe(-new float3(home.x, 0, home.z)) * 110f;
            var s = new StringBuilder();
            switch (step)
            {
                case "clear": Clear(em); return "ok";
                case "w":
                    _h = Unit(em, "Sect_Drovemaster", 0, 0, me);
                    _a = Unit(em, "Feraldis_Spearman", 5, 0, me); _b = Unit(em, "Feraldis_Spearman", 60, 0, me); _c = Unit(em, "Spearman", 0, 20, Foe, true);
                    s.Append($"health {Hp(em, _h)}; Thrall's 100: near {Blow(em, _a, _c)} far {Blow(em, _b, _c)}");
                    for (int i = 0; i < 6; i++) _many.Add(Unit(em, "Feraldis_Spearman", -20, -8 + i, me));
                    _g = Unit(em, GreatUnits.Berserker, 6, -4, me); _g2 = Unit(em, GreatUnits.Berserker, 9, -4, me);
                    foreach (var g in new[] { _g, _g2 }) { var u = em.GetComponentData<GreatUnit>(g); u.Home = FeraldisPlayProbe.Capital(em); em.SetComponentData(g, u); }
                    Level(em, _h, 6);
                    return s.ToString();
                case "w2":
                    s.Append("called: " + string.Join(" ", _many.Select(e => $"{Far(em, e, _h):0}m x{(TransientState.Active<SpellBuff>(em, e) ? em.GetComponentData<SpellBuff>(e).SpeedMultiplier : 1f):0.0}")) + "; " + Cool(em, _h));
                    SetHp(em, _g, 0);
                    return s.ToString();
                case "w3":
                    s.Append($"giant {Hp(em, _g)}; {Cool(em, _h)}; second giant falls");
                    SetHp(em, _g2, 0);
                    return s.ToString();
                case "w4":
                    Level(em, _h, 10);
                    s.Append($"second giant {Hp(em, _g2)}; Slaves {Count(em, "Feraldis_Slave", me)} Warbreakers {Count(em, "Sect_Warbreaker", me)}; ordered {Last(em, _h)}");
                    return s.ToString();
                case "w5":
                    return $"Slaves {Count(em, "Feraldis_Slave", me)} Warbreakers {Count(em, "Sect_Warbreaker", me)} counted for the limit {SectHeroes.CountLiveOrQueued(em, me, "Sect_Warbreaker", 999)}, " +
                           $"seconds left {FeraldisPlayProbe.All(em, typeof(TemporarySummon)).Select(e => em.GetComponentData<TemporarySummon>(e).TimeToLive).DefaultIfEmpty(-1).Max():0}";

                case "a":
                    _h = Unit(em, "Sect_Cinderwife", 0, 0, me, true); Level(em, _h, 6);
                    _a = Unit(em, "Spearman", 9, 0, Foe, true); _b = Unit(em, "Spearman", 11, .5f, Foe, true); _c = Unit(em, "Spearman", 13, 0, Foe, true); _d = Unit(em, "Spearman", 0, 45, Foe, true);
                    var pool = P(-14, 0); _g = Unit(em, "Spearman", -14, 0, Foe, true);
                    for (int i = 0; i < 4; i++) { BloodMap.AddBlood(pool, 1f); BloodMap.AddBlood(P(-14, 50), 1f); }
                    return $"fire share: her {em.HasComponent<FireImmune>(_h)}, enemy near {DamageOverTime.IncomingScale(em, _a, true)} far {DamageOverTime.IncomingScale(em, _d, true)}";
                case "a2":
                case "a4":
                    s.Append(Cool(em, _h) + "; fires " + string.Join(" ", FeraldisPlayProbe.All(em, typeof(BurningGround)).Take(24).Select(e => { var f = em.GetComponentData<BurningGround>(e); var p = XZ(em, e); return $"({p.x:0},{p.y:0} r{f.Radius:0.0} {f.DPS:0})"; })));
                    s.Append($"; line {5000 - Hp(em, _a)} {5000 - Hp(em, _b)} {5000 - Hp(em, _c)}, in blood {5000 - Hp(em, _g)}, far {5000 - Hp(em, _d)}; hers {Hp(em, _h)}; blood far off {BloodMap.SampleWorld(P(-14, 50).x, P(-14, 50).z):0.00}");
                    return s.ToString();
                case "a3":
                    Level(em, _h, 10);
                    return $"far one {5000 - Hp(em, _d)}; ordered {Last(em, _h)}";

                case "r":
                    _h = Unit(em, "Sect_Wrecker", 0, 0, me, true);
                    _a = Building(em, "Barracks", 9, 0, Foe); _b = Building(em, "Barracks", 60, 0, Foe); _c = Building(em, "Hut", 60, 14, Foe); _d = Building(em, "TempleOfRidan", 70, -20, Foe);
                    foreach (var b in new[] { _a, _b }) if (em.HasComponent<Defense>(b)) em.SetComponentData(b, new Defense { Melee = 10 }); else em.AddComponentData(b, new Defense { Melee = 10 });
                    Level(em, _h, 6);
                    return $"armour near {CombatDamageHelper.BaseDefense(em, _a, DamageType.Melee)} far {CombatDamageHelper.BaseDefense(em, _b, DamageType.Melee)}";
                case "r2":
                    s.Append($"armour near {CombatDamageHelper.BaseDefense(em, _a, DamageType.Melee)} far {CombatDamageHelper.BaseDefense(em, _b, DamageType.Melee)}; stopped {TransientState.Active<StoodDown>(em, _a)} {TransientState.Active<StoodDown>(em, _b)}; {Cool(em, _h)}");
                    Level(em, _h, 10);
                    s.Append($"; before Barracks {Hp(em, _b)} Hut {Hp(em, _c)} Temple {Hp(em, _d)}, ordered {Last(em, _h, P(62, 0))}");
                    return s.ToString();
                case "r3":
                    return $"Barracks {Hp(em, _b)} Hut {Hp(em, _c)} Temple {Hp(em, _d)}, near one {Hp(em, _a)}";
                case "rw":   // after "wall": he stands at my own wall, which is made the enemy's
                {
                    var pieces = FeraldisPlayProbe.All(em, typeof(WallInstanceTag), typeof(FactionTag)).ToArray();
                    foreach (var w in pieces) { em.SetComponentData(w, new FactionTag { Value = Foe }); if (em.HasComponent<UnderConstruction>(w)) em.RemoveComponent<UnderConstruction>(w); SetHp(em, w, em.GetComponentData<Health>(w).Max); }
                    if (pieces.Length == 0) return "no wall";
                    var at = em.GetComponentData<LocalTransform>(pieces[pieces.Length / 2]).Position + new float3(0, 0, 4);
                    _h = UnitFactory.Create(em, "Sect_Wrecker", TerrainUtility.SnapToTerrain(at), me); TransientState.Set(em, _h, new SpellDebuff { SpeedReduction = 1f, TimeRemaining = 60f }); Level(em, _h, 6);
                    return pieces.Length + " pieces";
                }
                case "rw2":
                    return $"{FeraldisPlayProbe.All(em, typeof(WallInstanceTag), typeof(FactionTag)).Count(w => Hp(em, w) > 0)} pieces; {Cool(em, _h)}";

                case "p":
                    _h = Unit(em, "Sect_Penitent", 0, 0, me, true); _d = Unit(em, "Spearman", 0, 25, Foe, true);
                    s.Append($"100 at full health {Blow(em, _h, _d)}"); int max = Hp(em, _h); SetHp(em, _h, max / 2); s.Append($", at half {Blow(em, _h, _d)}"); SetHp(em, _h, max);
                    Level(em, _h, 6);
                    _g = Unit(em, GreatUnits.Berserker, -6, 0, me, true); { var u = em.GetComponentData<GreatUnit>(_g); u.Home = FeraldisPlayProbe.Capital(em); em.SetComponentData(_g, u); }
                    SetHp(em, _g, (int)(em.GetComponentData<Health>(_g).Max * .4f));
                    _many.Clear(); for (int i = 0; i < 5; i++) _many.Add(Unit(em, "Spearman", -7 + i, 2, Foe));
                    return s.ToString();
                case "p2":
                    s.Append($"Penitent {Hp(em, _h)}, giant {Hp(em, _g)}, taken on {TransientState.Active<TakenOn>(em, _g)}, pain {em.GetComponentData<PenitentPain>(_h).Total}, " +
                             $"owed {string.Join(" ", em.GetBuffer<AccountRow>(_h).ToNativeArray(Unity.Collections.Allocator.Temp).Select(r => r.Total))}, foes lost {string.Join(" ", _many.Select(e => 5000 - Hp(em, e)))}; {Cool(em, _h)}");
                    return s.ToString();
                case "pg":   // hurt enough for Give Back; "p2" a second later
                    SpellDamage.Apply(em, _h, 200, DamageType.True, Foe); return "Penitent hurt for 200, foes lost " + string.Join(" ", _many.Select(e => 5000 - Hp(em, e)));
                case "p3":
                    Level(em, _h, 10);
                    s.Append(Run(em, "p2", me)); s.Append($"; ordered {Last(em, _h)}");
                    return s.ToString();
            }
            return "no step " + step;
        }
    }
}
