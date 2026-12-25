// BoundVisual.cs
// Dresses a Bound from its loadout and lights it by its Glow
// (docs/Design/Feraldis_The_Bound.md). On the prefab, which
// BarrowReaverAuthor builds. Presentation only: reads the entity, writes nothing.

using System;
using TheWaningBorder.Core;
using TheWaningBorder.Feraldis;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    /// <summary>The pieces shown while a binding is worn.</summary>
    [Serializable]
    public sealed class BoundPieces
    {
        public string binding;
        public GameObject[] pieces;
    }

    public sealed class BoundVisual : MonoBehaviour
    {
        /// <summary>A set's binding may name several, split by '|'. Empty = shown while the Arms slot is empty.</summary>
        public BoundPieces[] sets;
        /// <summary>Eyes, runes and crystal: their emission follows the Glow.</summary>
        public Renderer[] glowing;
        public ParticleSystem drink;
        public ParticleSystem unravel;
        public ParticleSystem fire;
        public ParticleSystem fury;
        public LineRenderer chain;
        public LineRenderer ring;
        public Light heart;
        /// <summary>The Rune of Rebuke's sphere: a ball one unit across.</summary>
        public Renderer barrier;
        /// <summary>Share of the full light its runes take; 0 = all of it.</summary>
        public float strength;

        const float Rest = 0.12f;        // share of full light left in a dry Bound
        const float RingSeconds = 0.6f;
        const float HandHeight = 2.2f;
        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        static readonly ComponentType[] QT_Hooked = { ComponentType.ReadOnly<BoundHooked>(), ComponentType.ReadOnly<LocalTransform>() };
        static CachedEntityQuery QC_Hooked;

        private EntityReference _ref;
        private MaterialPropertyBlock _block;
        private MaterialPropertyBlock _barrierBlock;
        private BoundLoadout _shown;
        private bool _dressed;
        private float _light;
        private float _heart;
        private float _lastCooldown;
        private bool _wentOff;
        private float _ringAt = -1f;
        private float _ringRadius;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _heart = heart != null ? heart.intensity : 0f;
        }

        private void LateUpdate()
        {
            if (_ref == null && !TryGetComponent(out _ref)) return;
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;
            var e = _ref.Entity;
            if (!em.Exists(e) || !em.HasComponent<BoundGlow>(e)) return;

            var g = em.GetComponentData<BoundGlow>(e);
            var l = em.GetComponentData<BoundLoadout>(e);
            var t = em.GetComponentData<BoundTimers>(e);
            bool alive = em.GetComponentData<Health>(e).Value > 0;

            if (!_dressed || !l.Equals(_shown)) Dress(l);
            Shine(g, t, alive);

            Play(drink, alive && g.Drinking != 0);
            Play(unravel, alive && g.Burning != 0);
            Play(fury, alive && t.RelicActive > 0f && !Reflects(l));
            Play(fire, alive && g.Stiff == 0 && g.Fighting > 0f && BoundBindings.Sum(l, b => b.fireRadius) > 0f);

            var relic = BoundBindings.Get(l.Relic);
            if (relic != null && relic.castDamage > 0 && t.RelicCooldown > _lastCooldown + 1f) Burst(relic.castRadius);
            _lastCooldown = t.RelicCooldown;
            if (t.Unbound != 0 && !_wentOff)
            {
                _wentOff = true;
                if (relic != null && relic.deathDamage > 0) Burst(relic.deathRadius);
            }
            DrawBarrier(alive && Reflects(l) ? t.RelicActive : 0f, relic);
            DrawRing();
            DrawChain(em, e);
        }

        private static bool Reflects(in BoundLoadout l)
        {
            var b = BoundBindings.Get(l.Relic);
            return b != null && b.castReflects;
        }

        private void DrawBarrier(float left, BoundBinding relic)
        {
            if (barrier == null) return;
            barrier.enabled = left > 0f;
            if (left <= 0f) return;
            // Bursts open, holds, and thins out at the end.
            float open = Mathf.Clamp01((relic.castSeconds - left) / 0.22f);
            var t = barrier.transform;
            t.localScale = Vector3.one * (2f * relic.castRadius * Mathf.Sqrt(open) / Mathf.Max(0.01f, t.parent.lossyScale.x));
            t.position = transform.position + Vector3.up * BoundBarrierSystem.CentreHeight;
            _barrierBlock ??= new MaterialPropertyBlock();
            _barrierBlock.SetFloat(FadeId, Mathf.Clamp01(left / 0.4f) * (1f + 1.5f * (1f - open)));
            barrier.SetPropertyBlock(_barrierBlock);
        }

        private void Dress(in BoundLoadout l)
        {
            _shown = l;
            _dressed = true;
            foreach (var s in sets)
            {
                bool on = string.IsNullOrEmpty(s.binding) && l.Arms == 0;
                if (!string.IsNullOrEmpty(s.binding))
                    foreach (string name in s.binding.Split('|'))
                    {
                        byte id = BoundBindings.IndexOf(name);
                        on |= l.Arms == id || l.Armour == id || l.Relic == id;
                    }
                foreach (var p in s.pieces) if (p != null) p.SetActive(on);
            }
        }

        private void Shine(in BoundGlow g, in BoundTimers t, bool alive)
        {
            float want = !alive ? 0f : Mathf.Lerp(Rest, 1f, g.Value / Mathf.Max(1f, g.Max));
            if (alive && (g.Drinking != 0 || g.Burning != 0)) want = Mathf.Max(want, 0.6f + 0.4f * Mathf.Sin(Time.time * 9f));
            if (alive && t.RelicActive > 0f) want = 1.7f;
            _light = Mathf.MoveTowards(_light, want, Time.deltaTime * 2.5f);
            _block.SetColor(EmissionId, EmissiveLadder.Bound * (_light * (strength > 0f ? strength : 1f)));
            foreach (var r in glowing) if (r != null) r.SetPropertyBlock(_block);
            if (heart != null) heart.intensity = _heart * _light;
        }

        private static void Play(ParticleSystem p, bool on)
        {
            if (p == null || on == p.isEmitting) return;
            if (on) p.Play(true); else p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void Burst(float radius) { _ringAt = Time.time; _ringRadius = radius; }

        private void DrawRing()
        {
            if (ring == null) return;
            float u = (Time.time - _ringAt) / RingSeconds;
            ring.enabled = _ringAt >= 0f && u < 1f;
            if (!ring.enabled) return;
            float r = _ringRadius * Mathf.Sqrt(u);
            for (int i = 0; i < ring.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / ring.positionCount;
                ring.SetPosition(i, transform.position + new Vector3(Mathf.Cos(a) * r, 0.5f, Mathf.Sin(a) * r));
            }
            ring.widthMultiplier = 1.4f * (1f - u);
        }

        private void DrawChain(EntityManager em, Entity self)
        {
            if (chain == null) return;
            chain.enabled = false;
            var q = QC_Hooked.Get(em, QT_Hooked);
            if (q.IsEmptyIgnoreFilter) return;
            using var hooks = q.ToComponentDataArray<BoundHooked>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < hooks.Length; i++)
            {
                if (hooks[i].By != self) continue;
                chain.enabled = true;
                chain.SetPosition(0, transform.position + Vector3.up * HandHeight);
                chain.SetPosition(1, (Vector3)xfs[i].Position + Vector3.up);
                return;
            }
        }
    }
}
