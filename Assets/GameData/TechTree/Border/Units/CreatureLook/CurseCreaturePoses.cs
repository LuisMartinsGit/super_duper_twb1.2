// CurseCreaturePoses.cs
// Where every part of every creature in sight is this frame. The motions are mixed on the
// worker threads and written into one picture, a row for each creature and three texels for
// each of its parts, out of which TWBCurseCreature.shader sets up the one mesh each of them
// is. A row is only for this frame.
//
// Presentation only.

using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace TheWaningBorder.Rendering
{
    /// <summary>What a creature is in the middle of: which motions, how far into them, and how much of each is seen.</summary>
    public struct CreaturePose
    {
        public byte Kind;
        /// <summary>Seconds it has stood; how far round it is in its walk, 0..1; 0 it stands, 1 it goes.</summary>
        public float Stands, Walks, Goes;
        /// <summary>A motion of the whole body over that.</summary>
        public CreatureClip Act;
        public float ActAt, ActWeight;
        /// <summary>A motion that only its upper parts show, on whatever the body does meanwhile.</summary>
        public CreatureClip Over;
        public float OverAt, OverWeight;
    }

    internal sealed class CurseCreaturePoses : IDisposable
    {
        /// <summary>Texels in a row: room for 42 parts.</summary>
        private const int Wide = 128;
        private static readonly int PosesId = Shader.PropertyToID("_TWBCreaturePoses");

        private struct ClipRow
        {
            public int First, Charge, Frames;
            public float Seconds;
            public byte Loop;
        }

        private struct KindRow
        {
            public int Parts, FirstPart;
        }

        private NativeArray<CreaturePart> _keys;
        private NativeArray<float> _charges;
        private NativeArray<ClipRow> _clips;
        private NativeArray<KindRow> _kinds;
        private NativeArray<float3> _joints;
        private NativeArray<bool> _upper;
        private NativeList<CreaturePose> _asked;
        private NativeArray<float> _gathered;
        private Texture2D _table;
        private NativeArray<float4> _rows;

        /// <param name="over">Of each kind: the part everything hangs on, and those a motion over the others moves (with all that hangs on them).</param>
        public CurseCreaturePoses(CurseCreatureMoves[] moves, string[][] over)
        {
            const int perKind = (int)CreatureClip.None;
            int keys = 0, charges = 0, parts = 0;
            foreach (var m in moves)
            {
                parts += m.Parts.Length;
                if (m.Parts.Length * 3 > Wide) throw new InvalidOperationException("a creature of " + m.Parts.Length + " parts does not fit into a row");
                for (var c = CreatureClip.Stand; c < CreatureClip.None; c++)
                    if (m[c] != null) { keys += m[c].Keys.Length; charges += m[c].Frames; }
            }
            _keys = new NativeArray<CreaturePart>(keys, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            _charges = new NativeArray<float>(charges, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            _clips = new NativeArray<ClipRow>(moves.Length * perKind, Allocator.Persistent);
            _kinds = new NativeArray<KindRow>(moves.Length, Allocator.Persistent);
            _joints = new NativeArray<float3>(parts, Allocator.Persistent);
            _upper = new NativeArray<bool>(parts, Allocator.Persistent);
            _asked = new NativeList<CreaturePose>(128, Allocator.Persistent);
            keys = charges = parts = 0;
            for (int k = 0; k < moves.Length; k++)
            {
                var m = moves[k];
                _kinds[k] = new KindRow { Parts = m.Parts.Length, FirstPart = parts };
                for (int p = 0; p < m.Parts.Length; p++)
                {
                    _joints[parts + p] = m.Joints[p];
                    foreach (var name in over[k]) if (m.HangsOn(p, m.PartOf(name))) _upper[parts + p] = true;
                }
                parts += m.Parts.Length;
                for (var c = CreatureClip.Stand; c < CreatureClip.None; c++)
                {
                    var clip = m[c];
                    if (clip == null) continue;
                    NativeArray<CreaturePart>.Copy(clip.Keys, 0, _keys, keys, clip.Keys.Length);
                    NativeArray<float>.Copy(clip.Charge, 0, _charges, charges, clip.Frames);
                    _clips[k * perKind + (int)c] = new ClipRow { First = keys, Charge = charges, Frames = clip.Frames, Seconds = clip.Seconds, Loop = (byte)(clip.Loop ? 1 : 0) };
                    keys += clip.Keys.Length;
                    charges += clip.Frames;
                }
            }
            Room(63);
        }

        public void Dispose()
        {
            _keys.Dispose();
            _charges.Dispose();
            _clips.Dispose();
            _kinds.Dispose();
            _joints.Dispose();
            _upper.Dispose();
            _asked.Dispose();
            if (_gathered.IsCreated) _gathered.Dispose();
            if (_table != null) UnityEngine.Object.Destroy(_table);
        }

        /// <summary>Row 0 is nobody's: a creature with it stands as its model was built.</summary>
        private void Room(int creatures)
        {
            int rows = Mathf.NextPowerOfTwo(creatures + 1);
            if (_table != null && _table.height >= rows) return;
            if (_table != null) UnityEngine.Object.Destroy(_table);
            if (_gathered.IsCreated) _gathered.Dispose();
            _table = new Texture2D(Wide, rows, GraphicsFormat.R32G32B32A32_SFloat, TextureCreationFlags.None)
            {
                name = "Curse Creature Poses", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
            };
            _gathered = new NativeArray<float>(rows, Allocator.Persistent);
            _rows = _table.GetPixelData<float4>(0);
        }

        public void Clear() => _asked.Clear();

        /// <summary>Its row, for this frame.</summary>
        public int Ask(in CreaturePose pose)
        {
            _asked.Add(pose);
            return _asked.Length;
        }

        /// <summary>Everybody that was asked for. What <see cref="At"/> and <see cref="Gathered"/> say is true from here on.</summary>
        public void Run()
        {
            if (_asked.Length == 0) return;
            Room(_asked.Length);
            new Mix
            {
                Asked = _asked.AsArray(), Keys = _keys, Charges = _charges, Clips = _clips, Kinds = _kinds, Joints = _joints, Upper = _upper,
                Rows = _rows, Gathered = _gathered,
            }.Schedule(_asked.Length, 4).Complete();
            _table.Apply(false, false);
            Shader.SetGlobalTexture(PosesId, _table);
        }

        /// <summary>How much light the creature in that row has gathered, 0 to a little over 1.</summary>
        public float Gathered(int row) => _gathered[row];

        /// <summary>Where a place on one of its parts (as the model was built) is now, in the creature's own space.</summary>
        public Vector3 At(int row, int part, Vector3 place)
        {
            int o = row * Wide + part * 3;
            var p = new float4(place, 1f);
            return new Vector3(math.dot(_rows[o], p), math.dot(_rows[o + 1], p), math.dot(_rows[o + 2], p));
        }

        /// <summary>How large a part is now, times what it was built as.</summary>
        public float Size(int row, int part)
        {
            int o = row * Wide + part * 3;
            return math.length(new float3(_rows[o].x, _rows[o + 1].x, _rows[o + 2].x));
        }

        [BurstCompile]
        private struct Mix : IJobParallelFor
        {
            [ReadOnly] public NativeArray<CreaturePose> Asked;
            [ReadOnly] public NativeArray<CreaturePart> Keys;
            [ReadOnly] public NativeArray<float> Charges;
            [ReadOnly] public NativeArray<ClipRow> Clips;
            [ReadOnly] public NativeArray<KindRow> Kinds;
            [ReadOnly] public NativeArray<float3> Joints;
            [ReadOnly] public NativeArray<bool> Upper;
            [NativeDisableParallelForRestriction] public NativeArray<float4> Rows;
            [NativeDisableParallelForRestriction] public NativeArray<float> Gathered;

            public void Execute(int i)
            {
                var a = Asked[i];
                var kind = Kinds[a.Kind];
                var pose = new NativeArray<CreaturePart>(kind.Parts, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
                float light = 0f;
                Lay(ref pose, ref light, a.Kind, CreatureClip.Stand, a.Stands, 1f);
                if (a.Goes > 0.01f) Lay(ref pose, ref light, a.Kind, CreatureClip.Walk, a.Walks, a.Goes);
                if (a.Act != CreatureClip.None && a.ActWeight > 0f) Lay(ref pose, ref light, a.Kind, a.Act, a.ActAt, a.ActWeight);
                if (a.Over != CreatureClip.None && a.OverWeight > 0f) LayOver(ref pose, ref light, kind, a);

                int o = (i + 1) * Wide;
                for (int p = 0; p < kind.Parts; p++)
                {
                    var one = pose[p];
                    var m = new float3x3(one.Turn) * one.Size;
                    float3 t = one.At - math.mul(m, Joints[kind.FirstPart + p]);
                    Rows[o + p * 3] = new float4(m.c0.x, m.c1.x, m.c2.x, t.x);
                    Rows[o + p * 3 + 1] = new float4(m.c0.y, m.c1.y, m.c2.y, t.y);
                    Rows[o + p * 3 + 2] = new float4(m.c0.z, m.c1.z, m.c2.z, t.z);
                }
                Gathered[i + 1] = light;
                pose.Dispose();
            }

            /// <summary>Between which two frames of it that is, and how far from one to the other.</summary>
            private static void When(in ClipRow c, float t, out int a, out int b, out float f)
            {
                float u = c.Loop != 0 ? math.frac(t / c.Seconds) * c.Frames : math.saturate(t / c.Seconds) * (c.Frames - 1);
                a = math.min((int)u, c.Frames - 1);
                b = c.Loop != 0 ? (a + 1) % c.Frames : math.min(a + 1, c.Frames - 1);
                f = u - a;
            }

            private static CreaturePart Between(in CreaturePart a, in CreaturePart b, float f) => new CreaturePart
            {
                At = math.lerp(a.At, b.At, f), Size = math.lerp(a.Size, b.Size, f), Turn = math.nlerp(a.Turn, b.Turn, f),
            };

            private void Lay(ref NativeArray<CreaturePart> pose, ref float light, byte kind, CreatureClip which, float t, float weight)
            {
                var c = Clips[kind * (int)CreatureClip.None + (int)which];
                if (c.Frames == 0) return;
                When(c, t, out int a, out int b, out float f);
                int n = pose.Length, from = c.First + a * n, to = c.First + b * n;
                for (int p = 0; p < n; p++)
                {
                    var one = Between(Keys[from + p], Keys[to + p], f);
                    pose[p] = weight >= 1f ? one : Between(pose[p], one, weight);
                }
                light = math.lerp(light, math.lerp(Charges[c.Charge + a], Charges[c.Charge + b], f), weight);
            }

            /// <summary>Only the parts that hang where it says, and as they stand to the body in that motion: the body itself is
            /// part 0 and stays with what the creature does otherwise.</summary>
            private void LayOver(ref NativeArray<CreaturePart> pose, ref float light, in KindRow kind, in CreaturePose a)
            {
                var c = Clips[a.Kind * (int)CreatureClip.None + (int)a.Over];
                if (c.Frames == 0) return;
                When(c, a.OverAt, out int x, out int y, out float f);
                int n = pose.Length, from = c.First + x * n, to = c.First + y * n;
                CreaturePart body = pose[0], its = Between(Keys[from], Keys[to], f);
                quaternion back = math.conjugate(its.Turn), turn = math.mul(body.Turn, back);
                float size = body.Size / math.max(its.Size, 1e-4f);
                for (int p = 1; p < n; p++)
                {
                    if (!Upper[kind.FirstPart + p]) continue;
                    var one = Between(Keys[from + p], Keys[to + p], f);
                    one.At = body.At + math.rotate(turn, one.At - its.At) * size;
                    one.Turn = math.mul(turn, one.Turn);
                    one.Size *= size;
                    pose[p] = Between(pose[p], one, a.OverWeight);
                }
                light = math.max(light, math.lerp(Charges[c.Charge + x], Charges[c.Charge + y], f) * a.OverWeight);
            }
        }
    }
}
