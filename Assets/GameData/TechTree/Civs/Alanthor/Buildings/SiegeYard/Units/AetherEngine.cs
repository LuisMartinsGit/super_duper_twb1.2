// AetherEngine.cs
// What moves on an engine of the Siege Yard, and the light in it (docs/Design/
// Art_Direction.md § 6.10): the Battering Ram, the Catapult, the Cannon. The models
// are tools/blender/siege_engines'; which of their parts does what is written on the
// prefabs (AlanthorSiegeAuthor).
//
// All three hold the same light, neon blue: it gathers while the engine reloads, it
// flares when it shoots, and what floats about it turns the faster the more there is.
//   Ram       its beam hangs in the air between two hoops of runes. It is drawn back
//             before a blow and thrown at the wall in the moment the blow lands.
//   Catapult  the arm goes over the top and strikes the bar; what is laid on it is
//             gone until it has been drawn back.
//   Cannon    the barrel rises while the engine is set up, and is thrown back by a
//             shot, the carriage with it.
// The wheels roll over the ground they cover, the outer ones faster in a turn.
//
// Presentation only: it reads the simulation and writes nothing.

using System;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using TheWaningBorder.Abilities;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.Rendering
{
    [DisallowMultipleComponent]
    public sealed class AetherEngine : MonoBehaviour
    {
        public enum Works : byte { Ram, Catapult, Cannon }

        [Serializable]
        public struct Wheel
        {
            public Transform part;
            public float radius;
        }

        /// <summary>Something in the air: it turns about its own axes, degrees a second, and goes up and down, metres.</summary>
        [Serializable]
        public struct Floating
        {
            public Transform part;
            public Vector3 turns;
            public float bobs;
        }

        public Works works;
        /// <summary>What it shoots is a ball of light, not a stone (ProjectileVisualSystem).</summary>
        public bool shootsBalls;
        public Wheel[] wheels;
        public Floating[] floating;
        /// <summary>All of it, below the unit's root: what a shot throws back.</summary>
        public Transform body;
        /// <summary>What shoots: the beam, the arm, the barrel.</summary>
        public Transform mover;
        /// <summary>What lies on the arm.</summary>
        public Transform payload;
        /// <summary>The middle of its light; none: it has no haze.</summary>
        public Transform heart;
        /// <summary>Where a shot leaves it, in the mover's own space.</summary>
        public Vector3 muzzle;

        /// <summary>The one of its loads that lies there (what it shoots with is a research: UnitAgeKit); null when none does.</summary>
        public MeshFilter Load
        {
            get
            {
                for (int i = 0; payload != null && i < payload.childCount; i++)
                    if (payload.GetChild(i).gameObject.activeSelf && payload.GetChild(i).TryGetComponent<MeshFilter>(out var lies)) return lies;
                return null;
            }
        }

        private static AetherEngineConfig _cfg;
        private static AetherEngineConfig Cfg => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<AetherEngineConfig>());
        private static readonly int ChargeId = Shader.PropertyToID("_Charge");

        private struct Lit { public Renderer Renderer; public int Slot; }
        private readonly List<Lit> _lit = new List<Lit>();
        private MaterialPropertyBlock _block;

        private EntityWorld _world;
        private EntityManager _em;
        private Entity _entity;
        private bool _bound, _known, _ranged;
        private float _left, _reload = 1f, _since = 99f, _charge, _flash, _own, _raised, _aimed, _spun;
        private ushort _rapid, _shrapnel;            // the Cannon's skill shots seen so far (CannonSkills)
        private float _warns;                       // how far the warning of its Rapid Fire is, 0..1
        private Vector3 _was, _bodyAt, _moverAt, _payloadAt;
        private Quaternion _bodyTurn, _moverTurn;
        private Vector3[] _floatAt;
        private float _yaw;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _own = Mathf.Repeat(GetInstanceID() * 0.6180340f, 1f);
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                var worn = r.sharedMaterials;
                for (int i = 0; i < worn.Length; i++)
                    if (worn[i] != null && worn[i].HasProperty(ChargeId)) _lit.Add(new Lit { Renderer = r, Slot = i });
            }
            if (body != null) { _bodyAt = body.localPosition; _bodyTurn = body.localRotation; }
            if (mover != null) { _moverAt = mover.localPosition; _moverTurn = mover.localRotation; }
            if (payload != null) _payloadAt = payload.localScale;
            _floatAt = new Vector3[floating != null ? floating.Length : 0];
            for (int i = 0; i < _floatAt.Length; i++) if (floating[i].part != null) _floatAt[i] = floating[i].part.localPosition;
            _was = transform.position;
        }

        private void OnEnable()
        {
            _known = false;                 // what it did while nobody saw it is not caught up on
            _was = transform.position;
            _yaw = transform.eulerAngles.y;
        }

        /// <summary>It has come apart (SiegeDismantle): the light goes out.</summary>
        private void OnDisable() => Shine(-0.9f, 0f);

        private void LateUpdate()
        {
            var cfg = Cfg;
            if (cfg == null || (!_bound && !Bind()) || !_world.IsCreated || !_em.Exists(_entity)) return;
            float dt = Time.deltaTime;
            bool fights = Watch(cfg, dt);
            if (!ProceduralRigCulling.Visible(transform.position)) { _was = transform.position; _yaw = transform.eulerAngles.y; return; }
            Roll();
            Gather(cfg, fights, dt);
            switch (works)
            {
                case Works.Ram: Beam(cfg, fights, dt); break;
                case Works.Catapult: Arm(cfg); break;
                default: Barrel(cfg, dt); Warn(cfg); break;
            }
            Float(cfg, dt);
            Shine(_charge, _flash);
            if (heart != null)
                SkillLight.Add(SkillShape.Orb, Matrix4x4.TRS(heart.position, Quaternion.identity, Vector3.one * (cfg.haze * (0.9f + 0.1f * _charge + 0.6f * _flash))),
                    0f, Mathf.Lerp(cfg.hazeRests, cfg.hazeGathered, _charge) + _flash, _own);
        }

        private bool Bind()
        {
            _world = EntityWorld.DefaultGameObjectInjectionWorld;
            if (_world == null || !_world.IsCreated || !TryGetComponent<EntityReference>(out var link) || link.Entity == Entity.Null) return false;
            _em = _world.EntityManager;
            _entity = link.Entity;
            return _bound = _em.Exists(_entity);
        }

        // ─── What the simulation does ─────────────────────────────────────

        /// <summary>Has it just shot, or struck? Its cooldown jumps up in that moment. True while it has somebody to shoot at.</summary>
        private bool Watch(AetherEngineConfig cfg, float dt)
        {
            _since += dt;
            float now;
            if (works == Works.Ram)
            {
                if (!_em.HasComponent<AttackCooldown>(_entity)) return false;
                now = _em.GetComponentData<AttackCooldown>(_entity).Timer;
            }
            else
            {
                if (!_em.HasComponent<ArcherState>(_entity)) return false;
                now = _em.GetComponentData<ArcherState>(_entity).CooldownTimer;
            }
            bool shoots = now > _left + 0.5f;
            _warns = 0f;
            if (works == Works.Cannon && _em.HasComponent<CannonSkills>(_entity))
            {
                var s = _em.GetComponentData<CannonSkills>(_entity);
                if (_known && s.ShrapnelShots != _shrapnel) Shrapnel(cfg, s.ShrapnelWay);
                shoots |= s.RapidShots != _rapid;
                _shrapnel = s.ShrapnelShots;
                _rapid = s.RapidShots;
                if (s.Warning > 0f) _warns = Mathf.Clamp01(1f - s.Warning / Mathf.Max(0.1f, CannonSkillSystem.Cfg.rapidWarning));
                else if (s.Rounds > 0) _warns = 1f;
            }
            if (_known && shoots)
            {
                _since = 0f;
                _reload = now;
                _flash = 1f;
                _aimed = 0f;
                Fires(cfg);
            }
            _left = now;
            _known = true;
            _ranged = TransientState.Active<NextShotBonus>(_em, _entity);
            return _em.HasComponent<Target>(_entity) && _em.GetComponentData<Target>(_entity).Value != Entity.Null;
        }

        private void Shrapnel(AetherEngineConfig cfg, Vector3 way)
        {
            _since = 0f;
            _flash = 1f;
            if (mover == null || !ProceduralRigCulling.Visible(transform.position)) return;
            UnitSkillVfx.EngineShrapnel(mover.TransformPoint(muzzle), way.sqrMagnitude > 0.01f ? way : transform.forward,
                CannonSkillSystem.Cfg.shrapnelRange, cfg.shrapnelFlash);
        }

        /// <summary>Before a Rapid Fire: light draws in to the muzzle, and a ring for each round closes round it, one after the other.</summary>
        private void Warn(AetherEngineConfig cfg)
        {
            if (_warns <= 0f || mover == null) return;
            Vector3 at = mover.TransformPoint(muzzle), way = mover.forward;
            var turn = Quaternion.LookRotation(way, Vector3.up);
            SkillLight.Add(SkillShape.Gather, Matrix4x4.TRS(at, turn, Vector3.one * cfg.warnSize), Mathf.Repeat(Time.time * cfg.warnDraws, 1f), 0.4f + 0.6f * _warns, _own);
            SkillLight.Add(SkillShape.Orb, Matrix4x4.TRS(at, turn, Vector3.one * (cfg.warnSize * 0.45f * _warns)), 0f, _warns, _own);
            int rings = CannonSkillSystem.Cfg.rapidRounds;
            for (int i = 0; i < rings; i++)
            {
                float there = Mathf.Clamp01(_warns * rings - i);
                if (there <= 0f) continue;
                SkillLight.Add(SkillShape.Ring, Matrix4x4.TRS(at + way * (cfg.warnApart * (i + 1)), turn * Quaternion.Euler(0f, 0f, Time.time * 140f * (i % 2 == 0 ? 1f : -1f)),
                    Vector3.one * (cfg.warnSize * Mathf.Lerp(1.5f, 0.6f, there))), 0f, there, Mathf.Repeat(_own + 0.3f * i, 1f));
            }
        }

        private void Fires(AetherEngineConfig cfg)
        {
            if (mover == null || !ProceduralRigCulling.Visible(transform.position)) return;
            switch (works)
            {
                case Works.Ram:
                    UnitSkillVfx.EngineStrikes(mover.parent.TransformPoint(_moverAt + muzzle + Vector3.forward * cfg.beamOut), transform.forward, cfg.ramFlash);
                    break;
                case Works.Catapult:
                    // The arm is thrown from here on; what flies leaves it above the engine.
                    UnitSkillVfx.EngineShot(transform.position + Vector3.up * 2.6f, (transform.forward + Vector3.up).normalized, cfg.catapultFlash);
                    break;
                default:
                    UnitSkillVfx.EngineShot(mover.TransformPoint(muzzle), mover.forward, cfg.cannonFlash);
                    break;
            }
        }

        // ─── What moves ───────────────────────────────────────────────────

        private void Roll()
        {
            Vector3 at = transform.position;
            float yaw = transform.eulerAngles.y, along = Vector3.Dot(at - _was, transform.forward), turned = Mathf.DeltaAngle(_yaw, yaw) * Mathf.Deg2Rad;
            _was = at;
            _yaw = yaw;
            if (Mathf.Abs(along) > 4f) return;          // it was put somewhere else
            for (int i = 0; wheels != null && i < wheels.Length; i++)
            {
                var part = wheels[i].part;
                if (part == null) continue;
                float beside = transform.InverseTransformPoint(part.position).x;
                part.Rotate((along - turned * beside) / Mathf.Max(0.05f, wheels[i].radius) * Mathf.Rad2Deg, 0f, 0f, Space.Self);
            }
        }

        private void Gather(AetherEngineConfig cfg, bool fights, float dt)
        {
            float loaded = _left > 0f ? Mathf.Clamp01(1f - _left / Mathf.Max(0.1f, _reload)) : 1f;
            float want = _ranged || _warns > 0f ? cfg.ranging : fights || _left > 0f ? Mathf.Lerp(0.1f, 1f, loaded * loaded) : cfg.rests;
            _charge = Mathf.MoveTowards(_charge, want, cfg.gathers * dt * (_since < 0.3f ? 6f : 1f));
            _flash = Mathf.MoveTowards(_flash, 0f, dt / Mathf.Max(0.05f, cfg.flashSeconds));
        }

        private void Float(AetherEngineConfig cfg, float dt)
        {
            _spun += dt;
            float fast = 1f + (cfg.turnsGathered - 1f) * Mathf.Max(0f, _charge) + (cfg.turnsShot - 1f) * _flash;
            for (int i = 0; i < _floatAt.Length; i++)
            {
                var f = floating[i];
                if (f.part == null || !f.part.gameObject.activeInHierarchy) continue;
                f.part.Rotate(f.turns * (fast * dt), Space.Self);
                if (f.bobs > 0f) f.part.localPosition = _floatAt[i] + Vector3.up * (f.bobs * Mathf.Sin(_spun * 1.7f + i * 2.1f + _own * 6f));
            }
        }

        /// <summary>Thrown back at once, and slowly forward again.</summary>
        private static float Back(float since, float seconds) => since < seconds ? Mathf.Min(1f, since / 0.05f) * Mathf.Pow(1f - since / seconds, 2f) : 0f;

        private void Barrel(AetherEngineConfig cfg, float dt)
        {
            if (mover == null) return;
            float want = 0f;
            if (_em.HasComponent<TrebuchetState>(_entity))
            {
                var set = _em.GetComponentData<TrebuchetState>(_entity);
                want = set.Deployed != 0 ? 1f : Mathf.Clamp01(set.Timer / TrebuchetDeploySystem.DeployTime);
            }
            _raised = Mathf.MoveTowards(_raised, want, dt / Mathf.Max(0.05f, cfg.riseSeconds));
            float back = Back(_since, cfg.backSeconds), up = cfg.barrelRises * Mathf.SmoothStep(0f, 1f, _raised);
            mover.localRotation = Quaternion.Euler(-up - cfg.barrelJumps * back, 0f, 0f) * _moverTurn;
            mover.localPosition = _moverAt - Quaternion.Euler(-up, 0f, 0f) * Vector3.forward * (cfg.barrelBack * back);
            if (body == null) return;
            float rock = Back(_since - 0.03f, cfg.backSeconds * 0.6f) * (_since > 0.03f ? 1f : 0f);
            body.localPosition = _bodyAt - Vector3.forward * (cfg.carriageBack * rock);
            body.localRotation = Quaternion.Euler(-cfg.carriageRocks * rock, 0f, 0f) * _bodyTurn;
        }

        private void Arm(AetherEngineConfig cfg)
        {
            if (mover == null) return;
            float drawn = Mathf.Max(0.3f, cfg.armDrawnBack * _reload), k;
            float t = _since;
            if (t < cfg.armSeconds) k = Mathf.Pow(t / cfg.armSeconds, 1.6f);
            else if (t < cfg.armSeconds + cfg.armRests)
            {
                // It strikes the bar, and comes off it a little.
                float b = t - cfg.armSeconds;
                k = 1f - 0.09f * Mathf.Exp(-b * 7f) * Mathf.Abs(Mathf.Sin(b * 17f));
            }
            else k = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - cfg.armSeconds - cfg.armRests) / drawn));
            mover.localRotation = Quaternion.Euler(cfg.armThrows * k, 0f, 0f) * _moverTurn;
            if (payload != null)
            {
                float laid = Mathf.Clamp01((t - cfg.armSeconds - cfg.armRests - drawn) / 0.3f);
                bool there = laid > 0f;
                if (payload.gameObject.activeSelf != there) payload.gameObject.SetActive(there);
                if (there) payload.localScale = _payloadAt * Mathf.SmoothStep(0.2f, 1f, laid);
            }
            if (body == null) return;
            float rock = Back(t - cfg.armSeconds, 0.7f) * (t > cfg.armSeconds ? 1f : 0f);
            body.localRotation = Quaternion.Euler(cfg.carriageRocks * 1.4f * rock, 0f, 0f) * _bodyTurn;
        }

        private void Beam(AetherEngineConfig cfg, bool fights, float dt)
        {
            if (mover == null) return;
            // Drawn back before the blow, as far as there is time for.
            float ready = fights && _left < cfg.beamBackSeconds ? 1f - _left / Mathf.Max(0.05f, cfg.beamBackSeconds) : 0f;
            _aimed = Mathf.MoveTowards(_aimed, ready, dt / 0.25f);
            float at = -cfg.beamBack * Mathf.SmoothStep(0f, 1f, _aimed);
            if (_since < cfg.beamOutSeconds) at = Mathf.Lerp(-cfg.beamBack, cfg.beamOut, _since / cfg.beamOutSeconds);
            else if (_since < cfg.beamOutSeconds + cfg.beamSettles)
            {
                float b = (_since - cfg.beamOutSeconds) / cfg.beamSettles;
                at = Mathf.Lerp(cfg.beamOut * (1f - b) * (1f - b) * Mathf.Cos(b * 9f), at, b);
            }
            float up = cfg.beamFloats * Mathf.Sin(Time.time * cfg.beamFloatsAt * 6.2831853f + _own * 6f);
            mover.localPosition = _moverAt + Vector3.forward * at + Vector3.up * up;
            if (body == null) return;
            float rock = Back(_since, 0.5f);
            body.localPosition = _bodyAt - Vector3.forward * (cfg.carriageBack * 0.6f * rock);
        }

        // ─── The light ────────────────────────────────────────────────────

        private void Shine(float charge, float flash)
        {
            if (_block == null) return;
            _block.SetVector(ChargeId, new Vector4(charge, flash, _own, 0f));
            for (int i = 0; i < _lit.Count; i++)
                if (_lit[i].Renderer != null) _lit[i].Renderer.SetPropertyBlock(_block, _lit[i].Slot);
        }
    }
}
