// FeraldisSectsVfx.Heroes.cs
// What the heroes of the four Feraldis sects do, shown where it is (docs/Design/
// Sects.md § 6): dust from walls near a Wrecker, chains round a building he
// silenced, a building that crumbles, the chain between a Penitent and whoever he
// suffers for, and a burst for each deed of FeraldisHeroSignals. Presentation only.

using System.Collections.Generic;
using TheWaningBorder.Sects;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed partial class FeraldisSectsVfx
    {
        private EntityQuery _loose, _stood, _crumbling, _taken;
        private struct Burst { public Vector3 At, From; public float Since, Tall; public bool Dust, Linked; }
        private readonly List<Burst> _bursts = new();

        private void HeroQueries(EntityManager em)
        {
            _loose = new EntityQueryBuilder(Allocator.Temp).WithAll<LooseStones>().Build(em);
            _stood = new EntityQueryBuilder(Allocator.Temp).WithAll<StoodDown>().Build(em);
            _crumbling = new EntityQueryBuilder(Allocator.Temp).WithAll<Crumbling>().Build(em);
            _taken = new EntityQueryBuilder(Allocator.Temp).WithAll<TakenOn>().Build(em);
            FeraldisHeroSignals.Clear();
            _bursts.Clear();
        }

        private void Heroes(EntityManager em, FeraldisSectsVfxConfig cfg)
        {
            Dust(_loose, cfg, 4, 0.35f);
            Dust(_crumbling, cfg, 16, 1f);
            foreach (var b in _bursts) Show(b, cfg);
        }

        /// <summary>Puffs that come out of a building's foot and drift off.</summary>
        private void Dust(EntityQuery buildings, FeraldisSectsVfxConfig cfg, int puffs, float strong)
        {
            if (buildings.IsEmpty) return;
            using var ents = buildings.ToEntityArray(Allocator.Temp);
            var c = cfg.dustColour;
            foreach (var e in ents)
            {
                if (!VfxSpawn.TryVisibleView(e, out var view)) continue;
                float wide = Wide(e);
                for (int i = 0; i < puffs; i++)
                {
                    float t = Mathf.Repeat(Time.time * 0.45f + Die(i, e.Index * 0.31f), 1f), a = i * 6.283f / puffs + e.Index;
                    float d = wide * (0.9f + 0.35f * t), high = 0.5f + t * wide * 0.5f;
                    PaintedAir.Add(new PaintedAir.Puff
                    {
                        Place = view.transform.position + new Vector3(Mathf.Cos(a) * d, high, Mathf.Sin(a) * d),
                        Size = cfg.dustSize * (0.6f + t), Turn = a + t, Mirror = (i & 1) == 0 ? 1f : -1f, Picture = (i * 5 + e.Index) & 15,
                        Height = high, Colour = new Vector4(c.r, c.g, c.b, c.a * strong * Mathf.Sin(t * 3.1416f)),
                    });
                }
            }
        }

        private float Wide(Entity e)
        {
            var em = _queryOwner;
            var half = FeraldisSects.HalfSize(em, e);
            return Mathf.Max(1f, Mathf.Max(half.x, half.y));
        }

        /// <summary>The chains that heroes draw; returns how many lines they took.</summary>
        private int HeroLinks(EntityManager em, FeraldisSectsVfxConfig cfg)
        {
            int used = 0;
            if (!_taken.IsEmpty)
            {
                using var ents = _taken.ToEntityArray(Allocator.Temp);
                foreach (var e in ents)
                {
                    var by = em.GetComponentData<TakenOn>(e).Bearer;
                    if (em.Exists(by) && VfxSpawn.TryVisibleView(e, out var a) && VfxSpawn.TryVisibleView(by, out var b))
                        Link(cfg, used++, a.transform.position + Vector3.up * 1.4f, b.transform.position + Vector3.up * 1.1f, cfg.chainSag);
                }
            }
            if (!_stood.IsEmpty)
            {
                using var ents = _stood.ToEntityArray(Allocator.Temp);
                foreach (var e in ents)
                {
                    if (!VfxSpawn.TryVisibleView(e, out var view)) continue;
                    float w = Wide(e) * 1.15f, tall = Mathf.Min(VfxSpawn.Height(view), 9f);
                    for (int i = 0; i < 4; i++)
                    {
                        // Round the four walls, up and down in turn.
                        Vector3 Corner(int k) => view.transform.position + new Vector3(
                            (k & 3) == 0 || (k & 3) == 3 ? w : -w, tall * ((k & 1) == 0 ? 0.25f : 0.6f), (k & 3) < 2 ? w : -w);
                        Link(cfg, used++, Corner(i), Corner(i + 1), cfg.chainSag);
                    }
                }
            }
            while (FeraldisHeroSignals.TryTake(out var deed))
            {
                if (!em.Exists(deed.On) || !em.HasComponent<Unity.Transforms.LocalTransform>(deed.On)) continue;
                Vector3 at = em.GetComponentData<Unity.Transforms.LocalTransform>(deed.On).Position;
                if (!Seen(at)) continue;
                var b = new Burst
                {
                    At = at, Since = Time.time, Dust = deed.What == FeraldisHeroSignals.What.Breached,
                    Tall = deed.What == FeraldisHeroSignals.What.Risen ? 4f : deed.What == FeraldisHeroSignals.What.Breached ? 5f : 1.8f,
                };
                if (deed.What == FeraldisHeroSignals.What.PaidBack && deed.By != Entity.Null && em.Exists(deed.By))
                {
                    b.From = em.GetComponentData<Unity.Transforms.LocalTransform>(deed.By).Position;
                    b.Linked = true;
                }
                _bursts.Add(b);
            }
            for (int i = _bursts.Count - 1; i >= 0; i--)
            {
                float age = Time.time - _bursts[i].Since;
                if (age >= cfg.burstSeconds) { _bursts.RemoveAt(i); continue; }
                if (_bursts[i].Linked && age < cfg.burstSeconds * 0.4f)
                    Link(cfg, used++, _bursts[i].From + Vector3.up * 1.1f, _bursts[i].At + Vector3.up, 0f);
            }
            return used;
        }

        private static void Show(in Burst b, FeraldisSectsVfxConfig cfg)
        {
            float t = (Time.time - b.Since) / cfg.burstSeconds;
            if (t >= 1f) return;
            var c = b.Dust ? cfg.dustColour : cfg.hourColour;
            const int n = 7;
            for (int i = 0; i < n; i++)
            {
                float a = i * 6.283f / n + b.Since, d = b.Tall * (0.15f + 0.5f * Mathf.Sqrt(t)), high = b.Tall * (0.2f + 0.6f * t * Die(i, b.Since));
                PaintedAir.Add(new PaintedAir.Puff
                {
                    Place = b.At + new Vector3(Mathf.Cos(a) * d, high, Mathf.Sin(a) * d),
                    Size = b.Tall * (0.5f + 0.5f * t), Turn = a + t, Mirror = 1f, Picture = (i * 5) & 15, Height = high,
                    Glow = b.Dust ? 0f : 0.5f * (1f - t), Colour = new Vector4(c.r, c.g, c.b, c.a * (1f - t)),
                });
            }
        }
    }
}
