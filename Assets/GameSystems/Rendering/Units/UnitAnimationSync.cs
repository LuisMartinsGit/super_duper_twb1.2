// UnitAnimationSync.cs
// Bridges ECS unit state to Unity Animator parameters.
// Attached to unit GameObjects by PresentationSpawnSystem.

using UnityEngine;
using Unity.Entities;
using Unity.Transforms;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// MonoBehaviour that reads ECS state components each frame and drives
    /// Animator parameters for unit animations.
    ///
    /// Standardized Animator Parameters:
    ///   IsMoving (bool)    — unit has an active movement destination
    ///   IsAttacking (bool) — unit is attacking (melee or ranged)
    ///   IsWorking (bool)   — worker constructing or worker gathering (generic)
    ///   IsBuilding (bool)  — Worker constructing/repairing at a site
    ///   IsMining (bool)    — Worker gathering at a deposit
    ///   IsHealing (bool)   — litharch healing a target
    ///   IsCharging (bool)  — a rider at a gallop with his lance down
    ///   IsDead (trigger)   — set once when health drops to 0
    ///   AttackSpeed (float) — for animation speed scaling
    ///
    /// IsBuilding/IsMining are the Worker's granular split of the generic
    /// IsWorking flag. They are driven mutually exclusively (at most one is
    /// true) so a controller never double-transitions. Controllers that only
    /// have IsWorking keep working unchanged — missing parameters are ignored.
    ///
    /// Works with any Animator Controller that has these parameters.
    /// Missing parameters are silently ignored.
    ///
    /// 3,000-unit pass (2026-10-15): tunables in UnitAnimationSync.asset
    /// (<see cref="UnitAnimationSyncConfig"/>). Off-screen units poll slower
    /// and are re-polled the frame they come into view; parameters are written
    /// only when they change; render settings (culling, keep-state, skinned
    /// mesh flags) are applied at spawn by <see cref="ConfigureView"/>; an
    /// optional distance LOD and distance shadow cull exist, both OFF in the
    /// shipped config.
    /// </summary>
    public class UnitAnimationSync : MonoBehaviour
    {
        /// <summary>ECS entity this visual represents.</summary>
        public Entity LinkedEntity;

        private Animator _animator;
        private EntityManager _em;
        private bool _valid;
        private bool _deathTriggered;

        // Cached parameter hashes
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int IsAttackingHash = Animator.StringToHash("IsAttacking");
        private static readonly int IsWorkingHash = Animator.StringToHash("IsWorking");
        private static readonly int IsBuildingHash = Animator.StringToHash("IsBuilding");
        private static readonly int IsMiningHash = Animator.StringToHash("IsMining");
        private static readonly int IsHealingHash = Animator.StringToHash("IsHealing");
        private static readonly int IsChargingHash = Animator.StringToHash("IsCharging");
        private static readonly int IsDeadHash = Animator.StringToHash("IsDead");
        private static readonly int AttackSpeedHash = Animator.StringToHash("AttackSpeed");

        // Track which parameters exist on this animator
        private bool _hasIsMoving, _hasIsAttacking, _hasIsWorking;
        private bool _hasIsBuilding, _hasIsMining;
        private bool _hasIsHealing, _hasIsCharging, _hasIsDead, _hasAttackSpeed;

        // Natural attack clip length (seconds); 0 = no attack clip found.
        private float _attackClipLength;

        // Ground speed (m/s) the move clip was authored at; 0 = unknown (the
        // config's reference speed stands in).
        private float _moveClipSpeed;
        // Sim position and time at the last speed sample, and the playback
        // rate last written to the Animator.
        private Vector3 _speedPos;
        private float _speedTime = -1f;
        private float _animRate = 1f;

        // Melee swings are played ONE CLIP PER SWING: the AttackCooldown
        // timer jumping back up is the swing starting, and the attack state
        // is held for the swing window (MeleeCombatSystemConfig
        // .swingCommitSeconds, during which the simulation keeps the unit
        // planted). A unit chasing its target is moving, not attacking.
        private float _lastCdTimer = float.MaxValue;
        private float _swingEnd = -1f;

        /// <summary>State-boolean poll cadence (2026-08-31 profile pass;
        /// tunable since 2026-10-15). The booleans feed animator TRANSITIONS,
        /// which blend over longer than the on-screen interval anyway, so it
        /// is visually identical to per-frame. Off-screen units poll slower
        /// and are re-polled the frame they come into view. A shot is exempt:
        /// it is timed to the tick that makes the arrow and looked after every
        /// frame in <see cref="UpdateShot"/>.</summary>
        private float _nextPoll;

        // ── Render-side state (2026-10-15, 3,000-unit pass) ──────────────
        private static UnitAnimationSyncConfig _cfg;
        internal static UnitAnimationSyncConfig Cfg
            => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<UnitAnimationSyncConfig>());

        /// <summary>Sim position at the last poll — the on-screen and LOD
        /// tests read this instead of a Transform (no native call per unit
        /// per frame). Stale by at most one off-screen poll interval, which
        /// <see cref="UnitAnimationSyncConfig.visibilityPad"/> covers.</summary>
        private Vector3 _lastPos;
        private bool _wasVisible;

        // Last value written per Animator parameter (-1 = unknown). Each
        // SetBool/SetFloat is a native call; most polls change nothing.
        // Reset in OnEnable, because an Animator that does NOT keep its state
        // on disable comes back with default parameters.
        private sbyte _vMoving = -1, _vAttacking = -1, _vWorking = -1;
        private sbyte _vBuilding = -1, _vMining = -1, _vHealing = -1, _vCharging = -1;
        private float _vAttackSpeed = float.NaN;

        // Distance LOD: this component disabled the Animator and steps it.
        private bool _lodManual;
        private float _lodAccum;
        private int _lodPhase;

        // Distance shadow cull (only when the config asks for it).
        private Renderer[] _shadowRenderers;
        private UnityEngine.Rendering.ShadowCastingMode[] _shadowModes;
        private bool _shadowsCulled;

        /// <summary>
        /// Apply the render settings every animated unit view gets, the moment
        /// it is instantiated (PresentationSpawnSystem): Animator culling and
        /// keep-state, skinned-mesh offscreen/motion-vector/quality flags.
        /// None of these change how an on-screen unit looks with the shipped
        /// config; see <see cref="UnitAnimationSyncConfig"/>.
        /// </summary>
        public static void ConfigureView(GameObject view, Animator animator)
        {
            var cfg = Cfg;
            if (cfg == null)
            {
                // Config missing (already logged loudly by Require): keep the
                // pre-config behaviour rather than leave the prefab default.
                if (animator != null) animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                return;
            }

            if (animator != null)
            {
                animator.cullingMode = cfg.cullingMode;
                animator.keepAnimatorStateOnDisable = cfg.keepStateOnDisable;
            }

            var smrs = view.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < smrs.Length; i++)
            {
                var smr = smrs[i];
                if (cfg.forceNoUpdateWhenOffscreen) smr.updateWhenOffscreen = false;
                if (cfg.disableSkinnedMotionVectors) smr.skinnedMotionVectors = false;
                if (cfg.skinQuality != SkinQuality.Auto) smr.quality = cfg.skinQuality;
            }
        }

        void Start()
        {
            _animator = GetComponentInChildren<Animator>();
            if (_animator == null) return;

            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            _em = world.EntityManager;

            // The controller is assigned by PresentationSpawnSystem right after this
            // component is added; if it somehow hasn't landed yet, bail without
            // touching `parameters` (which logs "Animator is not playing an
            // AnimatorController"). _valid stays false so LateUpdate no-ops.
            if (_animator.runtimeAnimatorController == null) return;

            ReadClips();

            // Probe which parameters exist
            foreach (var param in _animator.parameters)
            {
                int hash = param.nameHash;
                if (hash == IsMovingHash) _hasIsMoving = true;
                else if (hash == IsAttackingHash) _hasIsAttacking = true;
                else if (hash == IsWorkingHash) _hasIsWorking = true;
                else if (hash == IsBuildingHash) _hasIsBuilding = true;
                else if (hash == IsMiningHash) _hasIsMining = true;
                else if (hash == IsHealingHash) _hasIsHealing = true;
                else if (hash == IsChargingHash) _hasIsCharging = true;
                else if (hash == IsDeadHash) _hasIsDead = true;
                else if (hash == AttackSpeedHash) _hasAttackSpeed = true;
            }
            if (TryGetComponent<UnitShotClip>(out var shotClip)) _shotRelease = shotClip.releaseSeconds;

            _valid = true;
            FinishStart();
        }

        /// <summary>The Animator was given another controller with the same
        /// parameters (UnitAgeKit): re-read the clip metrics and forget the
        /// cached parameter values, which the new controller starts without.</summary>
        public void ControllerChanged()
        {
            // A kit switch may also have swapped WHICH rig is shown (each kit
            // carries its own Animator): take the one that is active now.
            ExitLod();
            var shown = GetComponentInChildren<Animator>();
            if (shown != null) _animator = shown;
            _animRate = 1f;
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            ReadClips();
            _vMoving = _vAttacking = _vWorking = _vBuilding = _vMining = _vHealing = _vCharging = -1;
            _vAttackSpeed = float.NaN;
            _shotStage = ShotStage.Waiting;
        }

        void ReadClips()
        {
            _attackClipLength = 0f;
            _moveClipSpeed = 0f;
            // Natural length of the attack clip, used to scale the Attack
            // state so exactly one swing plays per attack cooldown tick.
            foreach (var clip in _animator.runtimeAnimatorController.animationClips)
            {
                if (clip != null && clip.name.IndexOf("Attack", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _attackClipLength = clip.length;
                    break;
                }
            }

            // Ground speed of the move clip, for matching its playback rate
            // to the unit's actual speed. Only a clip that carries root
            // motion reports one.
            foreach (var clip in _animator.runtimeAnimatorController.animationClips)
            {
                if (clip == null) continue;
                string cn = clip.name;
                if (cn.IndexOf("Run", System.StringComparison.OrdinalIgnoreCase) < 0
                    && cn.IndexOf("Walk", System.StringComparison.OrdinalIgnoreCase) < 0
                    && cn.IndexOf("Gallop", System.StringComparison.OrdinalIgnoreCase) < 0
                    && cn.IndexOf("Canter", System.StringComparison.OrdinalIgnoreCase) < 0
                    && cn.IndexOf("Move", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                var avg = clip.averageSpeed;
                float ground = new Vector2(avg.x, avg.z).magnitude;
                if (ground > 0.3f) { _moveClipSpeed = ground; break; }
            }
        }

        void FinishStart()
        {
            var cfg = Cfg;
            float interval = cfg != null ? cfg.onscreenPollInterval : 0.1f;

            // Stagger the polls across units so a whole army does not pay its
            // poll on the same frame — that synchronization would just
            // rebuild the spike this throttle removes.
            _nextPoll = Time.unscaledTime
                + ((GetInstanceID() & 15) / 16f) * interval;
            _lodPhase = GetInstanceID() & 0x7fff;

            if (LinkedEntity != Entity.Null && _em.Exists(LinkedEntity)
                && _em.HasComponent<LocalTransform>(LinkedEntity))
                _lastPos = _em.GetComponentData<LocalTransform>(LinkedEntity).Position;
            else
                _lastPos = transform.position;

            if (cfg != null && cfg.shadowCullDistance > 0f)
            {
                var all = GetComponentsInChildren<Renderer>(true);
                int n = 0;
                for (int i = 0; i < all.Length; i++)
                    if (all[i] is SkinnedMeshRenderer || all[i] is MeshRenderer) all[n++] = all[i];
                _shadowRenderers = new Renderer[n];
                _shadowModes = new UnityEngine.Rendering.ShadowCastingMode[n];
                for (int i = 0; i < n; i++)
                {
                    _shadowRenderers[i] = all[i];
                    _shadowModes[i] = all[i].shadowCastingMode;
                }
            }
        }

        // ── Central tick (2026-09-25) ────────────────────────────────────
        // Every unit used to carry its own LateUpdate: hundreds of native ->
        // managed calls a frame, each re-resolving the ECS world. They now
        // register while ENABLED (a fog-hidden view is disabled, and Unity
        // did not call its LateUpdate either) and UnitAnimationTicker runs
        // them all from one LateUpdate with one world lookup.
        internal int TickIndex = -1;

        void OnEnable()
        {
            UnitAnimationTicker.Register(this);
            _vMoving = _vAttacking = _vWorking = _vBuilding = _vMining = _vHealing = _vCharging = -1;
            _vAttackSpeed = float.NaN;
            _wasVisible = false;   // re-poll on the first visible frame
        }

        void OnDisable()
        {
            UnitAnimationTicker.Unregister(this);
            ExitLod();
        }

        /// <summary>Hand the Animator back to Unity if the LOD disabled it.
        /// Every path that stops driving this unit (death, entity gone, view
        /// hidden) calls this, so a corpse or a re-shown view never stays
        /// frozen on a manually stepped rig.</summary>
        private void ExitLod()
        {
            if (!_lodManual) return;
            _lodManual = false;
            _lodAccum = 0f;
            if (_animator != null) _animator.enabled = true;
        }

        internal void Tick(EntityManager em, in UnitAnimationTicker.Frame f)
        {
            if (!_valid || _animator == null) return;
            if (_em != em) _em = em;
            if (LinkedEntity == Entity.Null || !_em.Exists(LinkedEntity)) { ExitLod(); return; }
            if (_deathTriggered) { ExitLod(); return; }

            // On-screen test against the last polled position: pure math on
            // the once-per-frame frustum planes, no native call.
            var cfg = f.Cfg;
            bool visible = ProceduralRigCulling.Visible(_lastPos, f.VisibilityPad);
            bool becameVisible = visible && !_wasVisible;
            _wasVisible = visible;

            // PER FRAME: the string must let go on the tick that makes the arrow,
            // and a 10 Hz poll would be up to 100 ms off.
            if (visible && _shotRelease > 0f) UpdateShot();

            if (cfg != null && cfg.lodEnabled) StepLod(cfg, visible, in f);

            if (_shadowRenderers != null && f.HaveCamera)
            {
                float d = cfg.shadowCullDistance;
                bool far = (_lastPos - f.CameraPos).sqrMagnitude > d * d;
                if (far != _shadowsCulled)
                {
                    _shadowsCulled = far;
                    for (int i = 0; i < _shadowRenderers.Length; i++)
                        if (_shadowRenderers[i] != null)
                            _shadowRenderers[i].shadowCastingMode = far
                                ? UnityEngine.Rendering.ShadowCastingMode.Off
                                : _shadowModes[i];
                }
            }

            // Everything below is transition booleans — throttled, staggered;
            // a unit that just came into view is polled immediately.
            if (!becameVisible && f.Now < _nextPoll) return;
            _nextPoll = f.Now + (visible ? f.OnscreenInterval : f.OffscreenInterval);

            // Actual ground speed since the last poll (formation pace, slows
            // and haste included) — the move animation's rate follows it.
            float groundSpeed = -1f;
            if (_em.HasComponent<LocalTransform>(LinkedEntity))
            {
                _lastPos = _em.GetComponentData<LocalTransform>(LinkedEntity).Position;
                float t = Time.time;
                if (_speedTime >= 0f && t - _speedTime > 0.02f)
                {
                    float dx = _lastPos.x - _speedPos.x, dz = _lastPos.z - _speedPos.z;
                    groundSpeed = Mathf.Sqrt(dx * dx + dz * dz) / (t - _speedTime);
                }
                if (_speedTime < 0f || t - _speedTime > 0.02f)
                {
                    _speedPos = _lastPos;
                    _speedTime = t;
                }
            }

            // ── Death check ──
            if (_em.HasComponent<Health>(LinkedEntity))
            {
                var health = _em.GetComponentData<Health>(LinkedEntity);
                if (health.Value <= 0)
                {
                    if (_hasIsDead)
                    {
                        ExitLod();
                        SetAnimRate(1f);
                        _animator.SetTrigger(IsDeadHash);
                        _deathTriggered = true;
                    }
                    return;
                }
            }

            // ── Death animation state (delay before entity destruction) ──
            if (_em.HasComponent<DeathAnimationState>(LinkedEntity)
                && _em.IsComponentEnabled<DeathAnimationState>(LinkedEntity))
            {
                if (_hasIsDead && !_deathTriggered)
                {
                    ExitLod();
                    SetAnimRate(1f);
                    _animator.SetTrigger(IsDeadHash);
                    _deathTriggered = true;
                }
                return;
            }

            // ── Movement ──
            bool isMoving = false;
            if (_em.HasComponent<DesiredDestination>(LinkedEntity))
            {
                var dest = _em.GetComponentData<DesiredDestination>(LinkedEntity);
                isMoving = dest.Has == 1;
            }
            if (_hasIsMoving)
                SetBoolCached(IsMovingHash, isMoving, ref _vMoving);
            if (_hasIsCharging)
                SetBoolCached(IsChargingHash, isMoving && Charging(), ref _vCharging);

            // The move clip plays at the unit's real pace: actual ground
            // speed over the speed the clip was authored for.
            if (isMoving && groundSpeed >= 0f && cfg != null)
            {
                // A clip's ground speed is for the model at scale 1. Drawn
                // smaller (UnitWorldScale, a prefab's own root scale) each
                // cycle covers that much less ground, so the reference shrinks
                // with the view - or the feet slide (2026-11-13: a half-size
                // Spearman ran at half the rate its pace needed).
                float reference = _moveClipSpeed > 0f
                    ? _moveClipSpeed * Mathf.Max(0.01f, transform.lossyScale.y)
                    : cfg.moveClipReferenceSpeed;
                if (reference > 0.01f)
                    SetAnimRate(Mathf.Clamp(groundSpeed / reference, cfg.moveAnimSpeedMin, cfg.moveAnimSpeedMax));
            }
            else if (!isMoving)
                SetAnimRate(1f);

            // ── Attack (ranged via ArcherState or melee via Target) ──
            if (_hasIsAttacking)
            {
                bool isAttacking = false;

                // A Runai Worker has both, the blow of his hammer and the shot of
                // the sling he may be given: UpdateShot plays the shot, and one
                // who has the sling no longer strikes.
                bool shoots = _shotRelease > 0f && _em.HasComponent<ArcherState>(LinkedEntity);

                // Ranged: check ArcherState.IsFiring
                if (!shoots && _em.HasComponent<ArcherState>(LinkedEntity))
                {
                    var archer = _em.GetComponentData<ArcherState>(LinkedEntity);
                    isAttacking = archer.IsFiring == 1;
                }

                // Melee: check Target — but only for a unit that can swing. A
                // DISARMED unit (Damage 0: the Scout before Armed Scouts, the
                // Litharch before Warrior Priests) keeps a target an attack
                // order gave it, yet MeleeCombatSystem skips it outright, so
                // reading the target alone played the attack clip in place
                // forever. It idles instead.
                if (!shoots && !isAttacking && _em.HasComponent<Target>(LinkedEntity)
                    && !(_em.HasComponent<Damage>(LinkedEntity)
                         && _em.GetComponentData<Damage>(LinkedEntity).Value <= 0))
                {
                    if (_em.HasComponent<AttackCooldown>(LinkedEntity))
                    {
                        // One clip per swing, never while walking after the
                        // target: the cooldown timer jumping up IS the swing.
                        var cd = _em.GetComponentData<AttackCooldown>(LinkedEntity);
                        if (cd.Timer > _lastCdTimer + 0.01f)
                            _swingEnd = f.Now + SwingWindow(cd.Cooldown);
                        _lastCdTimer = cd.Timer;
                        isAttacking = !isMoving && f.Now < _swingEnd;
                    }
                    else
                    {
                        var target = _em.GetComponentData<Target>(LinkedEntity);
                        isAttacking = target.Value != Entity.Null && !isMoving;
                    }
                }

                SetBoolCached(IsAttackingHash, isAttacking, ref _vAttacking);
            }

            // ── Working (worker gathering or worker constructing) ──
            if (_hasIsWorking)
            {
                bool isWorking = false;

                // Worker: check WorkerState == Gathering
                if (_em.HasComponent<WorkerState>(LinkedEntity))
                {
                    var worker = _em.GetComponentData<WorkerState>(LinkedEntity);
                    isWorking = worker.State == WorkerActivity.Gathering;
                }

                // Worker: check active BuildOrder
                if (!isWorking && TransientState.Active<BuildOrder>(_em, LinkedEntity))
                {
                    var order = _em.GetComponentData<BuildOrder>(LinkedEntity);
                    isWorking = order.Site != Entity.Null;
                }

                SetBoolCached(IsWorkingHash, isWorking, ref _vWorking);
            }

            // ── Worker granular work states (build / mine) ──
            // The Worker splits the generic IsWorking
            // flag into mutually-exclusive animations. Build/repair wins (the
            // unit is at a construction site); otherwise the WorkerState says
            // whether it is gathering at a deposit. At most one bool is ever true.
            if (_hasIsBuilding || _hasIsMining)
            {
                bool building = false, mining = false;

                if (TransientState.Active<BuildOrder>(_em, LinkedEntity))
                    building = _em.GetComponentData<BuildOrder>(LinkedEntity).Site != Entity.Null;
                if (!building && TransientState.Active<RepairOrder>(_em, LinkedEntity))
                    building = _em.GetComponentData<RepairOrder>(LinkedEntity).Site != Entity.Null;

                if (!building && _em.HasComponent<WorkerState>(LinkedEntity))
                {
                    var worker = _em.GetComponentData<WorkerState>(LinkedEntity);
                    mining = worker.State == WorkerActivity.Gathering;
                }

                if (_hasIsBuilding) SetBoolCached(IsBuildingHash, building, ref _vBuilding);
                if (_hasIsMining)   SetBoolCached(IsMiningHash, mining, ref _vMining);
            }

            // ── Healing (Litharch) ──
            if (_hasIsHealing)
            {
                bool isHealing = false;
                if (_em.HasComponent<LitharchState>(LinkedEntity))
                {
                    var litharch = _em.GetComponentData<LitharchState>(LinkedEntity);
                    isHealing = litharch.IsHealing == 1;
                }
                SetBoolCached(IsHealingHash, isHealing, ref _vHealing);
            }

            // ── Attack speed ──
            // (A shooter with a UnitShotClip has no such parameter: its shot plays at
            // its own pace, timed by when it is started.) Units with an
            // AttackCooldown scale the Attack state so one clip cycle spans one
            // cooldown tick — swings land at the actual attack rate. Units with
            // neither keep the legacy MoveSpeed proxy.
            if (_hasAttackSpeed)
            {
                float speed = 1f;
                if (_attackClipLength > 0f && _em.HasComponent<AttackCooldown>(LinkedEntity))
                {
                    var cd = _em.GetComponentData<AttackCooldown>(LinkedEntity);
                    if (cd.Cooldown > 0.01f)
                        speed = Mathf.Clamp(_attackClipLength / SwingWindow(cd.Cooldown), 0.25f, 4f);
                }
                else if (_em.HasComponent<MoveSpeed>(LinkedEntity))
                {
                    var ms = _em.GetComponentData<MoveSpeed>(LinkedEntity);
                    speed = Mathf.Max(ms.Value / 4f, 0.5f); // Normalize around base speed 4
                }
                if (!(speed == _vAttackSpeed))
                {
                    _animator.SetFloat(AttackSpeedHash, speed);
                    _vAttackSpeed = speed;
                }
            }

        }

        /// <summary>The lance is down: he sprints (Full Gallop disarms him while it lasts), a charge is
        /// going in, or he has come up to a gallop.</summary>
        private bool Charging()
            => TransientState.Active<TheWaningBorder.Abilities.TempDisarm>(_em, LinkedEntity)
               || (TransientState.Active<TheWaningBorder.Abilities.FirstStrike>(_em, LinkedEntity)
                   && _em.GetComponentData<TheWaningBorder.Abilities.FirstStrike>(LinkedEntity).WindowRemaining > 0f)
               || (_em.HasComponent<TheWaningBorder.Abilities.GallopState>(LinkedEntity)
                   && _em.GetComponentData<TheWaningBorder.Abilities.GallopState>(LinkedEntity).Active != 0);

        /// <summary>Seconds one melee swing is shown for — the window the
        /// simulation keeps the attacker planted (never past its cooldown).</summary>
        private static float SwingWindow(float cooldown)
        {
            var melee = TheWaningBorder.Combat.MeleeCombatSystemConfig.I;
            float commit = melee != null ? melee.swingCommitSeconds : 0f;
            return commit > 0f ? Mathf.Min(commit, cooldown) : cooldown;
        }

        private void SetAnimRate(float rate)
        {
            if (Mathf.Abs(rate - _animRate) < 0.03f) return;
            _animRate = rate;
            _animator.speed = rate;
        }

        private void SetBoolCached(int hash, bool value, ref sbyte last)
        {
            sbyte v = value ? (sbyte)1 : (sbyte)0;
            if (v == last) return;
            _animator.SetBool(hash, value);
            last = v;
        }

        /// <summary>
        /// Distance animation LOD (off in the shipped config — see
        /// <see cref="UnitAnimationSyncConfig.lodEnabled"/>). A visible unit
        /// farther than lodDistance has its Animator disabled and stepped
        /// manually every lodFrameInterval frames with the accumulated delta,
        /// so clips keep real speed at a lower sample rate. Near or off-screen
        /// units hand the Animator back to Unity (off-screen it is culled).
        /// Relies on keepAnimatorStateOnDisable: disabling an Animator that
        /// does not keep its state resets it.
        /// </summary>
        private void StepLod(UnitAnimationSyncConfig cfg, bool visible, in UnitAnimationTicker.Frame f)
        {
            bool want = visible && f.HaveCamera && _animator.keepAnimatorStateOnDisable
                && (_lastPos - f.CameraPos).sqrMagnitude > cfg.lodDistance * cfg.lodDistance;
            if (!want) { ExitLod(); return; }

            if (!_lodManual)
            {
                // Only take over an Animator Unity is running. One a unit's
                // own script disabled (the Ledger's procedural gait) is left
                // alone, or this would switch it back on.
                if (!_animator.enabled) return;
                _animator.enabled = false;
                _lodManual = true;
                _lodAccum = 0f;
            }

            _lodAccum += f.DeltaTime;
            int every = Mathf.Max(1, cfg.lodFrameInterval);
            if ((f.FrameCount + _lodPhase) % every == 0)
            {
                _animator.Update(_lodAccum);
                _lodAccum = 0f;
            }
        }

        // ── The shot (2026-12-25) ─────────────────────────────────────────
        // A shooter whose prefab carries UnitShotClip plays its Attack clip once
        // per shot, started so that the moment its string lets go falls on the
        // tick the simulation makes the arrow. The wait for that tick is the
        // reload clock or what is left of the aim, whichever is longer (see
        // RangedCombatSystem). Cued late (he came into view, or a target died
        // while he was reloading), the clip starts that much further in.
        // "Hold" is the drawn bow, kept drawn while a Charged Shot winds up.

        private enum ShotStage : byte { Waiting, Held, Loosing }

        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int AttackState = Animator.StringToHash("Attack");
        private static readonly int HoldState = Animator.StringToHash("Hold");

        /// <summary>How long a target may be missing before he lowers the bow:
        /// a new one is often found on the next tick.</summary>
        private const float ShotLostSeconds = 0.15f;

        private float _shotRelease;      // seconds into the Attack clip; 0 = no shot of its own
        private ShotStage _shotStage;
        private float _shotDue, _shotSeen, _shotClock = float.MaxValue;

        private void UpdateShot()
        {
            if (!_em.HasComponent<ArcherState>(LinkedEntity)) return;
            var archer = _em.GetComponentData<ArcherState>(LinkedEntity);
            // The reload clock jumping back up IS the shot (or the moment a
            // Charged Shot is held back).
            bool loosed = archer.CooldownTimer > _shotClock + 0.01f;
            _shotClock = archer.CooldownTimer;

            float now = Time.time;
            // The simulation aims only at a target in reach, standing still.
            bool aiming = archer.AimTimer > 0f && _em.HasComponent<Target>(LinkedEntity)
                && _em.GetComponentData<Target>(LinkedEntity).Value != Entity.Null;
            if (aiming) _shotSeen = now;
            bool lost = now - _shotSeen > ShotLostSeconds;
            float wait = Mathf.Max(0f, Mathf.Max(archer.CooldownTimer, archer.AimTimeRequired - archer.AimTimer));

            switch (_shotStage)
            {
                case ShotStage.Waiting:
                    if (!aiming || wait > _shotRelease) return;
                    if (HeldBack()) Play(HoldState, 0.18f, 0f, ShotStage.Held);
                    else Loose(wait, 0.08f, now);
                    return;

                case ShotStage.Held:
                    if (lost) Play(IdleState, 0.2f, 0f, ShotStage.Waiting);
                    else if (aiming && wait <= 0.05f && !HeldBack()) Loose(wait, 0.04f, now);
                    return;

                case ShotStage.Loosing:
                    if (loosed || now > _shotDue + 0.25f) _shotStage = ShotStage.Waiting;       // the clip plays on: he fetches the next arrow
                    else if (lost && now < _shotDue) Play(IdleState, 0.2f, 0f, ShotStage.Waiting);
                    return;
            }
        }

        /// <summary>A Charged Shot is due: this shot will not leave when its time comes, but wind up.</summary>
        private bool HeldBack() => TheWaningBorder.Abilities.ArcherySkills.HoldsNext(_em, LinkedEntity);

        private void Loose(float wait, float blend, float now)
        {
            _shotDue = now + wait;
            Play(AttackState, blend, Mathf.Max(0f, _shotRelease - wait), ShotStage.Loosing);
        }

        private void Play(int state, float blend, float at, ShotStage stage)
        {
            // He stands: do not wait for the next poll to say so.
            if (_hasIsMoving) SetBoolCached(IsMovingHash, false, ref _vMoving);
            SetAnimRate(1f);
            _animator.CrossFadeInFixedTime(state, blend, 0, at);
            _shotStage = stage;
        }
    }

    /// <summary>
    /// Runs every enabled <see cref="UnitAnimationSync"/> from ONE LateUpdate.
    /// Created on first registration, lives for the session. Order among the
    /// units is irrelevant: each writes only its own Animator.
    /// </summary>
    internal sealed class UnitAnimationTicker : MonoBehaviour
    {
        private static UnitAnimationTicker _instance;
        private static readonly System.Collections.Generic.List<UnitAnimationSync> _all = new();

        /// <summary>Everything a unit tick needs that is the same for every
        /// unit this frame — read once here instead of once per unit (each
        /// Time.* / camera read is a native call).</summary>
        internal struct Frame
        {
            public UnitAnimationSyncConfig Cfg;
            public float Now;
            public float DeltaTime;
            public int FrameCount;
            public bool HaveCamera;
            public Vector3 CameraPos;
            public float VisibilityPad;
            public float OnscreenInterval;
            public float OffscreenInterval;
        }

        internal static void Register(UnitAnimationSync s)
        {
            if (s.TickIndex >= 0) return;
            s.TickIndex = _all.Count;
            _all.Add(s);
            if (_instance == null)
            {
                var go = new GameObject("UnitAnimationTicker");
                go.hideFlags = HideFlags.HideAndDontSave;
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<UnitAnimationTicker>();
            }
        }

        internal static void Unregister(UnitAnimationSync s)
        {
            int i = s.TickIndex;
            if (i < 0 || i >= _all.Count || _all[i] != s) { s.TickIndex = -1; return; }
            int last = _all.Count - 1;
            if (i != last)
            {
                var moved = _all[last];
                _all[i] = moved;
                moved.TickIndex = i;
            }
            _all.RemoveAt(last);
            s.TickIndex = -1;
        }

        void LateUpdate()
        {
            // Guard against the ECS world being disposed (player returned to
            // main menu mid-game); Exists throws ObjectDisposedException if the
            // world is gone. Re-acquired on the next valid frame.
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;

            var cfg = UnitAnimationSync.Cfg;
            var f = new Frame
            {
                Cfg = cfg,
                Now = Time.unscaledTime,
                DeltaTime = Time.deltaTime,
                FrameCount = Time.frameCount,
                VisibilityPad = cfg != null ? cfg.visibilityPad : 8f,
                OnscreenInterval = cfg != null ? cfg.onscreenPollInterval : 0.1f,
                OffscreenInterval = cfg != null ? cfg.offscreenPollInterval : 0.1f,
            };
            f.HaveCamera = ProceduralRigCulling.TryGetCameraPosition(out f.CameraPos);

            // Backwards: a tick that disables its own view swap-removes it.
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                if (i >= _all.Count) continue;
                var s = _all[i];
                if (s == null)
                {
                    // Destroyed without OnDisable (domain teardown): swap-remove.
                    int last = _all.Count - 1;
                    _all[i] = _all[last];
                    if (_all[i] != null) _all[i].TickIndex = i;
                    _all.RemoveAt(last);
                    continue;
                }
                s.Tick(em, in f);
            }
        }
    }
}
