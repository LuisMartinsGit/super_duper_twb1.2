// CurseCreatures.Shots.cs
// The darts and the balls of the curse's creatures. Each is a projectile the simulation flies
// (VeilstingerShot, GodsplinterCombatSystem), drawn where it is; it leaves from the tip one
// sees and is on the simulation's own way after a third of its flight. See CurseCreatures.cs.

using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Audio;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Multiplayer;

namespace TheWaningBorder.Rendering
{
    public sealed partial class CurseCreatures
    {
        private sealed class Shot
        {
            public bool Ball, Strong;                   // the Godsplinter's; that of a whole group
            public Vector3 Way;                         // of what it left
            public Vector3 Aside;                       // from where the simulation let it go to the tip one sees
            public Vector3 From, Sim, Now, Last;        // between two ticks; where it was drawn
            public float Between, Since, Lasts, Size, Blast, Turn;
            public int Frame;
        }

        static readonly ComponentType[] QT_Darts =
        {
            ComponentType.ReadOnly<VeilstingerProjectileTag>(), ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<Projectile>(), ComponentType.ReadOnly<ArrowProjectile>(),
        };
        static readonly ComponentType[] QT_Balls =
        {
            ComponentType.ReadOnly<GodsplinterProjectileTag>(), ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<Projectile>(), ComponentType.ReadOnly<ArrowProjectile>(),
        };
        static CachedEntityQuery QC_Darts, QC_Balls;

        private readonly Dictionary<Entity, Shot> _shots = new Dictionary<Entity, Shot>();
        private readonly List<Entity> _over = new List<Entity>();

        /// <summary>In the player's sight, and on the screen or nearly.</summary>
        private static bool Seen(Vector3 at) => ProceduralRigCulling.Visible(at, 9f) && UnitSkillVfx.InSight(at);

        private void Fly(EntityManager em, float dt)
        {
            int frame = Time.frameCount;
            Take(em, QC_Darts.Get(em, QT_Darts), false, frame);
            Take(em, QC_Balls.Get(em, QT_Balls), true, frame);
            if (_shots.Count == 0) return;

            float tick = LockstepTiming.FixedStepActive ? Mathf.Max(0.0001f, LockstepTiming.TickDuration) : 0f;
            _over.Clear();
            foreach (var pair in _shots)
            {
                var s = pair.Value;
                if (s.Frame != frame) { _over.Add(pair.Key); continue; }
                s.Since += dt;
                s.Between = tick > 0f ? Mathf.Min(1f, s.Between + dt / tick) : 1f;
                s.Now = Vector3.Lerp(s.From, s.Sim, s.Between);
                Show(s);
            }
            foreach (var e in _over)
            {
                Land(_shots[e]);
                _shots.Remove(e);
            }
        }

        private void Take(EntityManager em, EntityQuery q, bool ball, int frame)
        {
            if (q.IsEmptyIgnoreFilter) return;
            using var who = q.ToEntityArray(Allocator.Temp);
            using var at = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < who.Length; i++)
            {
                Vector3 p = at[i].Position;
                if (!_shots.TryGetValue(who[i], out var s)) _shots[who[i]] = s = Leave(em, who[i], ball, p);
                s.Frame = frame;
                if (p == s.Sim) continue;
                s.From = s.Now;
                s.Sim = p;
                s.Between = 0f;
            }
        }

        private Shot Leave(EntityManager em, Entity e, bool ball, Vector3 p)
        {
            var flight = em.GetComponentData<Projectile>(e);
            var by = em.GetComponentData<ArrowProjectile>(e).Shooter;
            Vector3 start = flight.Start, tip = start, way = ((Vector3)flight.End - start).normalized;
            var s = new Shot
            {
                Ball = ball, Strong = em.HasComponent<ChainShot>(e), Lasts = Mathf.Max(0.05f, flight.FlightTime), Size = 0.85f, Turn = Random.Range(0f, 6f),
                Blast = ball && em.HasComponent<AOEProjectile>(e) ? em.GetComponentData<AOEProjectile>(e).Radius : 0f,
            };
            if (s.Strong)
            {
                s.Size = 1.9f;
                if (_groups.TryGetValue(by, out var g)) tip = g.At;
            }
            else if (CurseCreatureView.Of.TryGetValue(by, out var v) && v.Row > 0)
            {
                if (ball || v.kind == CurseCreatureKind.Veilstinger) { tip = v.Tip; way = v.Way; }
                else
                {
                    // Which of its five prisms? The one the simulation let it go from.
                    s.Size = 0.80f;
                    float best = float.MaxValue;
                    for (int i = 0; i < GodsplinterState.Prisms; i++)
                    {
                        v.Prism(this, i, out var end, out var points);
                        float d = (end - start).sqrMagnitude;
                        if (d >= best) continue;
                        best = d;
                        tip = end;
                        way = points;
                    }
                }
                if ((tip - start).sqrMagnitude > 9f) tip = start;
            }
            s.Way = way;
            s.Aside = tip - start;
            s.From = s.Sim = s.Now = p;
            s.Last = tip;

            if (!Seen(tip)) return s;
            if (ball)
            {
                Air.Flash(tip, 3f, Air.Violet, 1.2f, true);
                Air.RunOut(tip, 4.5f, Air.Violet);
                for (int j = 0; j < 8; j++) Air.Tread(tip + new Vector3(Mathf.Sin(j * 0.785f) * 2.4f, 0f, Mathf.Cos(j * 0.785f) * 2.2f), 0.7f);
                Shake(tip, 0.45f);
                GameSounds.PlayAt(Sfx.CreatureGreat, tip);
            }
            else if (s.Strong)
            {
                Air.Flash(tip, 2.8f, Air.Pale, 1.4f, true);
                Air.Leave(tip, tip + way * 4f, 0.45f, Air.Violet, 0.9f, 0.22f);
                Shake(tip, 0.25f);
                GameSounds.PlayAt(Sfx.CreaturePoint, tip);
            }
            else
            {
                Air.Flash(tip, s.Size > 0.82f ? 1f : 0.7f, s.Size > 0.82f ? Air.Ice : Air.Violet, 1.1f, true);
                Air.Leave(tip, tip + way * 2.2f, 0.16f, Air.Ice, 1f, 0.16f);
                GameSounds.PlayAt(Sfx.CreatureDart, tip);
            }
            return s;
        }

