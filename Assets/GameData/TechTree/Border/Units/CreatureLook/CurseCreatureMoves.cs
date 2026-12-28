// CurseCreatureMoves.cs
// The motions of one of the curse's creatures, as Blender's scripts made them (tools/blender/
// curse/motion.py): thirty times a second where each of its parts is, how it is turned and how
// large it is. to_unity.py writes the file this reads.
//
// Presentation only.

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Unity.Mathematics;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    /// <summary>Named as in the file. None stands for no motion at all.</summary>
    public enum CreatureClip : byte { Stand, Walk, Rise, Die, Slash, Shoot, Link, Bombard, Ram, Volley, Fly, Smash, None }

    /// <summary>One part of a creature, in the creature's own space: metres, z ahead of it.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CreaturePart
    {
        public float3 At;
        public float Size;
        public quaternion Turn;
    }

    public sealed class CurseCreatureMoves
    {
        public sealed class Clip
        {
            public int Frames;
            public bool Loop;
            public float Seconds;
            /// <summary>How far it gets in one round of its walk (m).</summary>
            public float Round;
            /// <summary>When something leaves it or lands, seconds; when a foot comes down, 0..1 of a round.</summary>
            public float[] Hits, Steps;
            /// <summary>How much light it has gathered, a number a frame.</summary>
            public float[] Charge;
            /// <summary>A frame after the other, a part after the other.</summary>
            public CreaturePart[] Keys;
        }

        /// <summary>Places on one of its parts that light starts from.</summary>
        public struct Mark
        {
            public int Part;
            public Vector3[] At;
        }

        public readonly string[] Parts;
        public readonly int[] Parents;
        public readonly float3[] Joints;
        private readonly Clip[] _clips = new Clip[(int)CreatureClip.None];
        private readonly Dictionary<string, Mark> _marks = new Dictionary<string, Mark>();

        public CurseCreatureMoves(TextAsset file)
        {
            using var r = new BinaryReader(new MemoryStream(file.bytes));
            if (new string(r.ReadChars(4)) != "TWBM" || r.ReadInt32() != 1) throw new InvalidDataException(file.name + " is no motion file of this version");
            int parts = r.ReadInt32();
            Parts = new string[parts];
            Parents = new int[parts];
            Joints = new float3[parts];
            for (int i = 0; i < parts; i++)
            {
                Parts[i] = r.ReadString();
                Parents[i] = r.ReadInt32();
                Joints[i] = Place(r);
            }
            for (int n = r.ReadInt32(); n > 0; n--)
            {
                string name = r.ReadString();
                var mark = new Mark { Part = r.ReadInt32(), At = new Vector3[r.ReadInt32()] };
                for (int i = 0; i < mark.At.Length; i++) mark.At[i] = Place(r);
                _marks[name] = mark;
            }
            for (int n = r.ReadInt32(); n > 0; n--)
            {
                string name = r.ReadString();
                var clip = new Clip { Frames = r.ReadInt32(), Loop = r.ReadInt32() != 0, Seconds = r.ReadSingle(), Round = r.ReadSingle() };
                clip.Hits = Numbers(r, r.ReadInt32());
                clip.Steps = Numbers(r, r.ReadInt32());
                clip.Charge = Numbers(r, clip.Frames);
                clip.Keys = MemoryMarshal.Cast<byte, CreaturePart>(r.ReadBytes(clip.Frames * parts * Marshal.SizeOf<CreaturePart>())).ToArray();
                if (Enum.TryParse(name, true, out CreatureClip which) && which != CreatureClip.None) _clips[(int)which] = clip;
            }
        }

        private static float3 Place(BinaryReader r) => new float3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        private static float[] Numbers(BinaryReader r, int count)
        {
            var all = new float[count];
            for (int i = 0; i < count; i++) all[i] = r.ReadSingle();
            return all;
        }

        /// <summary>Null where the creature has no such motion.</summary>
        public Clip this[CreatureClip clip] => clip < CreatureClip.None ? _clips[(int)clip] : null;

        public Mark MarkOf(string name) => _marks[name];

        public int PartOf(string name) => Array.IndexOf(Parts, name);

        /// <summary>Does this part hang, by however many others, on that one?</summary>
        public bool HangsOn(int part, int on)
        {
            for (; part >= 0; part = Parents[part]) if (part == on) return true;
            return false;
        }
    }
}
