// CleanseWardVfx.cs
// The Cleansing Ward on screen (Territory_Claims.md §6.9.7):
//   * CleanseWardVisual builds the ward's view from the prefab on
//     CleanseWardSystem.asset (PresentationSpawnSystem's authored branch, and
//     the ghost under the cursor), with a plain stone-and-crystal stand-in when
//     the slot is empty;
//   * CleansePulseSignals tells where a Cleanse Pulse has landed.
// How a ward's pulse and a Cleanse Pulse look and sound is WardPulseVfx's
// (Sects/Shared/LitharchWards).
// Presentation only: nothing here is read by the simulation.

using System.Collections.Generic;
using UnityEngine;
using TheWaningBorder.Border;

namespace TheWaningBorder.Rendering
{
    public static class CleanseWardVisual
    {
        public static GameObject Build()
        {
            var cfg = CleanseWardSystemConfig.I;
            if (cfg != null && cfg.wardPrefab != null)
            {
                var go = Object.Instantiate(cfg.wardPrefab);
                go.name = "CleanseWard";
                go.SetActive(true);
                return go;
            }
            // No art bound yet (a data gap, logged once by the config
            // validator): a stone plinth with a crystal on it.
            var root = new GameObject("CleanseWard");
            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plinth.name = "Plinth";
            plinth.transform.SetParent(root.transform, false);
            plinth.transform.localScale = new Vector3(1.4f, 0.6f, 1.4f);
            plinth.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            var crystal = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            crystal.name = "Crystal";
            crystal.transform.SetParent(root.transform, false);
            crystal.transform.localScale = new Vector3(0.5f, 0.9f, 0.5f);
            crystal.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            var r = crystal.GetComponent<Renderer>();
            if (r != null)
            {
                r.material.color = new Color(0.75f, 0.95f, 1f);
                if (r.material.HasProperty("_EmissionColor"))
                {
                    r.material.EnableKeyword("_EMISSION");
                    r.material.SetColor("_EmissionColor", new Color(0.6f, 0.9f, 1f) * 2f);
                }
            }
            foreach (var c in root.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            return root;
        }
    }

    /// <summary>
    /// A Cleanse Pulse has no entity for the presentation to poll, so its one
    /// wave is posted here by the executor and drained by WardPulseVfx.
    /// Presentation only: nothing the simulation reads.
    /// </summary>
    public static class CleansePulseSignals
    {
        private const int Cap = 16;
        private static readonly Queue<(Vector3 At, float Radius, float Falloff)> Pending = new();

        public static void Post(Unity.Mathematics.float3 at, float radius, float falloff)
        {
            if (Pending.Count >= Cap) Pending.Dequeue();   // headless: nobody drains
            Pending.Enqueue((new Vector3(at.x, at.y, at.z), radius, falloff));
        }

        public static bool TryTake(out Vector3 at, out float radius, out float falloff)
        {
            at = default; radius = 0f; falloff = 0f;
            if (Pending.Count == 0) return false;
            (at, radius, falloff) = Pending.Dequeue();
            return true;
        }
    }
}
