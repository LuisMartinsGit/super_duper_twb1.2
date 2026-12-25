// GreatEngineVisual.cs
// Moves the parts of a Feraldis great machine (docs/Design/Age_1_Feraldis.md,
// amendment 2026-12-20): wheels roll with the ground covered, the throwing arm
// swings on a shot and winds back over the reload, and loosed bolts are missing
// until the next ones are drawn. On the prefab, which FeraldisLineupAuthor
// builds. Presentation only: reads the entity, writes nothing.

using Unity.Entities;
using UnityEngine;
using TheWaningBorder.Core;

namespace TheWaningBorder.Rendering
{
    public sealed class GreatEngineVisual : MonoBehaviour
    {
        public Transform[] wheels;
        /// <summary>Metres, one for each wheel.</summary>
        public float[] radii;
        public Transform arm;
        public float throwDegrees;
        /// <summary>Hidden from a shot until half the reload is over.</summary>
        public GameObject loaded;

        const float ThrowSeconds = 0.35f;

        private EntityReference _ref;
        private Vector3 _last;
        private bool _placed;
        private Quaternion _rest;
        private float _timer;
        private float _reload;

        private void Awake() { if (arm != null) _rest = arm.localRotation; }

        private void LateUpdate()
        {
            if (_ref == null && !TryGetComponent(out _ref)) return;
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;
            var e = _ref.Entity;
            if (!em.Exists(e) || !em.HasComponent<AttackCooldown>(e)) return;

            var at = transform.position;
            if (_placed && wheels != null)
            {
                float moved = Vector3.Dot(at - _last, transform.forward);
                for (int i = 0; i < wheels.Length; i++)
                    if (wheels[i] != null) wheels[i].Rotate(moved / radii[i] * Mathf.Rad2Deg, 0f, 0f, Space.Self);
            }
            _last = at;
            _placed = true;

            float timer = em.GetComponentData<AttackCooldown>(e).Timer;
            if (timer > _timer + 0.2f) _reload = timer;
            _timer = timer;
            float since = _reload - timer;
            bool reloading = _reload > 0f && timer > 0f;
            if (arm != null)
            {
                float swing = !reloading ? 0f
                    : since < ThrowSeconds ? since / ThrowSeconds
                    : 1f - Mathf.SmoothStep(0f, 1f, (since - ThrowSeconds) / Mathf.Max(0.1f, _reload * 0.8f - ThrowSeconds));
                arm.localRotation = _rest * Quaternion.Euler(throwDegrees * swing, 0f, 0f);
            }
            if (loaded != null)
            {
                bool on = !reloading || since > _reload * 0.5f;
                if (loaded.activeSelf != on) loaded.SetActive(on);
            }
        }
    }
}
