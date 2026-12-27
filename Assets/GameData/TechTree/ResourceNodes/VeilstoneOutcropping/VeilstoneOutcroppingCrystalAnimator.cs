// VeilstoneOutcroppingCrystalAnimator.cs
// Per-outcropping visual driver. Sits on the root of the instantiated
// P_VeilstoneOutcropping_Gem* GameObject. The cluster shows no animation during mining —
// it's "chipped away" implicitly as the patch loses nodes one by one. The
// only visual event is the full shatter when this node hits 0 veilstone.
//
// Death-handoff:
//   PresentationSpawnSystem.CleanupDestroyedEntities() checks for this
//   component before destroying the view; if present, it calls
//   BeginDeath() and the animator owns final cleanup (the asset's debris
//   pieces are not parented to this GO, so they survive past Destroy()).
//   On a painted node (ResourceNodeVisual, CursedNodeVisual) it only passes that on.

using System.Collections;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    [DisallowMultipleComponent]
    public sealed class VeilstoneOutcroppingCrystalAnimator : MonoBehaviour
    {
        [SerializeField] private VeilstoneOutcroppingOreNode _oreNode;

        private bool _dying;

        private void Awake()
        {
            if (_oreNode == null) _oreNode = GetComponentInChildren<VeilstoneOutcroppingOreNode>();
        }

        private void Start()
        {
            // MiningNodeAudio.Awake forces spatialBlend=1 (3D) with a
            // logarithmic rolloff from MinDistance=1 — at the RTS camera's
            // typical 15–30 m distance the shatter clip drops to inaudible.
            // Pull it back to 2D so the depletion shatter always carries.
            // Start runs after every Awake, so this override survives.
            var src = GetComponent<AudioSource>();
            if (src != null)
            {
                src.spatialBlend = 0f;
                src.volume = 1f;
            }
        }

        /// <summary>
        /// Called by PresentationSpawnSystem on ECS entity destruction.
        /// Spawns the asset's debris pieces and schedules our own destroy.
        /// </summary>
        public void BeginDeath()
        {
            if (_dying) return;
            _dying = true;

            // A painted node sinks into its ground instead, and does the rest itself.
            if (TryGetComponent<ResourceNodeVisual>(out var painted)) { painted.Collapse(); return; }
            // And what the curse made of one falls to pieces.
            if (TryGetComponent<CursedNodeVisual>(out var cursed)) { cursed.Gone(); return; }

            // Fog-hidden views are deactivated; StartCoroutine on an inactive
            // GameObject throws and the view would leak. A shatter no one can
            // see (and whose 2D audio would leak intel) is skipped entirely.
            if (!gameObject.activeInHierarchy)
            {
                Destroy(gameObject);
                return;
            }

            if (_oreNode != null) _oreNode.Shatter();

            StartCoroutine(DestroyAfterShatter());
        }

        private IEnumerator DestroyAfterShatter()
        {
            // Give the shatter SFX one frame to register; debris pieces
            // are spawned un-parented so they outlive this GameObject.
            yield return null;
            Destroy(gameObject);
        }
    }
}
