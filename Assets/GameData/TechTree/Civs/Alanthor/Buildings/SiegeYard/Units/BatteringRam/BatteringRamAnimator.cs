// BatteringRamAnimator.cs
// Drives the Battering Ram's view: the wheels roll with the ground covered and
// the slung log swings on "Ram_Pivot" while the ram stands battering. The
// model is SiegeKit's Synty ram (2026-11-26); the procedural BatteringRamVisual
// it used to drive is gone.

using UnityEngine;
using Unity.Entities;
using TheWaningBorder.Core;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// Runtime animator for the procedural Battering Ram: the four wheels
    /// roll with sampled ground movement, and while the ram stands still the
    /// slung log swings fore-and-aft on its ropes (reads as battering — the
    /// ram only ever stops to hit something or to wait). Also tints the
    /// canopy trim accent parts in the owning player's color via
    /// EntityReference (added by the orchestrator after Build; guarded).
    /// </summary>
    public class BatteringRamAnimator : MonoBehaviour
    {
        public float WheelRadius = 0.42f;

        /// <summary>Wheels are the transforms whose name starts with this; each
        /// rolls about its own <see cref="WheelAxis"/>.</summary>
        public string WheelPrefix = "Wheel_";
        public Vector3 WheelAxis = Vector3.up;

        public float SwingAmplitude = 14f;

        public float SwingFrequency = 0.55f;

        private Transform[] _wheels = System.Array.Empty<Transform>();
        private Transform _ramPivot;
        private Material[] _trimMats = System.Array.Empty<Material>();
        private EntityReference _entityRef;
        private EntityManager _em;
        private bool _emReady;
        private bool _tinted;
        private Vector3 _prevPos;
        private bool _hasPrevPos;
        private float _swing;      // current swing angle, degrees
        private float _swingPhase; // radians
        private float _still;      // seconds spent stationary (smoothes onset)

        void Start()
        {
            var wheelList = new System.Collections.Generic.List<Transform>();
            CollectByPrefix(transform, WheelPrefix, wheelList);
            // Only the pivot roots (children carry the _Rim/_Spoke suffix names).
            wheelList.RemoveAll(t => t.name.Contains("_Rim") || t.name.Contains("_Spoke") || t.name.Contains("_Hub"));
            _wheels = wheelList.ToArray();

            _ramPivot = FindDeep(transform, "Ram_Pivot");

            var mats = new System.Collections.Generic.List<Material>();
            foreach (var trimName in new[] { "Trim_Edge_L", "Trim_Edge_R", "Trim_Front" })
            {
                var t = FindDeep(transform, trimName);
                if (t != null && t.TryGetComponent<MeshRenderer>(out var r))
                    mats.Add(r.material); // instance — safe to tint per unit
            }
            _trimMats = mats.ToArray();

            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world != null && world.IsCreated) { _em = world.EntityManager; _emReady = true; }
        }

        void LateUpdate()
        {
            if (!_tinted) TryTint();
            // Off-screen rigs hold their pose (see ProceduralRigCulling).
            if (!TheWaningBorder.Rendering.ProceduralRigCulling.Visible(transform.position)) return;

            Vector3 pos = transform.position;
            float dist = 0f;
            if (_hasPrevPos)
            {
                Vector3 d = pos - _prevPos;
                d.y = 0f;
                dist = d.magnitude;
            }
            _prevPos = pos;
            _hasPrevPos = true;

            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            bool moving = (dist / dt) > 0.1f;

            // Wheels roll with covered ground distance.
            if (dist > 0f && WheelRadius > 0.01f)
            {
                float deg = (dist / WheelRadius) * Mathf.Rad2Deg;
                for (int i = 0; i < _wheels.Length; i++)
                    if (_wheels[i] != null)
                        _wheels[i].Rotate(WheelAxis, deg, Space.Self);
            }

            // Ram swing: builds up while stationary (battering), settles fast
            // once the machine starts rolling again.
            _still = moving ? 0f : _still + dt;
            float targetAmp = (_still > 0.4f) ? SwingAmplitude : 0f;
            _amp = Mathf.MoveTowards(_amp, targetAmp, dt * 20f);
            _swingPhase += dt * SwingFrequency * 2f * Mathf.PI;
            // Asymmetric stroke: slow draw back, hard strike forward.
            float wave = Mathf.Sin(_swingPhase);
            float shaped = Mathf.Sign(wave) * Mathf.Pow(Mathf.Abs(wave), wave > 0f ? 0.6f : 1.4f);
            _swing = shaped * _amp;
            if (_ramPivot != null)
                _ramPivot.localRotation = Quaternion.Euler(-_swing, 0f, 0f);
        }

        private float _amp; // smoothed swing amplitude, degrees

        private void TryTint()
        {
            // EntityReference is added by the orchestrator AFTER Build returns.
            if (_entityRef == null)
            {
                _entityRef = GetComponent<EntityReference>();
                if (_entityRef == null) return;
            }
            if (!_emReady) return;
            var e = _entityRef.Entity;
            if (e == Entity.Null || !_em.Exists(e) || !_em.HasComponent<FactionTag>(e)) return;

            var fc = FactionColors.Get(_em.GetComponentData<FactionTag>(e).Value);
            var baseCol = Color.Lerp(fc, Color.white, 0.12f);
            for (int i = 0; i < _trimMats.Length; i++)
            {
                var m = _trimMats[i];
                if (m == null) continue;
                m.SetColor("_BaseColor", baseCol);
                if (m.HasProperty("_Color")) m.SetColor("_Color", baseCol);
            }
            _tinted = true;
        }

        private static void CollectByPrefix(Transform root, string prefix,
            System.Collections.Generic.List<Transform> into)
        {
            if (root.name.StartsWith(prefix)) into.Add(root);
            for (int i = 0; i < root.childCount; i++)
                CollectByPrefix(root.GetChild(i), prefix, into);
        }

        private static Transform FindDeep(Transform root, string childName)
        {
            if (root.name == childName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), childName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
