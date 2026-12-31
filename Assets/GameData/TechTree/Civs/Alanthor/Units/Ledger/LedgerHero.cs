// LedgerHero.cs
// What the Ledger's body does in a match. LedgerRig knows how to walk, work the
// holographic screen, fold up and shut down; this reads the entity and tells it
// when:
//   facing          the simulation's own rotation (the way it travels, the enemy
//                   it fights), or the building while it works on one
//   the screen      while an ability is being cast (Automate Facility)
//   folded shut     while it takes reduced damage (Iron Frame): the covers close
//                   round the crystal
//   player colour   the owner's, and the new owner's if that changes
//   waking up       once, when it is built
//   shutting down   when its health runs out, in the two seconds before the entity
//                   goes; LedgerDisassembly then breaks it up
//
// Presentation only: it reads the simulation and writes nothing back.

using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Rendering
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LedgerRig))]
    [DefaultExecutionOrder(190)]   // before LedgerRig (200), which poses from what this sets
    public sealed class LedgerHero : MonoBehaviour, IBarHeight
    {
        // The model at scale 1, in metres.
        private const float Height = 4.5f;                                          // over the page tips, where its bar goes
        private static readonly Vector3 ClickCentre = new Vector3(0f, 2.1f, 0f);
        private static readonly Vector3 ClickSize = new Vector3(2.6f, 4.2f, 2.6f);  // the body and arms, not the span of the legs
        private const float FootReach = 1.3f;                                       // a foot looks no further up or down than this

        /// <summary>As PresentationSpawnSystem.WallWalkLiftThreshold: a root this far over the ground stands on a wall-walk.</summary>
        private const float WallWalkLift = 0.75f;
        private const float OffscreenPad = 7f;
        /// <summary>A view first seen later than this was hidden by the fog, not just built.</summary>
        private const float JustBuiltSeconds = 0.5f;

        /// <summary>One piece it falls into: a bone with everything below it that is not a piece itself,
        /// and the box round its geometry in that bone's space.</summary>
        [System.Serializable]
        public struct Part { public Transform bone; public Vector3 centre, size; }

        /// <summary>Measured on the mesh by LedgerHeroAuthor, used by LedgerDisassembly.</summary>
        [HideInInspector] public Part[] parts = System.Array.Empty<Part>();

        private LedgerRig _rig;
        private EntityReference _link;
        private Faction _owner;
        private bool _coloured, _offscreen, _onWallWalk;
        private float _builtAt;

        /// <summary>World height of its health bar: over the open book. The common one, set for a man, would cross its middle.</summary>
        public float BarHeight => transform.position.y + Height * transform.lossyScale.y;

        private void Awake()
        {
            _rig = GetComponent<LedgerRig>();
            _rig.GroundHeight = GroundUnder;
            _builtAt = Time.time;
        }

        private void Start()
        {
            // The spawn system wraps the click box round the renderers, whose bounds leave
            // room for every step and gesture: that box would swallow clicks meant for the
            // soldiers beside it.
            if (TryGetComponent<BoxCollider>(out var box)) { box.center = ClickCentre; box.size = ClickSize; }

            if (Time.time - _builtAt > JustBuiltSeconds) return;
            _rig.power = 0f;
            _rig.ResetPose(transform.position, transform.eulerAngles.y);
            _rig.power = 1f;
        }

        private void LateUpdate()
        {
            Vector3 at = transform.position;
            if (!ProceduralRigCulling.Visible(at, OffscreenPad))
            {
                _offscreen = true;
                _rig.autoUpdate = false;   // holds its last pose, as every procedural rig does
                return;
            }

            _onWallWalk = at.y - TerrainUtility.GetSurfaceHeight(at.x, at.z, at.y) > WallWalkLift;
            _rig.useLookAngle = true;
            _rig.lookAngle = transform.eulerAngles.y;
            _rig.autoUpdate = true;
            ReadEntity(at);

            if (!_offscreen) return;
            _offscreen = false;            // back in view: stand where the root is now, without running there
            _rig.ResetPose(at, transform.eulerAngles.y);
        }

        private void ReadEntity(Vector3 at)
        {
            // Linked by the spawn system after this component woke.
            if (_link == null && !TryGetComponent(out _link)) return;
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;
            var e = _link.Entity;
            if (e == Entity.Null || !em.Exists(e)) return;

            if (em.HasComponent<FactionTag>(e))
            {
                var owner = em.GetComponentData<FactionTag>(e).Value;
                if (!_coloured || owner != _owner)
                {
                    _coloured = true;
                    _owner = owner;
                    _rig.SetPlayerColour(FactionColors.Get(owner));
                }
            }

            if (TransientState.Active<DeathAnimationState>(em, e))
            {
                _rig.power = _rig.operate = 0f;   // it still stands, and turns no more
                return;
            }

            bool shielded = false;
            if (TransientState.Active<SpellBuff>(em, e))
            {
                float taken = em.GetComponentData<SpellBuff>(e).DamageTakenMultiplier;   // 0 means no effect
                shielded = taken > 0f && taken < 1f;
            }

            bool casting = TransientState.Active<AbilityCastState>(em, e);
            if (casting)
            {
                var target = em.GetComponentData<AbilityCastState>(e).Target;
                if (target != Entity.Null && target != e && em.Exists(target) && em.HasComponent<LocalTransform>(target))
                {
                    Vector3 to = (Vector3)em.GetComponentData<LocalTransform>(target).Position - at;
                    if (to.x * to.x + to.z * to.z > 0.01f) _rig.lookAngle = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                }
            }

            _rig.fold = shielded ? 1f : 0f;
            _rig.operate = casting && !shielded ? 1f : 0f;   // the screen hangs where the covers close
        }

        private float GroundUnder(Vector3 foot)
        {
            float y = transform.position.y;
            if (_onWallWalk) return y;
            float reach = FootReach * transform.lossyScale.y;
            return Mathf.Clamp(TerrainUtility.GetSurfaceHeight(foot.x, foot.z, y), y - reach, y + reach);
        }
    }
}
