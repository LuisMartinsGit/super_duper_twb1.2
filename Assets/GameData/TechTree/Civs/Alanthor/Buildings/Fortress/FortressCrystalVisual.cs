// FortressCrystalVisual.cs
// The six crystals on the Alanthor Fortress (Fortress 4, 2026-12-12): each
// floats over its post, bobbing and turning about the vertical axis, and burns
// with a swirl of blue fire. Presentation only: it moves one transform and
// starts / stops a particle system; the sim never reads it. The crystal's
// material is a static HDR emissive (Art_Direction.md §10), never animated.
//
// One component per crystal, on the holder Fortress4Pass authors:
//   Crystal_N              this component; the construction groups move it
//     Shard                turned and bobbed here (the kit crystal inside)
//     Flames               the particle systems (blue, never player colour)
// The fire stays out while the crystal's own construction step still owns its
// look (BuildingConstructionSequence.Controls), so a site that has not raised
// its crystals yet does not burn. A ghost (LastSeenBuildings disables every
// behaviour) puts it out.

using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    public sealed class FortressCrystalVisual : MonoBehaviour
    {
        private const float PollSeconds = 0.25f;   // how often the fire asks whether the crystal is built

        private static FortressCrystalVisualConfig _cfg;
        public static FortressCrystalVisualConfig Cfg
            => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<FortressCrystalVisualConfig>());

        private Transform _shard;
        private Vector3 _shardRest;
        private Renderer[] _shardRenderers = System.Array.Empty<Renderer>();
        private ParticleSystem[] _fire = System.Array.Empty<ParticleSystem>();
        private BuildingConstructionSequence _sequence;
        private float _phase;
        private float _nextPoll;
        private bool _burning;

        private void Start()
        {
            _shard = transform.Find("Shard");
            if (_shard != null)
            {
                _shardRest = _shard.localPosition;
                _shardRenderers = _shard.GetComponentsInChildren<Renderer>(true);
            }
            var flames = transform.Find("Flames");
            if (flames != null) _fire = flames.GetComponentsInChildren<ParticleSystem>(true);
            // Out of step with its neighbours: the phase comes from where the
            // crystal stands on the building, so every client draws the same.
            var p = transform.localPosition;
            _phase = Mathf.Repeat(p.x * 0.173f + p.y * 0.051f + p.z * 0.119f, 1f);
            if (_shard != null) _shard.localRotation = Quaternion.Euler(0f, _phase * 360f, 0f) * _shard.localRotation;
            _nextPoll = 0f;
        }

        private void Update()
        {
            var cfg = Cfg;
            if (cfg == null) return;
            if (_shard != null)
            {
                float cycle = Mathf.Max(0.1f, cfg.bobCycleSeconds);
                float wave = Mathf.Sin((Time.time / cycle + _phase) * Mathf.PI * 2f);
                _shard.localPosition = _shardRest + Vector3.up * (cfg.hoverMetres + wave * cfg.bobMetres);
                _shard.Rotate(0f, cfg.spinDegreesPerSecond * Time.deltaTime, 0f, Space.Self);
            }
            if (Time.time >= _nextPoll)
            {
                _nextPoll = Time.time + PollSeconds;
                SetBurning(!UnderConstruction());
            }
        }

        private void OnDisable() => SetBurning(false);

        private bool UnderConstruction()
        {
            if (_sequence == null) _sequence = GetComponentInParent<BuildingConstructionSequence>(true);
            if (_sequence == null) return false;
            for (int i = 0; i < _shardRenderers.Length; i++)
                if (_sequence.Controls(_shardRenderers[i])) return true;
            return false;
        }

        private void SetBurning(bool on)
        {
            if (_burning == on) return;
            _burning = on;
            for (int i = 0; i < _fire.Length; i++)
            {
                var ps = _fire[i];
                if (ps == null) continue;
                if (on) ps.Play(false);
                else ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
