// ScoutBalloon.cs
// A Runai Scout's balloon (docs/Design/Age_1_Runai.md § 6.7): it sees, and nothing else.
//
// Deliberately NOT a unit: no UnitTag, no PopulationCost, no orders. It is no army and
// no loss, and whoever walks over units passes it by. It does have health and flies
// (FlyingTag): whoever can hit a Sky Barge can shoot it down, units and buildings
// alike, but they turn to it last. What makes it one of two kinds is its heading:
//   sent     it flies straight on until it has left the map
//   hanging  it stays where the Scout left it until its time is up
//
// It dies like a unit, by DeathSystem (Health 0), also when it has only left the map:
// nothing else may destroy it, somebody may be aiming at it in the same tick.

using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Runai;
using TheWaningBorder.World.Terrain;

/// <summary>A scouting balloon of the Runai.</summary>
public struct ScoutBalloon : IComponentData
{
    /// <summary>Which way a sent one flies, a unit vector on the ground. Zero: it hangs.</summary>
    public float3 Heading;
    /// <summary>Seconds a hanging one has left.</summary>
    public float TimeLeft;
    /// <summary>Metres over the ground it floats: there it is drawn, and there shots
    /// go. Its place (LocalTransform) is the ground below it.</summary>
    public float Height;
    /// <summary>1 = it ended by itself (off the map, or its time was up) and was not
    /// shot down. For whoever draws its end.</summary>
    public byte Ended;

    public bool Hangs => Heading.x == 0f && Heading.z == 0f;
}

/// <summary>On every Runai Scout: its count to the next balloon it leaves behind. It
/// only runs once Scouting Balloons is researched.</summary>
public struct ScoutBalloonDrop : IComponentData
{
    public float Seconds;
    /// <summary>The one it left last.</summary>
    public Entity Last;
}

namespace TheWaningBorder.Entities
{
    public static class RunaiScoutBalloon
    {
        public const string Id = "Runai_ScoutBalloon";
        public const int PresentationID = 485;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator c, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit(Id);
            var cfg = ComponentConfig.Require<ScoutBalloonSystemConfig>();
            var e = c.CreateEntity();
            c.AddComponent(e, new PresentationId { Id = PresentationID });
            c.AddComponent(e, LocalTransform.FromPositionRotationScale(position, quaternion.identity, 1f));
            c.AddComponent(e, new FactionTag { Value = faction });
            c.AddComponent(e, new Health { Value = (int)def.hp, Max = (int)def.hp });
            c.AddComponent(e, new LineOfSight { Radius = def.lineOfSight });
            c.AddComponent(e, new Radius { Value = def.radius });
            c.AddComponent(e, new ArmorTypeData { Value = CombatTypeParse.Armor(def.armorType, ArmorType.InfantryLight) });
            c.AddComponent(e, UnitSpine.DefenseFrom(def));
            c.AddComponent<FlyingTag>(e);
            // One that hangs, until somebody gives it a heading.
            c.AddComponent(e, new ScoutBalloon { TimeLeft = cfg.hangSeconds, Height = cfg.floatMetres });
            return e;
        }

        /// <summary>The Scout's order (ability Send Balloon): one flies off towards the
        /// point it was aimed at, over everything, and on past it to the edge of the map.</summary>
        public static void Send(EntityManager em, Entity scout)
        {
            if (!em.HasComponent<AbilityAimPoint>(scout) || !em.HasComponent<LocalTransform>(scout)
                || !em.HasComponent<FactionTag>(scout)) return;
            var from = em.GetComponentData<LocalTransform>(scout);
            float3 way = em.GetComponentData<AbilityAimPoint>(scout).Position - from.Position;
            way.y = 0f;
            // Aimed at its own feet: the way it looks.
            if (math.lengthsq(way) < 0.01f) way = math.mul(from.Rotation, new float3(0f, 0f, 1f)) * new float3(1f, 0f, 1f);
            way = math.normalizesafe(way, new float3(0f, 0f, 1f));

            var e = UnitFactory.Create(em, Id, OnGround(from.Position), em.GetComponentData<FactionTag>(scout).Value);
            var b = em.GetComponentData<ScoutBalloon>(e);
            b.Heading = way;
            em.SetComponentData(e, b);
        }

        /// <summary>One that stays here until its time is up.</summary>
        public static Entity Leave(EntityManager em, float3 at, Faction faction)
            => UnitFactory.Create(em, Id, OnGround(at), faction);

        /// <summary>The ground at that spot (<see cref="ScoutBalloon.Height"/>).</summary>
        public static float3 OnGround(float3 p) => new float3(p.x, TerrainUtility.GetHeight(p.x, p.z), p.z);
    }
}
