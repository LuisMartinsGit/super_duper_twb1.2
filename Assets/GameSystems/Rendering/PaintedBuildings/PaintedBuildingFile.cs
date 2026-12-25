// PaintedBuildingFile.cs
// The packed files of the painted buildings (docs/Design/Art_Direction.md § 6.8):
// named columns of numbers, squeezed together. Written by
// tools/blender/painted_buildings/pack.py.
//
//   *.twbbuilding   a building as it stands; the editor makes its meshes from it
//                   (PaintedBuildingImporter)
//   *_fall.bytes    how it comes apart, *_build.bytes how it goes up; read while
//                   the game runs, the first time one of them is hit or founded
//                   (PaintedBuildingClip)
//
// "TWBP", version, number of columns, length of the list, length of the numbers;
// the list (name, kind, differences?, rows, width, place); then the numbers,
// deflated. A column is stored one place of its width after the other, low bytes
// before high bytes, and may hold differences: that is what squeezes well.
//
// Plain arrays and no engine calls, so it may run on any thread.

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace TheWaningBorder.Rendering
{
    public sealed class PaintedBuildingFile
    {
        private struct Column
        {
            /// <summary>b: 0..255, c: -128..127, h and H: two bytes, i: four, f: a float.</summary>
            public char Kind;
            public bool Differences;
            public int Rows, Width, At;
        }

        private const int Version = 1;

        private readonly Dictionary<string, Column> _columns = new Dictionary<string, Column>();
        private byte[] _numbers;

        public static PaintedBuildingFile Read(byte[] file)
        {
            if (file == null || file.Length < 20 || Encoding.ASCII.GetString(file, 0, 4) != "TWBP")
                throw new InvalidDataException("not a painted building");
            int version = BitConverter.ToInt32(file, 4), count = BitConverter.ToInt32(file, 8);
            int list = BitConverter.ToInt32(file, 12), length = BitConverter.ToInt32(file, 16);
            if (version != Version) throw new InvalidDataException($"painted building of version {version}, not {Version}");

            var made = new PaintedBuildingFile { _numbers = new byte[length] };
            int p = 20;
            for (int i = 0; i < count; i++)
            {
                int n = file[p];
                string name = Encoding.ASCII.GetString(file, p + 1, n);
                p += 1 + n;
                made._columns[name] = new Column
                {
                    Kind = (char)file[p],
                    Differences = file[p + 1] != 0,
                    Rows = BitConverter.ToInt32(file, p + 2),
                    Width = BitConverter.ToInt32(file, p + 6),
                    At = BitConverter.ToInt32(file, p + 10),
                };
                p += 14;
            }
            if (p != 20 + list) throw new InvalidDataException("the list of a painted building is damaged");
            using (var packed = new DeflateStream(new MemoryStream(file, p, file.Length - p), CompressionMode.Decompress))
            {
                int have = 0, got;
                while (have < length && (got = packed.Read(made._numbers, have, length - have)) > 0) have += got;
                if (have != length) throw new InvalidDataException("a painted building is cut short");
            }
            return made;
        }

        public bool Has(string name) => _columns.ContainsKey(name);
        public int Rows(string name) => _columns.TryGetValue(name, out var c) ? c.Rows : 0;
        public int Width(string name) => _columns.TryGetValue(name, out var c) ? c.Width : 0;

        /// <summary>Whole numbers, row after row. Empty when the file has no such column.</summary>
        public int[] Whole(string name)
        {
            if (!_columns.TryGetValue(name, out var c)) return Array.Empty<int>();
            if (c.Kind == 'f') throw new InvalidDataException(name + " holds no whole numbers");
            int size = c.Kind == 'b' || c.Kind == 'c' ? 1 : c.Kind == 'i' ? 4 : 2, all = c.Rows * c.Width;
            var made = new int[all];
            for (int j = 0; j < c.Width; j++)
            {
                int before = 0;
                for (int i = 0; i < c.Rows; i++)
                {
                    int at = c.At + j * c.Rows + i, v = _numbers[at];
                    if (size > 1) v |= _numbers[at + all] << 8;
                    if (size > 2) v |= _numbers[at + 2 * all] << 16 | _numbers[at + 3 * all] << 24;
                    if (c.Differences) v = before + v;
                    switch (c.Kind)
                    {
                        case 'b': v = (byte)v; break;
                        case 'c': v = (sbyte)v; break;
                        case 'h': v = (short)v; break;
                        case 'H': v = (ushort)v; break;
                    }
                    before = v;
                    made[i * c.Width + j] = v;
                }
            }
            return made;
        }

        /// <summary>Numbers as they were, row after row. Empty when the file has no such column.</summary>
        public float[] Numbers(string name)
        {
            if (!_columns.TryGetValue(name, out var c)) return Array.Empty<float>();
            if (c.Kind != 'f') throw new InvalidDataException(name + " holds whole numbers");
            var made = new float[c.Rows * c.Width];
            Buffer.BlockCopy(_numbers, c.At, made, 0, made.Length * 4);
            return made;
        }
    }
}
