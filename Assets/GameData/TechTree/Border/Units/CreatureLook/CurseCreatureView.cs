// CurseCreatureView.cs
// One creature of the curse as it is seen (docs/Design/Art_Direction.md § 6.13). Sits on the
// root of its view and says, every frame, what the creature is in the middle of: it goes as
// far as it has really got, winds up so that the blow falls when the simulation strikes, comes
// up out of the ground while it is held there (CurseRising), and falls to pieces when it is
// dead. CurseCreatures asks it, mixes the motions and tells it which row of the table is its.
//
// The clocks are the simulation's (AttackCooldown, VeilstingerState, GodsplinterState), the
// motions were made to fit them (tools/blender/curse/motion.py).
//
// Presentation only: it reads the simulation and writes nothing.

using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using TheWaningBorder.Audio;
using TheWaningBorder.Border;
using TheWaningBorder.Core;

namespace TheWaningBorder.Rendering
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed partial class CurseCreatureView : MonoBehaviour
    {
        /// <summary>Which of the three (CurseCreatureArtPass sets it on the prefab).</summary>
        public CurseCreatureKind kind;

        /// <summary>Every one that can be seen: in the fog a view is switched off, and is not among them.</summary>
        internal static readonly List<CurseCreatureView> All = new List<CurseCreatureView>();
        internal static readonly Dictionary<Entity, CurseCreatureView> Of = new Dictionary<Entity, CurseCreatureView>();

        private static readonly int OwnId = Shader.PropertyToID("_Own");
        private static MaterialPropertyBlock _block;

        // Seconds to come into a motion, and to go out of one.
        private const float In = 0.08f, Out = 0.15f;

        private MeshRenderer _drawn;
        private CurseCreatureMoves _moves;
        private CurseCreaturesConfig.Kind _look;
        private bool _bound;
        private float _pace;                            // its own speed, m/s
        private float _high;                            // how tall it was built

        internal Entity Who { get; private set; }
        internal Vector3 At { get; private set; }
        internal int Row { get; private set; }          // of the table, this frame; 0: it is out of sight
        internal bool Dying { get; private set; }
        /// <summary>It has been told what it is.</summary>
        internal bool Ready => _bound;

        /// <summary>How far over its place it ends (m), for what hangs above it: its health bar, the numbers of a hit.</summary>
        public static bool TryTop(Entity e, out float high)
        {
            bool one = Of.TryGetValue(e, out var v) && v != null;
            high = one ? v._high * v.transform.lossyScale.y : 0f;
            return one;
        }

        // How it moves.
        private Vector3 _was;
        private float _wasYaw, _speed, _turning, _goes, _walks, _stands;
        private bool _placed;

        // What it does.
        private CreatureClip _act = CreatureClip.None;
        private float _actAt, _since, _leaves;          // into the motion; since it began; since it was broken off (0: it was not)
        private float _clock, _volley, _dead;
        private int _hp;
        private bool _smashes, _broken;                 // it dies in flight; it is in pieces

        /// <summary>How lately it was hurt, 1 to 0.</summary>
        internal float Hurt { get; private set; }

        private void OnEnable()
        {
            All.Add(this);
            _placed = false;
            if (_bound) Of[Who] = this;
        }

        private void OnDisable()
        {
            All.Remove(this);
            if (_bound && Of.TryGetValue(Who, out var v) && v == this) Of.Remove(Who);
        }

        private bool Bind(EntityManager em, CurseCreatures all)
        {
            if (_bound) return true;
            var link = GetComponent<EntityReference>();
            if (link == null || !em.Exists(link.Entity)) return false;
            Who = link.Entity;
            Of[Who] = this;
            _drawn = GetComponent<MeshRenderer>();
            _moves = all.Moves[(int)kind];
            _look = all.Cfg.kinds[(int)kind];
            _pace = em.HasComponent<MoveSpeed>(Who) ? Mathf.Max(0.5f, em.GetComponentData<MoveSpeed>(Who).Value) : 4f;
            _stands = Random.Range(0f, 30f);            // they do not breathe as one
            _walks = Random.value;
            _hp = em.HasComponent<Health>(Who) ? em.GetComponentData<Health>(Who).Value : 0;
            // What one clicks on was fitted to the box it was built in, legs, horn and all: closer than that.
            if (TryGetComponent<BoxCollider>(out var found) && _look.click.y > 0f)
            {
                float foot = found.center.y - found.size.y * 0.5f;
                found.size = Vector3.Scale(found.size, _look.click);
                found.center = new Vector3(0f, foot + found.size.y * 0.5f, 0f);
            }
            // It reaches out of that box.
            var box = _look.mesh.bounds;
            _high = box.max.y;
            box.Expand(new Vector3(box.size.x * 0.8f + 1f, box.size.y * 1.2f + 1f, box.size.z * 0.8f + 1f));
            _drawn.localBounds = box;
            Bound(em);
            return _bound = true;
        }

        /// <summary>What it is doing now. <paramref name="now"/>: false when nobody could see it, and then it only keeps count.</summary>
        internal void Follow(EntityManager em, CurseCreatures all, float dt)
        {
            if (!Dying && !Bind(em, all)) return;
            var body = transform;
            At = body.position;
            float yaw = body.eulerAngles.y;
            Move(all.Air, yaw, dt);
            Hurt = Mathf.Max(0f, Hurt - dt / 0.35f);

            if (!Dying)
            {
                if (!em.Exists(Who)) return;            // the spawn system tells it when it is over (BeginDeath)
                int hp = em.GetComponentData<Health>(Who).Value;
                if (hp < _hp) Hurt = 1f;
                _hp = hp;
                if (hp <= 0) Die();
                else Watch(em, all, dt);
            }
            if (Dying)
            {
                _dead += dt;
                if (!_broken && (_smashes || _dead >= _look.breaksAt))
                {
                    _broken = true;
                    if (Near) FallsApart(all);
                }
            }
            Act(all, dt);
        }

        private void FallsApart(CurseCreatures all)
        {
            GameSounds.PlayAt(Sfx.CreatureShatters, At);
            if (_smashes) { Smashes(all); return; }
            all.Air.Shatter(At + Vector3.up * (_look.big * 0.7f), _look.big);
            if (kind == CurseCreatureKind.Godsplinter) all.Shake(At, 0.8f);
        }

        /// <summary>Would anybody see what it throws up?</summary>
        private bool Near => ProceduralRigCulling.Visible(At, 8f);

        private void Move(CurseAir air, float yaw, float dt)
        {
            if (!_placed) { _was = At; _wasYaw = yaw; _speed = _turning = 0f; _placed = true; }
            _stands += dt;
            if (dt > 1e-5f)
            {
                float a = 1f - Mathf.Exp(-dt * 14f), far = new Vector2(At.x - _was.x, At.z - _was.z).magnitude / dt;
                _speed += ((far < _pace * 6f ? far : 0f) - _speed) * a;
                _turning += (Mathf.Abs(Mathf.DeltaAngle(_wasYaw, yaw)) * Mathf.Deg2Rad / dt - _turning) * a;
                float step = Mathf.Max(_speed, Mathf.Min(_turning, 9f) * _look.stepsTurning);
                if (step < 0.12f || Dying) step = 0f;
                _goes += (Mathf.Clamp01(step / (_pace * 0.4f)) - _goes) * (1f - Mathf.Exp(-dt * 9f));
                var walk = _moves[CreatureClip.Walk];
                float before = _walks, after = before + dt * step / walk.Round;
                _walks = after % 1f;
                if (_goes > 0.5f && walk.Steps.Length > 0 && Near)
                    foreach (float s in walk.Steps)
                        if ((before < s && after >= s) || after >= 1f + s) air.Tread(transform.TransformPoint(new Vector3(Random.Range(-1.4f, 1.4f), 0f, Random.Range(-1.3f, 1.6f))), 0.5f);
            }
            _was = At;
            _wasYaw = yaw;
        }

        // ─── What it does ─────────────────────────────────────────────────

        private void Begin(CreatureClip act, float at = 0f)
        {
            _act = act;
            _actAt = at;
            _since = _leaves = 0f;
        }

        /// <summary>Whatever it was doing, it does no more.</summary>
        private void Break()
        {
            if (_act != CreatureClip.None && _leaves <= 0f) _leaves = 1e-4f;
        }

        /// <summary>The motion's clock is the simulation's, which goes in ticks: only a real difference moves it.</summary>
        private void Keep(CreatureClip act, float at)
        {
            // What it was at before goes out first, or its limbs would jump.
            if (_act != act && _act != CreatureClip.None) { Break(); return; }
            if (_act != act || _leaves > 0f)
            {
                Begin(act, at);
                if (at >= 0.4f || !Near) return;
                if (act == CreatureClip.Bombard) GameSounds.PlayAt(Sfx.CreatureGathers, At);
                else if (act == CreatureClip.Fly) GameSounds.PlayAt(Sfx.CreatureWings, At);
            }
            else if (Mathf.Abs(_actAt - at) > 0.09f) _actAt = at;
        }

        private void Act(CurseCreatures all, float dt)
        {
            if (_act == CreatureClip.None) return;
            var clip = _moves[_act];
            float was = _actAt;
            _actAt += dt;
            _since += dt;
            if (_leaves > 0f) _leaves += dt;
            else
                for (int i = 0; i < clip.Hits.Length; i++)
                    if (was < clip.Hits[i] && _actAt >= clip.Hits[i] && Near) Struck(all, _act, i);
            if (_actAt >= clip.Seconds || _leaves > Out) _act = CreatureClip.None;
        }

        private float ActWeight()
        {
            float w = CurseAir.Ramp(0f, In, _since) * (1f - CurseAir.Ramp(_moves[_act].Seconds - Out, _moves[_act].Seconds, _actAt));
            return _leaves > 0f ? w * (1f - _leaves / Out) : w;
        }

        internal CreaturePose Pose()
        {
            var p = new CreaturePose
            {
                Kind = (byte)kind, Stands = _stands, Walks = _walks * _moves[CreatureClip.Walk].Seconds, Goes = _goes, Act = CreatureClip.None, Over = CreatureClip.None,
            };
            if (Dying)
            {
                p.Act = End;
                p.ActAt = _dead;
                p.ActWeight = _smashes ? 1f : CurseAir.Ramp(0f, 0.1f, _dead);
                return p;
            }
            if (_rises > 0f)
            {
                float all = _moves[CreatureClip.Rise].Seconds;
                p.Act = CreatureClip.Rise;
                p.ActAt = all - _rises;
                p.ActWeight = CurseAir.Ramp(0f, 0.2f, _rises);
                return p;
            }
            Pose(ref p);
            return p;
        }

        /// <summary>Its row, or 0 where it cannot be seen: another has that row now.</summary>
        internal void Show(int row, float charge, float light)
        {
            if (row == 0 && Row == 0) return;
            Row = row;
            _block ??= new MaterialPropertyBlock();
            _block.SetVector(OwnId, new Vector4(row, charge, light, 0f));
            _drawn.SetPropertyBlock(_block);
        }

        // ─── Its beginning and its end ────────────────────────────────────

        private float _rises;                           // seconds until it is out of the ground
        private bool _hatched;

        private void Rise(EntityManager em, CurseCreatures all, float dt)
        {
            float left = em.HasComponent<CurseRising>(Who) ? em.GetComponentData<CurseRising>(Who).Left : 0f;
            if (left > 0f && !_hatched)
            {
                _hatched = true;
                // Seen from the start: only then does the ground break open before one's eyes.
                if (left > _moves[CreatureClip.Rise].Seconds - 0.5f && Near) all.Hatch(this, _look.big);
            }
            // In ticks again: it goes on by itself in between.
            float mine = Mathf.Max(0f, _rises - dt);
            _rises = _rises > 0f && Mathf.Abs(mine - left) < 0.09f ? mine : left;
        }

        private CreatureClip End => _smashes ? CreatureClip.Smash : CreatureClip.Die;

        private void Die()
        {
            Dying = true;
            _smashes = _act == CreatureClip.Fly && _actAt >= GodsplinterCombatSystem.FlightLeaves - 0.05f;
            Hurt = 0f;
            _dead = 0f;
            _rises = 0f;
            var box = _drawn.localBounds;
            box.Expand(6f);
            _drawn.localBounds = box;
        }

        /// <summary>Its entity is gone; what is left of it is this view's to end (PresentationSpawnSystem).</summary>
        public void BeginDeath()
        {
            if (!_bound || !isActiveAndEnabled) { Destroy(gameObject); return; }
            if (Of.TryGetValue(Who, out var v) && v == this) Of.Remove(Who);
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
            if (!Dying) Die();
            Destroy(gameObject, Mathf.Max(0.05f, _moves[End].Seconds - _dead));
        }
    }
}
