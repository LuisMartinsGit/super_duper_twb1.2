// CurseDraws.cs
// Instanced draws for what stands in the curse (CurseGrowth, CurseSkin). Both
// know their pieces by the field's squares; drawn square by square that would be
// a draw for every mesh in every one of them, most with a handful of pieces.
// Here the pieces of one mesh are put together from square to square, along a
// curve that keeps neighbours together, until a draw is worth its cost: few
// draws, and each still in one part of the map, for the camera to leave out.

using System.Collections.Generic;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    internal sealed class CurseDraws
    {
        /// <summary>What one draw's constant buffer holds.</summary>
        public const int Most = 500;
        private const int Enough = 160;

        /// <summary>Pieces of one mesh, and the box they all stand in.</summary>
        public struct Pieces
        {
            public Mesh Mesh;
            public int Kind;
            public Matrix4x4[] At;
            public Bounds Bounds;

            public Pieces(Mesh mesh, int kind, Matrix4x4[] at)
            {
                Mesh = mesh;
                Kind = kind;
                At = at;
                // The shaders turn pieces and shrink them, about their own foot: a ball holds them all.
                var box = mesh.bounds;
                float reach = box.center.magnitude + box.extents.magnitude;
                Bounds = default;
                for (int i = 0; i < at.Length; i++)
                {
                    var ball = new Bounds(at[i].GetPosition(), Vector3.one * (2f * reach * Mathf.Max(at[i].lossyScale.x, at[i].lossyScale.y, at[i].lossyScale.z)));
                    if (i == 0) Bounds = ball; else Bounds.Encapsulate(ball);
                }
            }
        }

        private sealed class Open
        {
            public readonly List<Matrix4x4> At = new List<Matrix4x4>();
            public Bounds Bounds;
        }

        public readonly List<Pieces> All = new List<Pieces>();
        private readonly Dictionary<(Mesh, int), Open> _open = new Dictionary<(Mesh, int), Open>();

        public void Begin() => All.Clear();

        public void Add(in Pieces p)
        {
            if (!_open.TryGetValue((p.Mesh, p.Kind), out var open)) _open[(p.Mesh, p.Kind)] = open = new Open();
            if (open.At.Count + p.At.Length > Most) Close(p.Mesh, p.Kind, open);
            if (open.At.Count == 0) open.Bounds = p.Bounds; else open.Bounds.Encapsulate(p.Bounds);
            open.At.AddRange(p.At);
            if (open.At.Count >= Enough) Close(p.Mesh, p.Kind, open);
        }

        public void End()
        {
            foreach (var pair in _open) Close(pair.Key.Item1, pair.Key.Item2, pair.Value);
        }

        private void Close(Mesh mesh, int kind, Open open)
        {
            for (int i = 0; i < open.At.Count; i += Most)
                All.Add(new Pieces { Mesh = mesh, Kind = kind, At = open.At.GetRange(i, Mathf.Min(Most, open.At.Count - i)).ToArray(), Bounds = open.Bounds });
            open.At.Clear();
        }

        /// <summary>The numbers of a grid's squares, in an order that keeps neighbours together (a Z-curve).</summary>
        public static int[] Order(int countX, int countZ)
        {
            var squares = new int[countX * countZ];
            var keys = new int[squares.Length];
            for (int i = 0; i < squares.Length; i++)
            {
                squares[i] = i;
                for (int bit = 0; bit < 12; bit++)
                    keys[i] |= ((i % countX >> bit & 1) << (2 * bit)) | ((i / countX >> bit & 1) << (2 * bit + 1));
            }
            System.Array.Sort(keys, squares);
            return squares;
        }
    }
}
