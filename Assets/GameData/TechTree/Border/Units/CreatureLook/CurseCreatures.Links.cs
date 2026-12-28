// CurseCreatures.Links.cs
// What links the curse's creatures (docs/Design/Curse_And_Shardroot.md § "Links between the
// curse's creatures"), so that one sees it:
//
//   Crystallings   a thread of light from each to the ones it is linked to. When one of them is
//                  struck, the threads it shares the blow over flash
//   Veilstingers   every lance of a group shoots at the point over them: a curve of light that
//                  leaves the lance the way it points, and pulses. The star at the point grows
//                  with what it has gathered; full, it shoots
//   the shot       leaps from one to the next, one after the other (ChainLights)
//
// See CurseCreatures.cs.

using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using TheWaningBorder.Audio;
using TheWaningBorder.Combat;

namespace TheWaningBorder.Rendering
{
    public sealed partial class CurseCreatures
    {
        /// <summary>The point over a group of Veilstingers.</summary>
        private sealed class Group
        {
            public Vector3 At, Point;
            public float Charge, Gathered, Shown, Turn;
            public bool Fed, Aims;
            public int Count;
        }

        private struct Bolt
        {
            public Vector3 From, To;
            public float Wait, T;
            public int Seed;
            public bool Landed;
        }

        private readonly Dictionary<Entity, Group> _groups = new Dictionary<Entity, Group>();
        private readonly List<Entity> _parted = new List<Entity>();
        private readonly List<ChainLights.Leap> _leaps = new List<ChainLights.Leap>();
        private readonly List<Bolt> _bolts = new List<Bolt>();

        /// <summary>From one leap of the shot to the next, seconds; how long each is seen.</summary>
        private const float LeapEvery = 0.045f, LeapLasts = 0.34f;

        private void Listen(bool on)
        {
            ChainLights.Clear();
            ChainLights.Listening = on;
        }

        private void LinkUp(EntityManager em, float dt, bool eye, Vector3 from, float close)
        {
            foreach (var g in _groups.Values) g.Fed = false;
            var all = CurseCreatureView.All;
            for (int i = 0; i < all.Count; i++)
            {
                var v = all[i];
                if (v.Row == 0 || v.Dying) continue;
                if (v.kind == CurseCreatureKind.Crystalling)
                {
                    if (Cfg.threads > 0f && (!eye || (v.At - from).sqrMagnitude < close * 1.7f)) Threads(em, v);
                }
                else if (v.kind == CurseCreatureKind.Veilstinger && v.Link.Linked && v.Feeds > 0f) Feed(v);
            }
            Points(dt);
            for (int i = 0; i < all.Count; i++)
            {
                var v = all[i];
                if (v.Row == 0 || v.Dying || v.kind != CurseCreatureKind.Veilstinger || v.Feeds <= 0f) continue;
                if (_groups.TryGetValue(v.Link.Lead, out var g)) Beam(v, g, !eye || (v.At - from).sqrMagnitude < close);
            }
            Leaps(dt);
        }

        // ─── Crystallings ─────────────────────────────────────────────────

