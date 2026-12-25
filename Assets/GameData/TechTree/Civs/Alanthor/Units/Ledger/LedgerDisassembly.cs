// LedgerDisassembly.cs
// The Ledger's death, in two beats. It shuts down first: the body sinks, the
// book closes, the glow goes out (LedgerHero starts this while the entity is
// still dying). Only then it comes apart, the pieces fall, and the wreckage is
// cleared by the same CorpseDissolver every other unit uses.
//
// WHY THIS IS CHEAP. The model binds every vertex to exactly ONE bone, each rigid
// part being its own bone, so scattering the BONES is scattering the parts. No
// debris prefab, no second mesh: the skin follows whatever the bones do. They are
// put under a flat scrap root first, because a hierarchy (a shin follows its
// thigh) is exactly what must stop when it falls apart. Each keeps its world
// transform across that, so the mesh does not flinch.
//
// The pieces are LedgerHero.parts, boxes measured on the mesh, dropped as plain
// rigidbodies that meet the ground and nothing else: not each other (they start
// out overlapping, and would burst), not the click boxes of living units.
//
// Presentation only. It runs after the ECS entity is already gone, so nothing
// here touches simulation state or needs to be deterministic.

using System.Collections;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed class LedgerDisassembly : MonoBehaviour
    {
        private const float ShutDownSeconds = 1.15f, ShutDown = 0.08f;
        private const float SettleSeconds = 3.2f;
        /// <summary>Seconds the wreckage lies there before it dissolves.</summary>
        private const float LingerSeconds = 8f;
        private const float Outward = 1.7f, Up = 1.9f, Spin = 3.2f;
        /// <summary>Pieces from this many cubic metres up are heavy: they drop where they are.</summary>
        private const float HeavyVolume = 0.35f;
        private const float ThinnestBox = 0.05f;

        private bool _started;

        /// <summary>
        /// Take the corpse over. Called by PresentationSpawnSystem when the
        /// entity is destroyed; idempotent, mirroring CorpseDissolver.
        /// </summary>
        public void BeginDeath()
        {
            if (_started) return;
            _started = true;

            foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;
            var hero = GetComponent<LedgerHero>();

            // Same fog guard CorpseDissolver carries: a coroutine cannot start
            // on an inactive GameObject, and the entity is already gone so
            // nothing will ever reactivate it.
            if (hero == null || !gameObject.activeInHierarchy)
            {
                Destroy(gameObject);
                return;
            }
            hero.enabled = false;   // it would go on posing the rig
            StartCoroutine(ShutDownThenBreak(hero));
        }

        private IEnumerator ShutDownThenBreak(LedgerHero hero)
        {
            var rig = hero.GetComponent<LedgerRig>();
            rig.autoUpdate = true;
            rig.operate = 0f;
            rig.power = 0f;
            for (float t = 0f; t < ShutDownSeconds && rig.PowerNow > ShutDown; t += Time.deltaTime) yield return null;
            rig.autoUpdate = false;

            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.updateWhenOffscreen = true;   // the pieces leave the authored bounds

            var scrap = new GameObject("Wreckage").transform;
            scrap.SetParent(transform, true);
            // All of them first: detaching as we go would drag children along.
            for (int i = 0; i < hero.parts.Length; i++)
                if (hero.parts[i].bone != null) hero.parts[i].bone.SetParent(scrap, true);

            int ground = LayerMask.GetMask("Ground");
            var terrain = Terrain.activeTerrain;
            if (terrain != null) ground |= 1 << terrain.gameObject.layer;

            Vector3 centre = transform.position;
            var bodies = new Rigidbody[hero.parts.Length];
            for (int i = 0; i < hero.parts.Length; i++)
            {
                var part = hero.parts[i];
                if (part.bone == null) continue;

                var go = part.bone.gameObject;
                go.layer = LayerMask.NameToLayer("Ignore Raycast");   // the wreck is not something to click
                var box = go.AddComponent<BoxCollider>();
                box.center = part.centre;
                box.size = Vector3.Max(part.size, Vector3.one * ThinnestBox);
                box.excludeLayers = ~ground;
                box.includeLayers = ground;

                float volume = box.size.x * box.size.y * box.size.z;
                float light = 1f - Mathf.Clamp01(volume / HeavyVolume);
                var body = go.AddComponent<Rigidbody>();
                body.mass = Mathf.Max(0.2f, volume * 40f);
                body.interpolation = RigidbodyInterpolation.Interpolate;

                Vector3 outward = part.bone.TransformPoint(part.centre) - centre;
                outward.y = 0f;
                outward = outward.sqrMagnitude > 1e-4f ? outward.normalized : Random.insideUnitSphere;
                body.AddForce(outward * (Outward * Random.Range(0.2f, 1f) * light)
                            + Vector3.up * (Up * Random.Range(0.3f, 1f) * light), ForceMode.VelocityChange);
                body.AddTorque(Random.insideUnitSphere * (Spin * (0.25f + light)), ForceMode.VelocityChange);
                bodies[i] = body;
            }

            yield return new WaitForSeconds(SettleSeconds);
            // CorpseDissolver switches colliders off; without this the wreck would then fall through the map.
            foreach (var body in bodies) if (body != null) body.isKinematic = true;

            if (!TryGetComponent<CorpseDissolver>(out var dissolver)) dissolver = gameObject.AddComponent<CorpseDissolver>();
            dissolver.LingerSeconds = LingerSeconds;
            dissolver.BeginDeath();
        }
    }
}
