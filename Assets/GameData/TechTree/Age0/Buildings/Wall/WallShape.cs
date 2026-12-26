// WallShape.cs
// THE SIZES OF THE WALL AT EACH LEVEL (docs/Design/Age_1_Alanthor.md § The
// stone wall): every level stands taller and deeper than the one before it.
// Level 1 is a thin wall, no deeper than a palisade; level 2 a wall with a
// gallery; level 3 a rampart with a wall-walk six metres up.
//
// The painted pieces are made to these numbers
// (tools/blender/painted_buildings/walls), and the ground they block, their
// pick boxes, what an attacker measures his reach to, the wall-walk and the
// height an engine stands at are all read from here, so that they cannot part.
// Wall GEOMETRY, like AlanthorWall.InstanceSpacing, not balance.
//
// Switches over constants, no tables: Burst jobs call these too.

using Unity.Mathematics;

namespace TheWaningBorder.Entities
{
    public static class WallShape
    {
        /// <summary>How deep the wall is at its foot, metres across.</summary>
        public static float Depth(byte level)
        {
            switch (level)
            {
                case WallTiers.Stone: return 1.7f;
                case WallTiers.Battlemented: return 3.5f;
                case WallTiers.Shielded: return 5.9f;
                default: return AlanthorWall.WallWidth;
            }
        }

        /// <summary>Its height, metres: the crown of the curtain.</summary>
        public static float Height(byte level)
        {
            switch (level)
            {
                case WallTiers.Stone: return 3.7f;
                case WallTiers.Battlemented: return 6.2f;
                case WallTiers.Shielded: return 8.6f;
                default: return AlanthorWall.WallHeight;
            }
        }

        /// <summary>Half the ground band a stretch of it closes: its foot and a
        /// step of room. Never under one and a half metres: a band three cells
        /// wide has no diagonal gap to slip through.</summary>
        public static float HalfClosed(byte level)
        {
            switch (level)
            {
                case WallTiers.Battlemented: return 2.25f;
                case WallTiers.Shielded: return 3.4f;
                default: return 1.5f;
            }
        }

        /// <summary>The radius of a hub's foot, metres.</summary>
        public static float HubRadius(byte level)
        {
            switch (level)
            {
                case WallTiers.Battlemented: return 2.6f;
                case WallTiers.Shielded: return 3.4f;
                default: return AlanthorWall.HubRadius;
            }
        }

        /// <summary>Half the ground a hub closes, metres.</summary>
        public static float HubHalfClosed(byte level)
        {
            switch (level)
            {
                case WallTiers.Battlemented: return 2.9f;
                case WallTiers.Shielded: return 3.7f;
                default: return 2.5f;
            }
        }

        /// <summary>Half the length of a gatehouse, metres, at the top of its
        /// slanted base and a little less: so far the curtain runs into it on
        /// either side.</summary>
        public static float GateHalf(byte level)
        {
            switch (level)
            {
                case WallTiers.Battlemented: return 4.28f;
                case WallTiers.Shielded: return 4.48f;
                default: return 4.22f;
            }
        }

        /// <summary>Where the engine of a mount stands, metres over the ground:
        /// the platform of its tower, above the wall on either side.</summary>
        public static float MountHeight(byte level) => level >= WallTiers.Shielded ? 9.3f : 6.6f;

        /// <summary>Where the shots of a tower or of a level 3 hub leave from: metres over the ground, and out from its middle
        /// towards the target. A tower shoots from the guns on its turret, a hub from the loopholes of its arrow storey.</summary>
        public static float2 Muzzle(byte level, bool hub)
        {
            if (hub) return new float2(10.3f, 1.75f);
            switch (level)
            {
                case WallTiers.Stone: return new float2(6f, 1.45f);
                case WallTiers.Battlemented: return new float2(8.6f, 1.7f);
                default: return new float2(12.2f, 1.6f);
            }
        }

        /// <summary>
        /// Lets everything that measures to a piece of wall know its size at
        /// this level: an attacker's reach, the selection ring. A BuildingSize
        /// is a box along the map's axes, so a stretch of wall gives the box
        /// round it as it lies. Hubs and gates included.
        /// </summary>
        public static void Fit(Unity.Entities.EntityManager em, Unity.Entities.Entity piece, byte level)
        {
            if (!em.HasComponent<BuildingSize>(piece)) return;
            if (em.HasComponent<WallHubTag>(piece))
            {
                float r = HubRadius(level);
                int side = (int)math.round(r * 2f);
                em.SetComponentData(piece, new BuildingSize { Width = side, Height = side });
                if (em.HasComponent<Radius>(piece)) em.SetComponentData(piece, new Radius { Value = r });
                return;
            }
            float along = em.HasComponent<WallGateSpan>(piece)
                ? em.GetComponentData<WallGateSpan>(piece).Metres : AlanthorWall.InstanceSpacing;
            float3 way = em.HasComponent<Unity.Transforms.LocalTransform>(piece)
                ? math.mul(em.GetComponentData<Unity.Transforms.LocalTransform>(piece).Rotation, new float3(0f, 0f, 1f))
                : new float3(0f, 0f, 1f);
            float2 f = math.normalizesafe(way.xz, new float2(0f, 1f));
            float deep = math.max(1f, math.round(Depth(level)));
            em.SetComponentData(piece, new BuildingSize
            {
                Width = math.max(1, (int)math.round(along * math.abs(f.x) + deep * math.abs(f.y))),
                Height = math.max(1, (int)math.round(along * math.abs(f.y) + deep * math.abs(f.x))),
            });
        }
    }
}