        private void Threads(EntityManager em, CurseCreatureView v)
        {
            var links = em.GetComponentData<CrystallingLinks>(v.Who);
            for (int i = 0; i < links.Count; i++)
            {
                if (!CurseCreatureView.Of.TryGetValue(links[i], out var o) || o.Row == 0 || o.Dying) continue;
                // Each pair once: if both name the other, the first of them draws it.
                if (v.Who.Index > o.Who.Index && Names(em.GetComponentData<CrystallingLinks>(o.Who), v.Who)) continue;
                float struck = Mathf.Max(v.Hurt, o.Hurt), breath = 0.75f + 0.25f * Mathf.Sin(Time.time * 2.3f + v.Who.Index);
                Vector3 a = v.At + Vector3.up * 0.62f, b = o.At + Vector3.up * 0.62f, mid = (a + b) * 0.5f + Vector3.up * (0.10f + 0.05f * Mathf.Sin(Time.time * 3.1f + o.Who.Index));
                float k = Cfg.threads * (0.62f * breath + 1.1f * struck), wide = 0.034f + 0.030f * struck;
                Air.Lights.Line(a, mid, wide, Air.Ice, k);
                Air.Lights.Line(mid, b, wide, Air.Ice, k);
                Air.Lights.Line(a, mid, wide * 5f, Air.Violet, k * 0.42f);
                Air.Lights.Line(mid, b, wide * 5f, Air.Violet, k * 0.42f);
                // Something runs along it all the time, to and fro.
                float run = Mathf.PingPong(Time.time * 0.55f + (v.Who.Index * 7 + o.Who.Index * 13) % 10 * 0.2f, 1f), rest = 1f - run;
                Air.Lights.Dot(a * (rest * rest) + (mid * 2f - (a + b) * 0.5f) * (2f * run * rest) + b * (run * run), 0.13f, Air.Pale, Cfg.threads * 0.55f * breath);
                if (struck <= 0.02f) continue;
                // The blow runs along it, from the one it fell on.
                float u = 1f - struck;
                Air.Lights.Dot(v.Hurt >= o.Hurt ? Vector3.Lerp(a, b, u) : Vector3.Lerp(b, a, u), 0.22f, Air.Pale, 1.1f * struck);
            }
        }

        private static bool Names(in CrystallingLinks links, Entity who)
        {
            for (int i = 0; i < links.Count; i++) if (links[i] == who) return true;
            return false;
        }

        // ─── Veilstingers ─────────────────────────────────────────────────

        private void Feed(CurseCreatureView v)
        {
            if (!_groups.TryGetValue(v.Link.Lead, out var g))
            {
                g = new Group { At = v.Link.Point, Turn = Random.Range(0f, 6f) };
                // Its first member fell and another took the place: the point one sees goes on.
                foreach (var pair in _groups)
                {
                    if (pair.Value.Fed || (pair.Value.At - g.At).sqrMagnitude > 9f) continue;
                    g = pair.Value;
                    _parted.Add(pair.Key);
                    break;
                }
                foreach (var e in _parted) _groups.Remove(e);
                _parted.Clear();
                _groups[v.Link.Lead] = g;
            }
            g.Fed = true;
            g.Point = v.Link.Point;
            g.Charge = v.Link.Charge;
            g.Aims = v.Link.Aim != Entity.Null;
            g.Count = v.Link.Count;
        }

        private void Points(float dt)
        {
            if (_groups.Count == 0) return;
            foreach (var pair in _groups)
            {
                var g = pair.Value;
                g.Shown = Mathf.MoveTowards(g.Shown, g.Fed ? 1f : 0f, dt * (g.Fed ? 2.5f : 5f));
                if (g.Shown <= 0f && !g.Fed) { _parted.Add(pair.Key); continue; }
                g.At = Vector3.Lerp(g.At, g.Point, 1f - Mathf.Exp(-dt * 10f));
                g.Gathered += (g.Charge - g.Gathered) * (1f - Mathf.Exp(-dt * 14f));
                g.Turn += dt;
                if (!Seen(g.At)) continue;

                // The more of them, the larger; the fuller, the brighter.
                float many = 0.75f + 0.07f * g.Count, c = g.Gathered, size = g.Shown * many * (0.45f + 0.75f * c), hot = g.Aims ? CurseAir.Ramp(0.7f, 1f, c) : 0f;
                float beat = 1f + 0.10f * hot * Mathf.Sin(g.Turn * 40f);
                Air.Ball(g.At, size * beat, g.Turn, 0.4f, 0.3f + 0.9f * c);
                Air.Lights.Dot(g.At, (0.8f + 1.5f * c) * many * beat, Air.Violet, g.Shown * (0.35f + 0.55f * c));
                Air.Lights.Star(g.At, (0.9f + 2.0f * c) * many * beat, Air.Pale, g.Shown * (0.35f + 0.75f * c), 0.4f + g.Turn * 0.3f);
                int n = c > 0.5f ? 4 : 2;
                for (int i = 0; i < n; i++) Air.Arc(g.At, size * (0.55f + 0.16f * i), g.Turn * (3f + i) + i * 1.9f, i, i % 2 == 1 ? Air.Ice : Air.Violet, g.Shown * (0.35f + 0.5f * c), 0.022f);
                var low = CurseAir.Grounded(g.At);
                Air.Lights.Floor(low, 3.4f * many, Air.Violet, g.Shown * 0.28f * c);
            }
            foreach (var e in _parted) _groups.Remove(e);
            _parted.Clear();
        }

