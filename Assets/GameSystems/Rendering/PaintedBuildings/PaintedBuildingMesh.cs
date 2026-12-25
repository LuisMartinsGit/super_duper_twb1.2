// PaintedBuildingMesh.cs
// Turns the columns of a painted building into a mesh for TWBPaintedBuilding.hlsl
// (docs/Design/Art_Direction.md § 6.8). Assemble may run on any thread; Make is
// for the main one.
//
// A corner: its place in metres as on every other building, the way it faces, its
// place on its picture, its piece, and how far it is from the four closest worn
// edges with the way out over each. A building that comes apart or goes up brings
// a few more numbers in streams of their own.
//
// THE BUILDING'S OWN SPACE (right, back, up) is the one the files are in; the
// prefabs look along +Z: x = -right, y = up, z = -back.

using UnityEngine;
using UnityEngine.Rendering;

namespace TheWaningBorder.Rendering
{
    public static unsafe class PaintedBuildingMesh
    {
        public enum Use { Standing, Falling, Cloth, Rising }

        /// <summary>A mesh before the graphics card has it.</summary>
        public sealed class Raw
        {
            public Use Use;
            public int Corners;
            public byte[] Main, More, Lies;
            public int[] Triangles;
            /// <summary>What it fills, in the building's own space.</summary>
            public Vector3 Low, High;
        }

        private const int MainStride = 48;

        /// <summary>Metres the bounds of a standing building reach beyond it: its machines turn, its cloth blows.</summary>
        public const float Room = 0.35f;

        /// <summary>The files count 16 m as 32767.</summary>
        public const float Metre = 16f / 32767f;

        public static Vector3 FromOwn(Vector3 v) => new Vector3(-v.x, v.z, -v.y);
        public static Vector3 ToOwn(Vector3 v) => new Vector3(-v.x, -v.z, v.y);

        public static Raw Assemble(PaintedBuildingFile file, string prefix, Use use)
        {
            int[] p = file.Whole(prefix + "p"), n = file.Whole(prefix + "n"), u = file.Whole(prefix + "u"), id = file.Whole(prefix + "id");
            int[] d = file.Whole(prefix + "d"), e = file.Whole(prefix + "e"), edges = file.Whole(prefix + "edges"), y = file.Whole(prefix + "y");
            int[] z = file.Whole(prefix + "z"), x = file.Whole(prefix + "x");
            int count = id.Length, open = file.Width(prefix + "y");
            var box = file.Numbers(prefix + "box");
            var raw = new Raw
            {
                Use = use,
                Corners = count,
                Main = new byte[count * MainStride],
                Triangles = file.Whole(prefix + "i"),
                Low = new Vector3(box[0], box[1], box[2]),
                High = new Vector3(box[3], box[4], box[5]),
            };

            // The files wind their triangles for a right-handed space.
            for (int i = 0; i + 2 < raw.Triangles.Length; i += 3) (raw.Triangles[i + 1], raw.Triangles[i + 2]) = (raw.Triangles[i + 2], raw.Triangles[i + 1]);

            fixed (byte* start = raw.Main)
                for (int i = 0; i < count; i++)
                {
                    byte* at = start + i * MainStride;
                    float* place = (float*)at;
                    place[0] = -p[i * 3] * Metre;
                    place[1] = p[i * 3 + 2] * Metre;
                    place[2] = -p[i * 3 + 1] * Metre;
                    sbyte* way = (sbyte*)(at + 12);
                    way[0] = (sbyte)-n[i * 3];
                    way[1] = (sbyte)n[i * 3 + 2];
                    way[2] = (sbyte)-n[i * 3 + 1];
                    short* tag = (short*)(at + 16);
                    tag[0] = (short)u[i * 2];
                    tag[1] = (short)u[i * 2 + 1];
                    tag[2] = (short)id[i];
                    tag[3] = (short)(use == Use.Standing ? y[i * open] | y[i * open + 1] << 8 : use == Use.Rising ? 0 : x[i]);
                    short* away = (short*)(at + 24);
                    for (int k = 0; k < 4; k++) away[k] = (short)d[i * 4 + k];
                    sbyte* edge = (sbyte*)(at + 32);
                    for (int k = 0; k < 16; k++) edge[k] = (sbyte)edges[e[i * 4 + (k >> 2)] * 4 + (k & 3)];
                }

            if (use == Use.Falling || use == Use.Cloth)
            {
                // open to the sky in the four states, soot in the three broken ones, the moving part: two in each number
                raw.More = new byte[count * 8];
                fixed (byte* start = raw.More)
                {
                    ushort* q = (ushort*)start;
                    for (int i = 0; i < count * 4; i++) q[i] = (ushort)(y[i] | z[i] << 8);
                }
            }
            else if (use == Use.Rising)
            {
                raw.More = new byte[count * 4];
                for (int i = 0; i < count; i++)
                    for (int k = 0; k < open && k < 4; k++) raw.More[i * 4 + k] = (byte)y[i * open + k];
            }
            if (use == Use.Cloth)
            {
                // how it lies after each stretch
                int[] a = file.Whole(prefix + "a"), b = file.Whole(prefix + "b"), c = file.Whole(prefix + "c");
                raw.Lies = new byte[count * 24];
                fixed (byte* start = raw.Lies)
                {
                    short* q = (short*)start;
                    for (int i = 0; i < count; i++)
                        for (int k = 0; k < 4; k++)
                        {
                            q[i * 12 + k] = (short)a[i * 4 + k];
                            q[i * 12 + 4 + k] = (short)b[i * 4 + k];
                            q[i * 12 + 8 + k] = (short)c[i * 4 + k];
                        }
                }
            }
            return raw;
        }

