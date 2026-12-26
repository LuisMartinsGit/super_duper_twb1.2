// BallistaBoltVisual.cs
// The ballista's LARGE ARROW (2026-09-29): one procedural mesh — an
// octagonal ash shaft, a four-faced iron head and three fletching fins — in
// place of the arrow template scaled up 2.5x. Built once per match by
// ProjectileVisualSystem for the pooled template of every BallistaBoltTag
// projectile (wall-mounted Emplaced Ballista, a Keep's Ballista emplacement,
// a Watch Tower's L3 bolt).
//
// Modelled along +Z with the head forward: ProjectileSystem orients every
// projectile along its velocity, so the bolt flies point-first.
//
// It is drawn as every other arrow is (Art_Direction.md § 6.9): its colours are
// in its corners, TWB/Units/Arrow thickens it from afar and runs a dark line
// round it, and it throws a streak on the ground in place of a shadow.

using System.Collections.Generic;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public static class BallistaBoltVisual
    {
        /// <summary>Metres; its material has to know it too (_Shaft, SkillArtAuthor).</summary>
        public const float ShaftRadius = 0.045f;

        private const float Length = 1.9f;      // tail to tip
        private const float HeadLength = 0.34f;
        private const float HeadRadius = 0.11f;
        private const float FinLength = 0.42f;
        private const float FinHeight = 0.13f;
        private const float FinHalf = 0.009f;   // half as thick as a fin is
        private const int ShaftSides = 8;

        private static readonly Color Wood = new Color(0.50f, 0.37f, 0.24f);
        private static readonly Color Iron = new Color(0.24f, 0.23f, 0.22f);
        private static readonly Color Steel = new Color(0.52f, 0.57f, 0.66f);
        private static readonly Color Fletch = new Color(0.88f, 0.84f, 0.77f);

        private sealed class Shape
        {
            public readonly List<Vector3> At = new List<Vector3>(), Normals = new List<Vector3>();
            public readonly List<Color> Colours = new List<Color>();
            public readonly List<int> Corners = new List<int>();

            /// <summary>A flat-shaded triangle, wound so its face normal points out.</summary>
            public void Tri(Color colour, Vector3 a, Vector3 b, Vector3 c)
            {
                var normal = Vector3.Cross(b - a, c - a).normalized;
                At.Add(a); At.Add(b); At.Add(c);
                for (int i = 0; i < 3; i++)
                {
                    Corners.Add(Corners.Count);
                    Normals.Add(normal);
                    Colours.Add(colour.linear);
                }
            }

            public void Quad(Color colour, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Tri(colour, a, b, c);
                Tri(colour, a, c, d);
            }
        }

        public static Mesh BuildMesh()
        {
            var s = new Shape();
            float tail = -Length * 0.5f;
            float shaftEnd = Length * 0.5f - HeadLength;
            float tip = Length * 0.5f;

            // ── Shaft: an octagonal prism, flat-shaded, capped at the tail ──
            for (int i = 0; i < ShaftSides; i++)
            {
                Vector3 p0 = Round(i) * ShaftRadius, p1 = Round(i + 1) * ShaftRadius;
                s.Quad(Wood,
                    p0 + Vector3.forward * tail, p1 + Vector3.forward * tail,
                    p1 + Vector3.forward * shaftEnd, p0 + Vector3.forward * shaftEnd);
                s.Tri(Wood, Vector3.forward * tail, p1 + Vector3.forward * tail, p0 + Vector3.forward * tail);
            }

            // ── Head: a four-faced pyramid with a socket collar ──
            var hc = Vector3.forward * shaftEnd;
            var apex = Vector3.forward * tip;
            var corners = new[]
            {
                hc + new Vector3( HeadRadius, 0f, 0f), hc + new Vector3(0f,  HeadRadius, 0f),
                hc + new Vector3(-HeadRadius, 0f, 0f), hc + new Vector3(0f, -HeadRadius, 0f),
            };
            for (int i = 0; i < 4; i++)
            {
                var c0 = corners[i];
                var c1 = corners[(i + 1) % 4];
                s.Tri(Steel, c0, c1, apex);  // the blade faces
                s.Tri(Iron, c1, c0, hc);     // the back of the head
            }
            // socket collar: a short iron band where head meets shaft
            float collar0 = shaftEnd - 0.08f;
            for (int i = 0; i < ShaftSides; i++)
            {
                Vector3 p0 = Round(i) * (ShaftRadius * 1.35f), p1 = Round(i + 1) * (ShaftRadius * 1.35f);
                s.Quad(Iron,
                    p0 + Vector3.forward * collar0, p1 + Vector3.forward * collar0,
                    p1 + Vector3.forward * shaftEnd, p0 + Vector3.forward * shaftEnd);
            }

            // ── Fletching: three fins at 120 degrees, both faces (a little apart:
            //    the dark line is the inside of the farther one) ──
            for (int k = 0; k < 3; k++)
            {
                float ang = Mathf.PI * 0.5f + k * Mathf.PI * 2f / 3f;
                var dir = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                var thick = new Vector3(-dir.y, dir.x, 0f) * FinHalf;
                var root0 = dir * ShaftRadius + Vector3.forward * (tail + 0.03f);
                var root1 = dir * ShaftRadius + Vector3.forward * (tail + 0.03f + FinLength);
                var outer0 = dir * (ShaftRadius + FinHeight) + Vector3.forward * (tail + 0.01f);
                var outer1 = dir * (ShaftRadius + FinHeight * 0.55f) + Vector3.forward * (tail + FinLength * 0.8f);
                s.Quad(Fletch, root0 + thick, root1 + thick, outer1 + thick, outer0 + thick);
                s.Quad(Fletch, root0 - thick, outer0 - thick, outer1 - thick, root1 - thick);
            }

            var mesh = new Mesh { name = "BallistaBoltMesh" };
            mesh.SetVertices(s.At);
            mesh.SetNormals(s.Normals);
            mesh.SetColors(s.Colours);
            mesh.SetTriangles(s.Corners, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 Round(int side)
        {
            float a = side * Mathf.PI * 2f / ShaftSides;
            return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
        }
    }
}
