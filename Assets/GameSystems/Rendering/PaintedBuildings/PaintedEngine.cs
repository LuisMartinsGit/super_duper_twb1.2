// PaintedEngine.cs
// The machine on an emplacement, a ballista or a cannon (docs/Design/
// Art_Direction.md § 6.8). It is painted like a building and breaks like one, but
// by itself: the platform under it is a building of its own. Hurt, it comes apart
// where it stands; destroyed, its wreck lies on the platform (PaintedRemains) until
// it is cleared away, or until the next machine is put together on top of it
// (PaintedEngineSite); and when its tower falls it goes down with it.
//
// It turns to what it shoots at and looks up or down to it: the simulation only
// knows what that is. Its barrel is a "door" of the model (TWBPaintedMachines.hlsl):
// opened, it looks up, and less than shut, down. A shot throws it back; a cannon's
// leaves smoke, a ballista's bolt is gone while the next one is laid on.
//
// Presentation only: it reads the simulation and writes nothing.

using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Core;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.Rendering
{
    [DisallowMultipleComponent]
    public sealed class PaintedEngine : MonoBehaviour
    {
        public PaintedBuildingModel model;
        /// <summary>What turns: the machine, below the unit's root.</summary>
        public Transform place;
        public MeshRenderer body;
        /// <summary>A bolt lies on it, and is gone for a while when it was shot.</summary>
        public bool laysBolts;
        /// <summary>Metres a shot throws it back.</summary>
        public float kick;
        /// <summary>Where its smoke comes out, in the model's own space. Zero: it makes none.</summary>
        public Vector3 muzzle;
        /// <summary>How far up it looks as it was made, degrees.</summary>
        public float looksUp;

        private const float LookEvery = 0.15f, TurnsBy = 150f, LiftsBy = 40f, FollowsBy = 600f;      // seconds; degrees a second
        private const float DoorIs = 10f;                                          // degrees its muzzle rises when its "door" opens
        private const float Lowest = -7f, Highest = 24f;
        private const float BackIn = 1.5f, SmokesFor = 2.4f;
        private const int Puffs = 9;

        private EntityWorld _world;
        private EntityManager _em;
        private Entity _entity, _platform;
        private bool _bound, _unseen = true;
        private PaintedBuildingBody _shown;
        private float _nextLook, _yaw, _lift, _cooldown = -1f, _shot = 99f, _reload = 1f;

        /// <summary>The way it is drawn, for the wreck and the site of one.</summary>
        public PaintedBuildingBody Shown => _shown;

        private void Awake()
        {
            if (Application.isPlaying && model != null && place != null) _shown = new PaintedBuildingBody(place, model, body, null, true);
            _lift = looksUp;
        }

        private void OnEnable() => _unseen = true;
        private void OnDestroy() => _shown?.Destroy();

        private void LateUpdate()
        {
            if (_shown == null || (!_bound && !Bind())) return;
            if (!_world.IsCreated || !_em.Exists(_entity)) return;
            bool towerFalls = _platform != Entity.Null && (!_em.Exists(_platform) || _em.HasComponent<BuildingCollapseState>(_platform));
            if (towerFalls || TransientState.Active<DeathAnimationState>(_em, _entity))
            {
                PaintedRemains.OnPlatform(_shown, place, _platform);
                _shown = null;
                return;
            }
            float dt = Time.deltaTime;
            Look();
            Shoot(dt);
            Aim(dt);
            _shown.Tick(dt, true);
            _unseen = false;
        }

        private bool Bind()
        {
            var link = GetComponentInParent<EntityReference>();
            _world = EntityWorld.DefaultGameObjectInjectionWorld;
            if (link == null || link.Entity == Entity.Null || _world == null || !_world.IsCreated) return false;
            _em = _world.EntityManager;
            _entity = link.Entity;
            if (!_em.Exists(_entity)) return false;
            _bound = true;
            _yaw = transform.eulerAngles.y;
            _platform = _em.HasComponent<EmplacedOn>(_entity) ? _em.GetComponentData<EmplacedOn>(_entity).Emplacement : Entity.Null;
            // It was put together there: the site goes on as this.
            if (_platform != Entity.Null && PaintedEngineSite.Take(_platform, model, out var made, out var itsBody))
            {
                _shown.Destroy();
                if (body != null) Destroy(body.gameObject);
                body = itsBody;
                _shown = made;
                _shown.MoveTo(place);
                _shown.Finish();
            }
            if (_em.HasComponent<FactionTag>(_entity)) _shown.Own(FactionColors.Get(_em.GetComponentData<FactionTag>(_entity).Value));
            return true;
        }

        private void Look()
        {
            if (_shown.IsSite || (Time.time < _nextLook && !_unseen) || !_em.HasComponent<Health>(_entity)) return;
            _nextLook = Time.time + LookEvery;
            var health = _em.GetComponentData<Health>(_entity);
            if (health.Max > 0) _shown.Hurt((float)health.Value / health.Max, _unseen);
        }

        /// <summary>It has shot when its cooldown jumps up (RangedCombatSystem).</summary>
        private void Shoot(float dt)
        {
            _shot += dt;
            if (!_em.HasComponent<ArcherState>(_entity)) return;
            float now = _em.GetComponentData<ArcherState>(_entity).CooldownTimer;
            if (_cooldown >= 0f && now > _cooldown + 0.5f && !_unseen)
            {
                _shot = 0f;
                _reload = now;
            }
            _cooldown = now;
            // The next bolt lies there when two thirds of the wait are over.
            if (laysBolts) _shown.Gaps(_shot < _reload * 0.66f ? PaintedWallGaps.Shot : Vector4.zero);
            if (_shot < SmokesFor && muzzle != Vector3.zero) Smoke();
        }

        // ─── Which way it looks ───────────────────────────────────────────

        private void Aim(float dt)
        {
            float lift = looksUp;
            // A Cannon shoots the moment its target is in the cone before its muzzle: it is
            // drawn the way it stands. A Ballista turns while it takes its aim.
            bool coned = _em.HasComponent<FiringCone>(_entity);
            if (coned)
            {
                Vector3 looks = _em.GetComponentData<LocalTransform>(_entity).Forward();
                _yaw = Mathf.MoveTowardsAngle(_yaw, Mathf.Atan2(looks.x, looks.z) * Mathf.Rad2Deg, _unseen ? 360f : FollowsBy * dt);
            }
            if (_em.HasComponent<Target>(_entity))
            {
                var at = _em.GetComponentData<Target>(_entity).Value;
                if (at != Entity.Null && _em.Exists(at) && _em.HasComponent<LocalTransform>(at))
                {
                    Vector3 way = (Vector3)_em.GetComponentData<LocalTransform>(at).Position + Vector3.up - (transform.position + Vector3.up * 1.2f);
                    float flat = new Vector2(way.x, way.z).magnitude;
                    if (flat > 0.5f)
                    {
                        if (!coned) _yaw = Mathf.MoveTowardsAngle(_yaw, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, _unseen ? 360f : TurnsBy * dt);
                        lift = Mathf.Clamp(Mathf.Atan2(way.y, flat) * Mathf.Rad2Deg, Lowest, Highest);
                    }
                }
            }
            _lift = _unseen ? lift : Mathf.MoveTowards(_lift, lift, LiftsBy * dt);
            // Thrown back at once, and slowly forward again; its muzzle jumps up.
            float back = _shot < BackIn ? Mathf.Min(1f, _shot / 0.05f) * Mathf.Pow(1f - _shot / BackIn, 2f) : 0f;
            var turned = Quaternion.Euler(0f, _yaw, 0f);
            place.SetPositionAndRotation(transform.position - turned * Vector3.forward * (kick * back), turned);
            _shown.Doors((_lift - looksUp + 6f * back * Mathf.Sign(kick)) / DoorIs);
        }

        // ─── Smoke of a shot ──────────────────────────────────────────────

        private static float Part(int i, float of) => Mathf.Repeat(i * 0.6180340f + of, 1f);

        private void Smoke()
        {
            Matrix4x4 at = place.localToWorldMatrix;
            float up = _lift * Mathf.Deg2Rad;
            Vector3 mouth = at.MultiplyPoint3x4(PaintedBuildingMesh.FromOwn(muzzle)), way = place.forward * Mathf.Cos(up) + Vector3.up * Mathf.Sin(up);
            if (_shot < 0.09f)
                PaintedAir.Add(new PaintedAir.Flame { Place = mouth + way * 0.1f - Vector3.up * 0.35f, Width = 0.9f, Height = 1.0f, Picture = 3f, Mirror = 1f, Glow = 2.6f });
            for (int i = 0; i < Puffs; i++)
            {
                float lives = Mathf.Lerp(1.1f, SmokesFor, Part(i, 0.3f)), k = _shot / lives;
                if (k >= 1f) continue;
                float gone = 1f - Mathf.Exp(-_shot / 0.22f), far = Mathf.Lerp(0.25f, 2.6f, (i + 0.5f) / Puffs) * gone, size = Mathf.Lerp(0.35f, 1.5f, Mathf.Sqrt(k)) * Mathf.Lerp(0.8f, 1.2f, Part(i, 0.7f));
                float round = Part(i, 0f) * 6.283f, off = 0.10f + 0.30f * k, shade = Mathf.Lerp(0.55f, 0.34f, k);
                Vector3 side = place.right * (Mathf.Cos(round) * off) + Vector3.up * (Mathf.Sin(round) * off + 0.55f * _shot * Mathf.Min(1f, _shot));
                PaintedAir.Add(new PaintedAir.Puff
                {
                    Place = mouth + way * far + side, Size = size, Turn = round + _shot * (i % 2 == 0 ? 0.5f : -0.5f), Mirror = i % 2 == 0 ? 1f : -1f, Picture = i * 5 % 16,
                    Glow = Mathf.Max(0f, 1f - _shot / 0.16f) * 1.6f, Height = 2f,
                    Colour = new Vector4(shade, shade, shade * 1.02f, Mathf.Min(0.95f, 0.85f * Mathf.Pow(1f - k, 1.3f))),
                });
            }
        }
    }
}
