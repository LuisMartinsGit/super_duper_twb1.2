// ScoutBalloonView.cs
// A Runai Scout's balloon as it is seen (docs/Design/Age_1_Runai.md § 6.7). The spawn
// system keeps the view on the ground below the balloon; this carries the body up to
// where it floats, over higher ground before it gets there, lets it sway, and ends it:
// one that is shot down loses its air and falls, one whose time is up, or that has left
// the map, floats away.
//
// Presentation only: it reads the simulation and writes nothing.

using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Runai;
using TheWaningBorder.World.Terrain;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.Rendering
{
    [DisallowMultipleComponent]
    public sealed class ScoutBalloonView : MonoBehaviour
    {
        /// <summary>All that floats. Its origin is the floor of the basket.</summary>
        public Transform body;
        /// <summary>The part of it that holds the air.</summary>
        public Transform envelope;
        /// <summary>Holds a hanging one to the ground: a rope of one metre, pointing up.</summary>
        public Transform rope;

        private static readonly Dictionary<Entity, ScoutBalloonView> Of = new Dictionary<Entity, ScoutBalloonView>();

        private ScoutBalloonViewConfig _cfg;
        private Entity _who;
        private ScoutBalloon _balloon;
        private bool _bound, _placed, _ends;
        private float _born, _phase;
        private float _tall;                // of the body, floor to top
        private float _y, _climb;           // height in the world of the basket's floor, and how fast it changes
        private float _ending;              // seconds since its end began
        private Vector3 _air;               // the envelope's own scale

        /// <summary>How far over its place it ends (m), for what hangs above it: its health bar, the numbers of a hit.</summary>
        public static bool TryTop(Entity e, out float high)
        {
            bool one = Of.TryGetValue(e, out var v) && v != null && v.body != null;
            high = one ? v.body.position.y - v.transform.position.y + v._tall : 0f;
            return one;
        }

        private void Awake()
        {
            _cfg = ComponentConfig.Require<ScoutBalloonViewConfig>();
            var rules = ComponentConfig.Require<ScoutBalloonSystemConfig>();
            if (_cfg == null || rules == null || body == null || envelope == null) { enabled = false; return; }
            _born = Time.time;
            _phase = Random.value;
            _air = envelope.localScale;
            // The rope is no part of what one clicks on, and what one clicks on is up there.
            if (rope != null) rope.gameObject.SetActive(false);
            foreach (var r in body.GetComponentsInChildren<Renderer>())
                _tall = Mathf.Max(_tall, r.bounds.max.y - body.position.y);
            body.localPosition = Vector3.up * rules.floatMetres;
        }

        private void OnEnable()
        {
            _placed = false;
            if (_bound) Of[_who] = this;
        }

        private void OnDisable()
        {
            if (_bound && Of.TryGetValue(_who, out var v) && v == this) Of.Remove(_who);
        }

        // After the spawn system has put the view in its place for this frame.
        private void LateUpdate()
        {
            var world = EntityWorld.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;
            if (!_bound && !Bind(em)) return;

            float dt = Time.deltaTime;
            if (em.Exists(_who))
            {
                _balloon = em.GetComponentData<ScoutBalloon>(_who);
                if (!_ends && em.GetComponentData<Health>(_who).Value <= 0) End();
            }
            if (_ends) _ending += dt;
            if (!ProceduralRigCulling.Visible(transform.position, _balloon.Height + _tall)) { _placed = false; return; }

            Climb(dt);
            if (_ends && _balloon.Ended == 0) Fall();
            else Float();
        }

        private bool Bind(EntityManager em)
        {
            var link = GetComponent<EntityReference>();
            if (link == null || !em.Exists(link.Entity) || !em.HasComponent<ScoutBalloon>(link.Entity)) return false;
            _who = link.Entity;
            Of[_who] = this;
            return _bound = true;
        }

        private void End()
        {
            _ends = true;
            _ending = 0f;
            if (rope != null) rope.gameObject.SetActive(false);
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
        }

        /// <summary>Where it would float now: over the highest ground on the next metres of its way.</summary>
        private void Climb(float dt)
        {
            Vector3 at = transform.position;
            float ground = at.y;
            if (!_balloon.Hangs)
                for (int i = 1; i <= 3; i++)
                {
                    float far = _cfg.aheadMetres * i / 3f;
                    ground = Mathf.Max(ground, TerrainUtility.GetHeight(at.x + _balloon.Heading.x * far, at.z + _balloon.Heading.z * far));
                }
            float want = ground + _balloon.Height;
            if (!_placed) { _y = want; _climb = 0f; _placed = true; }
            else if (dt > 0f) _y = Mathf.SmoothDamp(_y, want, ref _climb, _cfg.climbSeconds, Mathf.Infinity, dt);
        }

        private void Float()
        {
            Vector3 at = transform.position;
            float up = Mathf.SmoothStep(0f, 1f, (Time.time - _born) / _cfg.riseSeconds);
            float away = _ends ? Mathf.Clamp01(_ending / _cfg.fallSeconds) : 0f;
            float full = Mathf.Lerp(0.15f, 1f, up) * (1f - away * away);
            body.SetPositionAndRotation(
                new Vector3(at.x, Mathf.Lerp(at.y, _y, up) + _cfg.driftMetres * away * away, at.z),
                transform.rotation * Sway(_balloon.Hangs ? 0f : _cfg.leanDegrees));
            body.localScale = Vector3.one * full;

            if (rope == null || _ends || !_balloon.Hangs) return;
            if (!rope.gameObject.activeSelf) rope.gameObject.SetActive(true);
            Vector3 line = body.position - at;
            rope.SetPositionAndRotation(at, Quaternion.FromToRotation(Vector3.up, line));
            rope.localScale = new Vector3(1f, line.magnitude, 1f);
        }

        private void Fall()
        {
            Vector3 at = transform.position;
            float k = Mathf.Clamp01(_ending / _cfg.fallSeconds);
            body.SetPositionAndRotation(
                new Vector3(at.x, Mathf.Lerp(_y, at.y, k * k), at.z),
                transform.rotation * Sway(k * 55f) * Quaternion.Euler(0f, k * 200f, 0f));
            float empty = Mathf.SmoothStep(0f, 1f, k * 1.5f);
            envelope.localScale = Vector3.Scale(_air, new Vector3(1f - 0.75f * empty, 1f - 0.3f * empty, 1f - 0.75f * empty));
        }

        private Quaternion Sway(float forward)
        {
            float s = (Time.time / _cfg.swaySeconds + _phase) * Mathf.PI * 2f;
            // Those that hang do not all look the same way.
            float turned = _balloon.Hangs ? _phase * 360f : 0f;
            return Quaternion.Euler(forward + Mathf.Sin(s) * _cfg.swayDegrees, turned, Mathf.Sin(s * 0.77f + 1.3f) * _cfg.swayDegrees);
        }
    }
}
