// Weather.cs
// What the sky is doing at a moment of the match (docs/Design/Sky_And_Weather.md § 3, 4).
//
// It follows from the match's seed, its clock and its map, and from nothing else: every
// player, every replay and every loaded game has the same rain at the same second without
// a word being sent about it. The simulation never asks here.
//
// Drawn one spell after the other, by the chances of the map's climate. Rain only comes
// out of an overcast sky and goes back into one, and a match never begins with it.

using System.Collections.Generic;
using UnityEngine;

namespace TheWaningBorder.World
{
    public enum SkyKind { Clear, Cloudy, Overcast, Rain }

    /// <summary>The weather at one moment.</summary>
    public struct WeatherNow
    {
        public SkyKind Kind;
        public SkyLook Look;
        /// <summary>How hard it rains or snows, how wet everything is, 0..1.</summary>
        public float Rain, Snow, Wet;
        /// <summary>Where the wind blows to on the ground (x, z), and how hard (1: as the plants were made for).</summary>
        public Vector2 Wind;
        public float Force;
    }

    public static class Weather
    {
        private struct Spell
        {
            public double From;
            public SkyKind Kind;
            public float Unlike;       // -1..1
            public float WetBefore;    // how wet everything was when it began
        }

        private static readonly List<Spell> _spells = new List<Spell>();
        private static Climate _of;
        private static int _seed;
        private static double _until;
        private static Unity.Mathematics.Random _dice;

        /// <summary>For pictures and tests: this sky and no other, until it is null again.</summary>
        public static SkyKind? Held;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin()
        {
            _spells.Clear();
            _of = null;
            Held = null;
        }

        public static WeatherNow At(WeatherConfig cfg, Climate climate, int seed, double seconds)
        {
            var now = new WeatherNow();
            float falls;
            if (Held is SkyKind held)
            {
                now.Kind = held;
                now.Look = cfg.LookOf(held);
                falls = now.Wet = held == SkyKind.Rain ? 1f : 0f;
            }
            else
            {
                Draw(cfg, climate, seed, seconds);
                int i = _spells.Count - 1;
                while (i > 0 && _spells[i].From > seconds) i--;
                var spell = _spells[i];
                var look = LookOf(cfg, spell);
                float since = (float)(seconds - spell.From);
                bool rains = spell.Kind == SkyKind.Rain;
                falls = rains ? 1f : 0f;
                now.Kind = spell.Kind;
                if (i > 0 && since < cfg.turn)
                {
                    var before = _spells[i - 1];
                    float k = since / cfg.turn;
                    look = SkyLook.Lerp(LookOf(cfg, before), look, Mathf.SmoothStep(0f, 1f, k));
                    // The first drops fall once the clouds are heavy, the last ones before they are light.
                    if (rains && before.Kind != SkyKind.Rain) falls = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, k));
                    else if (!rains && before.Kind == SkyKind.Rain) falls = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.55f, k));
                }
                now.Look = look;
                now.Wet = climate.snows ? 0f : Wetter(cfg, spell.WetBefore, rains, since);
                // Never the same strength for long.
                falls *= 0.80f + 0.20f * Mathf.Sin((float)(seconds % 3600d) * 0.071f + seed % 17);
            }
            if (climate.snows) { now.Snow = falls; now.Wet = 0f; }
            else now.Rain = falls;

            float t = (float)(seconds % 86400d), own = (seed & 1023) * 0.0061f;
            float swing = Mathf.Sin(t * 6.2831853f / Mathf.Max(cfg.windSwing, 1f) + own) * 0.7f + Mathf.Sin(t * 6.2831853f / Mathf.Max(cfg.windSwing * 0.37f, 1f) + own * 3f) * 0.3f;
            float to = (climate.windTo + swing * cfg.windTurns) * Mathf.Deg2Rad;
            now.Wind = new Vector2(Mathf.Sin(to), Mathf.Cos(to));
            now.Force = climate.wind * now.Look.wind * (1f + cfg.windBreathes * (0.6f * Mathf.Sin(t * 0.093f + own * 7f) + 0.4f * Mathf.Sin(t * 0.231f)));
            return now;
        }

        /// <summary>Everything the match has had and will have up to a time, for a report.</summary>
        public static IEnumerable<(double from, SkyKind kind)> Spells(WeatherConfig cfg, Climate climate, int seed, double until)
        {
            Draw(cfg, climate, seed, until);
            foreach (var s in _spells) if (s.From <= until) yield return (s.From, s.Kind);
        }

        private static SkyLook LookOf(WeatherConfig cfg, in Spell s)
        {
            var look = cfg.LookOf(s.Kind);
            if (s.Kind == SkyKind.Clear || s.Kind == SkyKind.Cloudy) look.cover = Mathf.Clamp01(look.cover + s.Unlike * cfg.unlike);
            return look;
        }

        private static float Wetter(WeatherConfig cfg, float before, bool rains, float since)
            => rains
                ? 1f - (1f - before) * Mathf.Exp(-Mathf.Max(since - cfg.turn * 0.5f, 0f) / Mathf.Max(cfg.wetsIn, 0.1f))
                : before * Mathf.Exp(-Mathf.Max(since - cfg.turn * 0.3f, 0f) / Mathf.Max(cfg.driesIn, 0.1f));

        private static void Draw(WeatherConfig cfg, Climate climate, int seed, double until)
        {
            if (_spells.Count == 0 || _of != climate || _seed != seed)
            {
                _spells.Clear();
                _of = climate;
                _seed = seed;
                _until = 0d;
                _dice = Unity.Mathematics.Random.CreateFromIndex(unchecked((uint)seed) ^ 0x51C4A7E3u);
            }
            while (_until <= until)
            {
                var kind = Pick(climate, _dice.NextFloat());
                bool first = _spells.Count == 0;
                var last = first ? SkyKind.Clear : _spells[_spells.Count - 1].Kind;
                if (first && kind == SkyKind.Rain) kind = SkyKind.Overcast;
                if (!first && kind == SkyKind.Rain && last != SkyKind.Rain && last != SkyKind.Overcast) Add(cfg, SkyKind.Overcast, cfg.leadIn);
                if (last == SkyKind.Rain && kind != SkyKind.Rain && kind != SkyKind.Overcast) Add(cfg, SkyKind.Overcast, cfg.leadIn);
                Add(cfg, kind, _dice.NextFloat(cfg.shortest, Mathf.Max(cfg.longest, cfg.shortest + 1f)));
            }
        }

        private static void Add(WeatherConfig cfg, SkyKind kind, float seconds)
        {
            float wet = 0f;
            if (_spells.Count > 0)
            {
                var before = _spells[_spells.Count - 1];
                wet = Wetter(cfg, before.WetBefore, before.Kind == SkyKind.Rain, (float)(_until - before.From));
            }
            _spells.Add(new Spell { From = _until, Kind = kind, Unlike = _dice.NextFloat(-1f, 1f), WetBefore = wet });
            _until += Mathf.Max(seconds, 1f);
        }

        private static SkyKind Pick(Climate c, float dice)
        {
            float all = c.clear + c.cloudy + c.overcast + c.rain;
            if (all <= 0f) return SkyKind.Clear;
            float at = dice * all;
            if ((at -= c.clear) < 0f) return SkyKind.Clear;
            if ((at -= c.cloudy) < 0f) return SkyKind.Cloudy;
            return at < c.overcast ? SkyKind.Overcast : SkyKind.Rain;
        }
    }
}