        /// <param name="raw">What Assemble made.</param>
        /// <param name="name">Its name.</param>
        /// <param name="reach">How far beyond the standing building its parts may get, metres.</param>
        /// <param name="readable">Keep a copy in main memory.</param>
        public static Mesh Make(Raw raw, string name, float reach, bool readable)
        {
            var main = new[]
            {
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.SNorm16, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.SNorm16, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.SNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.SNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord4, VertexAttributeFormat.SNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord5, VertexAttributeFormat.SNorm8, 4),
            };
            var all = new System.Collections.Generic.List<VertexAttributeDescriptor>(main);
            if (raw.Use == Use.Falling || raw.Use == Use.Cloth) all.Add(new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm16, 4, 1));
            if (raw.Use == Use.Rising) all.Add(new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4, 1));
            if (raw.Use == Use.Cloth)
            {
                all.Add(new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm16, 4, 2));
                all.Add(new VertexAttributeDescriptor(VertexAttribute.TexCoord6, VertexAttributeFormat.SNorm16, 4, 2));
                all.Add(new VertexAttributeDescriptor(VertexAttribute.TexCoord7, VertexAttributeFormat.SNorm16, 4, 2));
            }

            // Within a stream the numbers lie in the engine's order of attributes, and so does the list.
            all.Sort((a, b) => a.attribute.CompareTo(b.attribute));

            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
            var mesh = new Mesh { name = name };
            mesh.SetVertexBufferParams(raw.Corners, all.ToArray());
            mesh.SetVertexBufferData(raw.Main, 0, 0, raw.Main.Length, 0, quiet);
            if (raw.More != null) mesh.SetVertexBufferData(raw.More, 0, 0, raw.More.Length, 1, quiet);
            if (raw.Lies != null) mesh.SetVertexBufferData(raw.Lies, 0, 0, raw.Lies.Length, 2, quiet);
            if (raw.Corners <= ushort.MaxValue)
            {
                var small = new ushort[raw.Triangles.Length];
                for (int i = 0; i < small.Length; i++) small[i] = (ushort)raw.Triangles[i];
                mesh.SetIndexBufferParams(small.Length, IndexFormat.UInt16);
                mesh.SetIndexBufferData(small, 0, 0, small.Length, quiet);
            }
            else
            {
                mesh.SetIndexBufferParams(raw.Triangles.Length, IndexFormat.UInt32);
                mesh.SetIndexBufferData(raw.Triangles, 0, 0, raw.Triangles.Length, quiet);
            }
            Vector3 a = FromOwn(raw.Low), b = FromOwn(raw.High), room = Vector3.one * reach;
            var bounds = new Bounds();
            bounds.SetMinMax(Vector3.Min(a, b) - room, Vector3.Max(a, b) + room);
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, raw.Triangles.Length) { bounds = bounds, vertexCount = raw.Corners }, quiet);
            mesh.bounds = bounds;
            if (!readable) mesh.UploadMeshData(true);
            return mesh;
        }

        // ─── The table of pieces ──────────────────────────────────────────

        /// <summary>Lamps and moving parts, then nine numbers of four for every piece (TWBPaintedBuilding.hlsl).</summary>
        public const int TableWidth = 256, FirstPiece = 8, RowsOfPiece = 9, Lamps = 24, Movers = 32;

        /// <summary>The table's texels, before the graphics card has them. lamps: rows of seven (place, light, reach), or none.</summary>
        public static Color[] Table(PaintedBuildingFile file, float[] lamps, out int height)
        {
            float[] rows = file.Numbers("rows"), movers = file.Numbers("movers");
            int pieces = rows.Length / (RowsOfPiece * 4);
            height = FirstPiece + (pieces + TableWidth - 1) / TableWidth * RowsOfPiece;
            var made = new Color[TableWidth * height];
            for (int i = 0; lamps != null && i < lamps.Length / 7 && i < Lamps; i++)
            {
                made[i] = new Color(lamps[i * 7], lamps[i * 7 + 1], lamps[i * 7 + 2], lamps[i * 7 + 6]);
                made[TableWidth + i] = new Color(lamps[i * 7 + 3], lamps[i * 7 + 4], lamps[i * 7 + 5], 0f);
            }
            for (int i = 0; i < movers.Length / 16 && i < Movers; i++)
                for (int r = 0; r < 4; r++) made[(2 + r) * TableWidth + i] = Four(movers, i * 16 + r * 4);
            for (int i = 0; i < pieces; i++)
                for (int r = 0; r < RowsOfPiece; r++)
                    made[(FirstPiece + i / TableWidth * RowsOfPiece + r) * TableWidth + i % TableWidth] = Four(rows, (i * RowsOfPiece + r) * 4);
            return made;
        }

        public static Color Four(float[] from, int at) => new Color(from[at], from[at + 1], from[at + 2], from[at + 3]);

        /// <summary>A texture of plain numbers: read texel by texel, never filtered. final: nobody writes or saves it any more.</summary>
        public static Texture2D Texels(string name, int width, int height, Color[] numbers, bool final)
        {
            var made = new Texture2D(width, height, TextureFormat.RGBAFloat, false, true)
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, anisoLevel = 0,
            };
            if (numbers != null) made.SetPixelData(numbers, 0);
            made.Apply(false, final);
            return made;
        }

        /// <summary>How far the ground is from the foot (red, 16 m wide, white at 3 m) and how open it is to the sky (green, 32 m wide).</summary>
        public static Texture2D GroundPicture(string name, int[] ring, int[] shade, int shadeAt, bool final)
        {
            int side = Mathf.RoundToInt(Mathf.Sqrt(ring.Length));
            var both = new byte[ring.Length * 2];
            for (int i = 0; i < ring.Length; i++)
            {
                both[i * 2] = (byte)ring[i];
                both[i * 2 + 1] = (byte)shade[shadeAt + i];
            }
            var made = new Texture2D(side, side, TextureFormat.RG16, false, true) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 0 };
            made.SetPixelData(both, 0);
            made.Apply(false, final);
            return made;
        }

        // ─── Flames that stand ────────────────────────────────────────────

        /// <summary>A card for every flame. rows of nine: place, width, height, first picture, mirrored, glow, moving part (-1: none).
        /// All four corners of a card lie on its foot: the shader opens it towards the eye, and any other shader draws nothing.</summary>
        public static Mesh Flames(string name, float[] rows)
        {
            int n = rows.Length / 9;
            if (n == 0) return null;
            var place = new Vector3[n * 4];
            var corner = new System.Collections.Generic.List<Vector4>(n * 4);
            var nature = new System.Collections.Generic.List<Vector4>(n * 4);
            var triangles = new int[n * 6];
            var bounds = new Bounds();
            for (int i = 0; i < n; i++)
            {
                int r = i * 9;
                Vector3 at = FromOwn(new Vector3(rows[r], rows[r + 1], rows[r + 2]));
                float w = rows[r + 3], h = rows[r + 4];
                for (int k = 0; k < 4; k++)
                {
                    place[i * 4 + k] = at;
                    corner.Add(new Vector4(k == 0 || k == 3 ? -0.5f : 0.5f, k < 2 ? 0f : 1f, w, h));
                    nature.Add(new Vector4(rows[r + 5], rows[r + 6], rows[r + 7], rows[r + 8] + 1f));
                }
                for (int k = 0; k < 6; k++) triangles[i * 6 + k] = i * 4 + (k == 0 || k == 3 ? 0 : k == 1 ? 1 : k == 2 || k == 4 ? 2 : 3);
                var room = new Bounds(at + Vector3.up * h * 0.5f, new Vector3(w, h, w) * 1.2f + Vector3.one * 0.2f);
                if (i == 0) bounds = room; else bounds.Encapsulate(room);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(place);
            mesh.SetUVs(0, corner);
            mesh.SetUVs(1, nature);
            mesh.SetTriangles(triangles, 0, false);
            mesh.bounds = bounds;
            return mesh;
        }
    }
}
