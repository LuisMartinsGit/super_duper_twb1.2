// UnitSkillVfx.Carried.cs
// What a unit carries as long as a skill of its holds: the wall before a charge,
// the ball of a parry, the shields, the bow wave, the light at a crossbow. It
// forms, goes with the unit's view, fades when the skill is over, or flies apart
// when it was struck. The others of the class: UnitSkillVfx.cs.

using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public partial class UnitSkillVfx
    {
        private enum Guise : byte { Shell, Wall, Shield, Pavise, Screens, Prow, Charging }
        private const int Guises = 7;
        private const float FlashSeconds = 0.35f;

        private sealed class Carried
        {
            public Entity Unit;
            public Guise Guise;
            public int Round;               // the last look that found it held
            public float There;             // how much of it has formed, 0..1
            public float Gone;              // how far it has flown apart, 0..1; -1 while it is whole
            public float Shown, Fight;      // seconds it stays in sight: because it is new, because there is fighting
            public float Strength, Flash;
            public float Clock, Total;      // the skill's own time, as it was at the last look
            public float Own;               // a number of its own
            public int Health;
            public float3 Where;            // the unit, at the last look
            public Vector3 From;            // where it was struck from, in its own frame
            public Matrix4x4 At;
            public bool Placed;
            public float Demo;              // seconds it is shown for a probe, standing where it was put
        }

        private readonly Dictionary<(Entity, Guise), Carried> _carried = new Dictionary<(Entity, Guise), Carried>();
        private readonly List<(Entity, Guise)> _over = new List<(Entity, Guise)>();
        private readonly Stack<Carried> _spare = new Stack<Carried>();
        private readonly int[] _many = new int[Guises], _manyNow = new int[Guises];

        /// <summary>The unit's skill holds. Null when nobody here is to see it.</summary>
        private Carried Hold(Guise guise, Entity unit, Faction faction, float3 pos)
        {
            bool had = _carried.TryGetValue((unit, guise), out var c);
            if (!Shown(faction, pos)) return null;
            if (!had)
            {
                c = Fresh(guise, unit);
                c.Shown = Of(SkillLight.Cfg, guise).shown;
                c.Health = SystemAPI.HasComponent<Health>(unit) ? SystemAPI.GetComponent<Health>(unit).Value : 0;
            }
            c.Round = _round;
            c.Where = pos;
            // Hit while it stood: it lights up, and is in sight again.
            if (SystemAPI.HasComponent<Health>(unit))
            {
                int now = SystemAPI.GetComponent<Health>(unit).Value;
                if (now < c.Health) { c.Fight = SkillLight.Cfg.fightSeconds; c.Flash = 1f; }
                c.Health = now;
            }
            return c;
        }

        private Carried Fresh(Guise guise, Entity unit)
        {
            var c = _spare.Count > 0 ? _spare.Pop() : new Carried();
            c.Unit = unit; c.Guise = guise;
            c.There = c.Strength = c.Flash = c.Fight = c.Clock = c.Total = c.Demo = 0f;
            c.Gone = -1f;
            c.Own = Part(unit.Index * 7 + (int)guise);
            c.From = Vector3.forward;
            c.Placed = false;
            _carried[(unit, guise)] = c;
            return c;
        }

        private static void Fighting(Carried c, bool fights)
        {
            if (c != null && fights) c.Fight = Mathf.Max(c.Fight, SkillLight.Cfg.fightSeconds);
        }

        /// <summary>It was struck from there, and flies apart. <paramref name="way"/>: to who struck it.</summary>
        private void Break(Carried c, Vector3 way)
        {
            if (c.Gone >= 0f) return;
            c.Gone = 0f;
            c.Flash = 1f;
            c.Strength = 1f;
            c.From = c.Placed ? (Quaternion.Inverse(c.At.rotation) * way) : way;
        }

        private static UnitSkillVfxConfig.Guard Of(UnitSkillVfxConfig cfg, Guise guise) => guise switch
        {
            Guise.Shell => cfg.parry,
            Guise.Wall => cfg.charge,
            Guise.Shield => cfg.shieldWall,
            Guise.Pavise => cfg.pavise,
            Guise.Screens => cfg.siegeScreens,
            Guise.Prow => cfg.prow,
            _ => new UnitSkillVfxConfig.Guard { at = cfg.gatherAt, size = Vector3.one, forms = 0.2f, fades = 0.1f, breaks = 0.1f, strength = 1f },
        };

        private static SkillShape Shape(Guise guise) => guise switch
        {
            Guise.Shell => SkillShape.ParryShell,
            Guise.Wall => SkillShape.ChargeWall,
            Guise.Shield => SkillShape.TowerShield,
            Guise.Pavise => SkillShape.Pavise,
            Guise.Screens => SkillShape.SiegeScreens,
            _ => SkillShape.Prow,
        };

        /// <summary>A guard that only stands there is out of sight until somebody fights.</summary>
        private static bool Waits(Guise guise) => guise == Guise.Shield || guise == Guise.Pavise || guise == Guise.Screens;

        private void Carry(UnitSkillVfxConfig cfg, float dt)
        {
            for (int i = 0; i < Guises; i++) { _many[i] = _manyNow[i]; _manyNow[i] = 0; }
            _over.Clear();
            foreach (var kv in _carried)
            {
                var c = kv.Value;
                var guard = Of(cfg, c.Guise);
                bool seen = Place(c, guard, out bool lives);
                c.Demo -= dt;
                c.Shown -= dt;
                c.Fight -= dt;
                c.Flash = Mathf.MoveTowards(c.Flash, 0f, dt / FlashSeconds);
                if (c.Gone >= 0f)
                {
                    c.Gone += dt / Mathf.Max(0.05f, guard.breaks);
                    if (c.Gone >= 1f) { _over.Add(kv.Key); continue; }
                }
                else
                {
                    bool held = c.Demo > 0f || (lives && c.Round >= _round);
                    c.There = Mathf.MoveTowards(c.There, held ? 1f : 0f, dt / Mathf.Max(0.02f, held ? guard.forms : guard.fades));
                    if (!held && c.There <= 0f) { _over.Add(kv.Key); continue; }
                    c.Strength = Mathf.MoveTowards(c.Strength, !Waits(c.Guise) || c.Shown > 0f || c.Fight > 0f || c.Demo > 0f ? 1f : 0f, dt / 0.3f);
                }
                if (!seen || !c.Placed || c.Strength <= 0f) continue;
                _manyNow[(int)c.Guise]++;
                float strong = guard.strength * c.Strength * Thinned(cfg, c.Guise);
                if (c.Guise == Guise.Charging) Gathers(cfg, c, strong, dt);
                else if (c.Guise == Guise.Prow) SkillLight.Add(SkillShape.Prow, c.At, 0f, strong * c.There, c.Own);
                else SkillLight.Add(Shape(c.Guise), c.At, new Vector4(c.There, Mathf.Max(0f, c.Gone), c.Flash, strong), new Vector4(c.Own, c.From.x, c.From.z, 0f));
            }
            for (int i = 0; i < _over.Count; i++)
            {
                _spare.Push(_carried[_over[i]]);
                _carried.Remove(_over[i]);
            }
        }

        /// <summary>Many of a kind at once are thinner, each of them.</summary>
        private float Thinned(UnitSkillVfxConfig cfg, Guise guise)
            => cfg.crowd <= 0 ? 1f : Mathf.Lerp(1f, cfg.crowdStrength, Mathf.Clamp01((_many[(int)guise] - cfg.crowd) / (float)cfg.crowd));

        /// <summary>Where its unit is now. False when nobody sees that; what flies apart stays where it was.</summary>
        private static bool Place(Carried c, in UnitSkillVfxConfig.Guard guard, out bool lives)
        {
            lives = true;
            if (c.Demo > 0f || (c.Gone >= 0f && c.Placed)) return true;
            var views = EntityViewManager.Instance;
            if (views == null || !views.TryGetView(c.Unit, out var view) || view == null) { lives = false; return c.Placed; }
            if (!view.activeInHierarchy) return false;
            var t = view.transform;
            Vector3 at = guard.at;
            // As far ahead of an engine as the engine is long.
            bool engine = c.Guise == Guise.Screens || (c.Guise == Guise.Prow && view.TryGetComponent<TheWaningBorder.Rendering.AetherEngine>(out _));
            if (engine && view.TryGetComponent<BoxCollider>(out var box)) at.z += (box.center.z + box.size.z * 0.5f) * t.localScale.z;
            c.At = Matrix4x4.TRS(t.position + t.rotation * at, t.rotation, guard.size);
            c.Placed = true;
            return true;
        }

        /// <summary>A shot is being charged: light is drawn in to the crossbow, and a ball of it grows there.</summary>
        private static void Gathers(UnitSkillVfxConfig cfg, Carried c, float strong, float dt)
        {
            c.Clock -= dt;
            float far = c.Demo > 0f ? Mathf.Repeat(UnityEngine.Time.time * 0.5f, 1f) : c.Total > 0f ? Mathf.Clamp01(1f - c.Clock / c.Total) : 0f;
            Vector3 at = c.At.GetColumn(3);
            var turn = c.At.rotation;
            strong *= c.There;
            SkillLight.Add(SkillShape.Gather, Matrix4x4.TRS(at, turn, Vector3.one * cfg.gatherSize), far, strong, c.Own);
            SkillLight.Add(SkillShape.Orb, Matrix4x4.TRS(at, turn, Vector3.one * (cfg.orbSize * (0.25f + 0.75f * far) * (1f + 0.07f * Mathf.Sin(UnityEngine.Time.time * 31f)))), far, strong * (0.5f + 0.9f * far), c.Own);
            for (int i = 0; i < 2; i++)
            {
                float wide = cfg.ringSize * (i == 0 ? Mathf.Lerp(1.6f, 0.9f, far) : Mathf.Lerp(1.1f, 0.6f, far));
                var spun = turn * Quaternion.Euler(0f, 0f, UnityEngine.Time.time * (90f + 260f * far) * (i == 0 ? 1f : -1.4f));
                SkillLight.Add(SkillShape.Ring, Matrix4x4.TRS(at + turn * Vector3.forward * (0.12f + 0.22f * i), spun, Vector3.one * wide), far, strong * (0.25f + 0.75f * far), c.Own);
            }
        }

        private static float Part(int i) => Mathf.Repeat(i * 0.6180340f, 1f);

        // ─── For the probes ───────────────────────────────────────────────

        private const float DemoSeconds = 9f;

        /// <summary>One of each, in two rows. The guards fly apart at the end.</summary>
        private void Demo(UnitSkillVfxConfig cfg, float3 at)
        {
            for (int g = 0; g < Guises; g++)
            {
                var guise = (Guise)g;
                var key = new Entity { Index = -1000 - g, Version = 1 };
                if (_carried.ContainsKey((key, guise))) continue;
                var c = Fresh(guise, key);
                c.Demo = DemoSeconds;
                var guard = Of(cfg, guise);
                c.At = Matrix4x4.TRS((Vector3)at + new Vector3((g - 3) * 3.4f, 0f, 0f) + Quaternion.Euler(0f, 200f, 0f) * guard.at, Quaternion.Euler(0f, 200f, 0f), guard.size);
                c.Placed = true;
            }
            Sweep(cfg, Entity.Null, at + new float3(-9f, 0f, -6f), quaternion.identity, 2f);
            Wave(at + new float3(-3f, 0f, -6f), 3f, 1f, 0f, 1.6f);
            Circle(cfg.volley, at + new float3(2f, 0f, -6f), cfg.volley.size, Entity.Null);
            Circle(cfg.sight, at + new float3(6f, 0f, -6f), cfg.sight.size, Entity.Null);
            Circle(cfg.stakes, at + new float3(10f, 0f, -6f), cfg.stakes.size, Entity.Null);
            Rain(cfg, new Abilities.ArrowShowerState { Arrows = 10, ArrowsLeft = 10, Seconds = 5f, Radius = 4f, TelegraphSeconds = 1f, NextIn = 1f, Center = at + new float3(0f, 0f, -13f) }, at + new float3(0f, 0f, 20f));
        }
    }
}