        private void Show(Shot s)
        {
            float k = Mathf.Clamp01(s.Since / s.Lasts);
            Vector3 p = s.Now + s.Aside * (1f - CurseAir.Ramp(0f, 0.35f, k)), went = p - s.Last;
            if (!Seen(p)) { s.Last = p; return; }
            var air = Air;
            var light = air.Lights;
            if (s.Ball)
            {
                air.Ball(p, 1f, s.Since, s.Turn, 1f);
                light.Dot(p, 1.7f, air.Violet, 0.75f);
                light.Star(p, 2.4f, air.Pale, 0.8f, s.Since * 2f);
                for (int j = 0; j < 4; j++) air.Arc(p, 0.62f + 0.07f * j, s.Since * (5f + j) + j * 2f, j, j % 2 == 1 ? air.Ice : air.Violet, 0.8f, 0.026f);
                var low = CurseAir.Grounded(p);
                light.Floor(low, 2.6f, air.Violet, 0.35f * (1f - Mathf.Clamp01((p.y - low.y) / 14f)));
                if (went.sqrMagnitude > 1e-4f) air.Leave(s.Last, p, 0.46f, air.Violet, 0.6f, 0.5f);
            }
            else
            {
                Vector3 d = went.sqrMagnitude > 1e-4f ? went.normalized : s.Way, w = Vector3.Slerp(s.Way, d, CurseAir.Ramp(0f, 0.12f, k));
                if (went.sqrMagnitude > 1e-4f) s.Way = Vector3.Slerp(s.Way, d, 0.25f);
                air.Dart(p, w, s.Size * (1f + 0.2f * CurseAir.Ramp(0f, 0.15f, k)));
                light.Dot(p, 0.5f * s.Size, air.Ice, 0.6f);
                light.Star(p + w * (0.5f * s.Size), 0.6f * s.Size, air.Pale, 0.8f, 1f);
                if (s.Strong)
                {
                    light.Dot(p, 2.2f, air.Violet, 0.8f);
                    for (int j = 0; j < 3; j++) air.Arc(p, 0.45f + 0.10f * j, s.Since * (11f + 2f * j) + j * 2f, j, j % 2 == 1 ? air.Ice : air.Violet, 0.8f, 0.03f);
                }
                if (went.sqrMagnitude > 1e-4f)
                {
                    air.Leave(s.Last, p, s.Strong ? 0.14f : 0.10f, air.Ice, 0.95f, s.Strong ? 0.45f : 0.30f);
                    if (s.Strong) air.Leave(s.Last, p, 0.50f, air.Violet, 0.6f, 0.5f);
                }
            }
            s.Last = p;
        }

        private void Land(Shot s)
        {
            Vector3 p = s.Sim;
            if (!Seen(p)) return;
            if (s.Ball)
            {
                Air.Leave(s.Last, p, 0.46f, Air.Violet, 0.6f, 0.5f);
                Air.BallLands(p, Mathf.Max(2f, s.Blast));
                Shake(p, 1f);
                GameSounds.PlayAt(Sfx.CreatureGreatLands, p);
            }
            else
            {
                Air.Leave(s.Last, p, 0.10f, Air.Ice, 0.95f, 0.30f);
                Air.DartLands(p, s.Strong);
                if (s.Strong) Shake(p, 0.4f);               // that it hit somebody is heard already (UnitCombatVfx)
            }
        }
    }
}
