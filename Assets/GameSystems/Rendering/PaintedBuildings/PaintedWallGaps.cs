// PaintedWallGaps.cs
// What makes way on a painted rampart (docs/Design/Art_Direction.md § 6.8). A hub
// of a level 3 wall is made with battlements, columns, doors and banners on all
// its eight sides, because nobody knows beforehand from where the walls will
// come; and a section with its parapets from end to end, because the hub at its
// end may be gone tomorrow. Those pieces have numbers (tools/blender/
// painted_buildings/walls/wkit.py), and the shader leaves out the ones whose bit
// is set (_Gaps in TWBPaintedBuilding.hlsl): on the hub what stands across a
// wall's walk, on the section what stands inside the hub.
//
// Presentation only: it reads the simulation and writes nothing.

using TheWaningBorder.Entities;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public static class PaintedWallGaps
    {
        /// <summary>Pieces of one kind round a hub: the number of the first, how many, where that one stands, and how near a wall may
        /// come to one, degrees.</summary>
        private readonly struct Ring
        {
            public readonly int First, Count;
            public readonly float At, Near;
            public Ring(int first, int count, float at, float near) { First = first; Count = count; At = at; Near = near; }
        }

        private static readonly Ring[] Hub =
        {
            new Ring(0, 16, 11.25f, 47f),       // half a side's parapet each
            new Ring(16, 8, 0f, 55f),           // battlements
            new Ring(24, 8, 22.5f, 45f),        // columns under the first roof
            new Ring(32, 4, 0f, 78f),           // the lift's doors on the ground
            new Ring(36, 4, 45f, 76f),          // banners
        };

        /// <summary>The numbers of a section count its places from one end to the other.</summary>
        private const int Places = 60;
        /// <summary>Metres round a hub's middle in which its own battlements stand, and no section's.</summary>
        private const float InHub = 1.75f;

        private static void Leave(ref uint4 bits, int number) => bits[number >> 4] |= 1u << (number & 15);
        private static Vector4 Numbers(uint4 bits) => new Vector4(bits.x, bits.y, bits.z, bits.w);

        /// <summary>What a hub leaves out for the walls that end at it. view: how it stands in the world.</summary>
        public static Vector4 OfHub(EntityManager em, Entity hub, Transform view)
        {
            if (!em.HasBuffer<WallHubLink>(hub) || !WallTiers.IsWalkable(WallTiers.Of(em, hub))) return Vector4.zero;
            var links = em.GetBuffer<WallHubLink>(hub, true);
            float2 at = em.GetComponentData<LocalTransform>(hub).Position.xz;
            var bits = new uint4();
            for (int i = 0; i < links.Length; i++)
            {
                var segment = links[i].Segment;
                if (!em.Exists(segment) || !em.HasComponent<WallConnection>(segment)) continue;
                float2 way = Arrives(em, segment, hub, at);
                if (math.lengthsq(way) < 0.01f) continue;
                // In the model's own space: x to its right, y to its back.
                Vector3 own = PaintedBuildingMesh.ToOwn(view.InverseTransformDirection(new Vector3(way.x, 0f, way.y)));
                float from = Mathf.Atan2(own.y, own.x) * Mathf.Rad2Deg;
                foreach (var ring in Hub)
                    for (int k = 0; k < ring.Count; k++)
                        if (Mathf.Abs(Mathf.DeltaAngle(from, ring.At + k * 360f / ring.Count)) < ring.Near) Leave(ref bits, ring.First + k);
            }
            return Numbers(bits);
        }

        /// <summary>From which side a stretch of wall comes to its hub: where it is a few metres away.</summary>
        private static float2 Arrives(EntityManager em, Entity segment, Entity hub, float2 at)
        {
            const float Away = 3f;
            var ends = em.GetComponentData<WallConnection>(segment);
            bool first = ends.HubA == hub;
            if (em.HasBuffer<WallCurvePoint>(segment))
            {
                var line = em.GetBuffer<WallCurvePoint>(segment, true);
                for (int i = 0; i < line.Length; i++)
                {
                    float2 way = line[first ? i : line.Length - 1 - i].Position.xz - at;
                    if (math.lengthsq(way) < Away * Away) continue;
                    // Between this point and the one before it lies the place three metres away.
                    if (i > 0)
                    {
                        float2 last = line[first ? i - 1 : line.Length - i].Position.xz - at;
                        float a = math.length(last), b = math.length(way);
                        if (b > a + 0.01f) way = math.lerp(last, way, math.saturate((Away - a) / (b - a)));
                    }
                    return way;
                }
            }
            return (first ? ends.PosB : ends.PosA).xz - at;
        }

        /// <summary>What a section leaves out that reaches from one place of the wall's line to another, metres, when its hubs' middles
        /// are at these places. No hub there: less than nothing, or beyond it.</summary>
        public static Vector4 OfSection(float from, float to, float hubA, float hubB)
        {
            var bits = new uint4();
            for (int i = 0; i < Places; i++)
            {
                float at = Mathf.Lerp(from, to, (i + 0.5f) / Places);
                if (Mathf.Abs(at - hubA) < InHub || Mathf.Abs(at - hubB) < InHub) Leave(ref bits, i);
            }
            return Numbers(bits);
        }

        /// <summary>A hub stands there whole, with its own battlements.</summary>
        public static bool Stands(EntityManager em, Entity hub)
            => hub != Entity.Null && em.Exists(hub) && !em.HasComponent<BuildingCollapseState>(hub) && !em.HasComponent<UnderConstruction>(hub);

        /// <summary>The bolt of a ballista: gone while the next one is laid on.</summary>
        public static readonly Vector4 Shot = new Vector4(1f, 0f, 0f, 0f);
    }
}