        private void Beam(CurseCreatureView v, Group g, bool near)
        {
            float k = Cfg.beams * v.Feeds * (g.Aims ? 0.85f : 0.45f);
            if (k <= 0f) return;
            Vector3 a = v.Tip, c = g.At, b = a + v.Way * ((c - a).magnitude * 0.55f), last = a;
            int n = near ? 9 : 5;
            // Every kick of its lance sends a stretch of brighter light up the curve (motion.py: the clip's hits).
            float kick = Mathf.Repeat(v.LinkClock - 0.15f, 0.6f) / 0.32f;
            for (int i = 1; i <= n; i++)
            {
                float t = (float)i / n, s = 1f - t, bright = kick < 1.15f ? Mathf.Exp(-(t - kick) * (t - kick) * 40f) : 0f;
                Vector3 p = a * (s * s) + b * (2f * s * t) + c * (t * t);
                Air.Lights.Line(last, p, 0.040f + 0.035f * bright, Air.Ice, k * (0.55f + 1.3f * bright));
                Air.Lights.Line(last, p, 0.17f + 0.10f * bright, Air.Violet, k * (0.30f + 0.5f * bright));
                last = p;
            }
        }

        // ─── The shot that leaps on ───────────────────────────────────────

        private void Leaps(float dt)
        {
            _leaps.Clear();
            ChainLights.Drain(_leaps);
            foreach (var l in _leaps)
                if (l.Order > 0) _bolts.Add(new Bolt { From = l.From, To = l.To, Wait = (l.Order - 1) * LeapEvery, Seed = Random.Range(0, 10000) });
            for (int i = _bolts.Count - 1; i >= 0; i--)
            {
                var b = _bolts[i];
                b.Wait -= dt;
                if (b.Wait <= 0f)
                {
                    b.T += dt / LeapLasts;
                    bool seen = Seen(b.To);
                    if (!b.Landed)
                    {
                        b.Landed = true;
                        if (seen)
                        {
                            Air.Flash(b.To, 1.1f, Air.Ice, 1.2f, true);
                            Air.Splinters(b.To, 5, 0.6f, 4f, 2.4f);
                            GameSounds.PlayAt(Sfx.CreatureLeap, b.To);
                        }
                    }
                    if (seen && b.T < 1f) Jag(b);
                }
                if (b.T >= 1f) { _bolts[i] = _bolts[_bolts.Count - 1]; _bolts.RemoveAt(_bolts.Count - 1); }
                else _bolts[i] = b;
            }
        }

        /// <summary>A jagged line of light that is another every twentieth of a second.</summary>
        private void Jag(in Bolt b)
        {
            const int n = 7;
            Vector3 d = b.To - b.From, side = Vector3.Cross(d, Vector3.up).normalized, up = Vector3.Cross(side, d).normalized, last = b.From;
            float k = (1f - b.T) * Mathf.Sqrt(1f - b.T), reach = Mathf.Min(0.55f, d.magnitude * 0.12f), roll = b.Seed + Mathf.Floor(Time.time * 20f) * 7.3f;
            for (int i = 1; i <= n; i++)
            {
                float t = (float)i / n, loose = i == n ? 0f : reach * Mathf.Sin(t * Mathf.PI) + reach * 0.35f;
                Vector3 p = Vector3.Lerp(b.From, b.To, t) + side * ((Mathf.PerlinNoise(roll, t * 9f) - 0.5f) * 2.4f * loose) + up * ((Mathf.PerlinNoise(roll + 51f, t * 9f) - 0.35f) * 2.0f * loose);
                Air.Lights.Line(last, p, 0.075f * (1f - 0.5f * b.T), Air.Pale, 1.3f * k);
                Air.Lights.Line(last, p, 0.34f, Air.Violet, 0.75f * k);
                last = p;
            }
        }
    }
}
