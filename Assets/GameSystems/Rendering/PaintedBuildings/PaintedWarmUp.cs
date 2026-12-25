// PaintedWarmUp.cs
// Draws a painted building breaking, going up, burning and smoking once, out of
// sight, while the match is loading (BuildingPrefabPrewarm), so that none of its
// shaders is met for the first time in the middle of a fight
// (docs/Design/Art_Direction.md § 6.8). The smallest building stands in for all.

using System.Collections;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public static class PaintedWarmUp
    {
        private const string Smallest = "lookout";
        private const float Patience = 6f;                  // seconds, then the loading goes on without it

        public static IEnumerator Run(Camera camera, Vector3 place, int layer)
        {
            var cfg = PaintedBuildingArt.Config;
            if (cfg == null) yield break;
            PaintedBuildingClip falls = PaintedBuildingClip.Take(Smallest + "_fall"), rises = PaintedBuildingClip.Take(Smallest + "_build");
            float until = Time.realtimeSinceStartup + Patience;
            while (Time.realtimeSinceStartup < until && (Waits(falls) | Waits(rises))) yield return null;

            var stage = new GameObject("Painted Warm Up");
            stage.transform.position = place;
            PaintedActor fall = null, rise = null;
            if (falls.Now == PaintedBuildingClip.State.Ready)
            {
                var f = new PaintedBuildingFall(stage.transform, layer, falls, cfg, PaintedBuildingArt.Land.Forest);
                f.Jump(PaintedBuildingFall.Damaged);
                f.Draw(null, 1f, false, new Vector4(0f, 0f, 0f, 1f));
                fall = f;
            }
            if (rises.Now == PaintedBuildingClip.State.Ready)
            {
                var r = new PaintedBuildingRise(stage.transform, layer, rises, cfg, PaintedBuildingArt.Land.Forest, false, 0.5f);
                r.Draw(null, 1f, false, new Vector4(0f, 0f, 0f, 1f));
                rise = r;
            }
            foreach (var material in new[] { cfg.smoke, cfg.flame })
            {
                if (material == null) continue;
                var card = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(card.GetComponent<Collider>());
                card.layer = layer;
                card.transform.SetParent(stage.transform, false);
                card.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            camera.Render();
            yield return null;
            fall?.Destroy();
            rise?.Destroy();
            Object.Destroy(stage);
            falls.Drop();
            rises.Drop();
        }

        private static bool Waits(PaintedBuildingClip clip) => !clip.Poll() && clip.Now == PaintedBuildingClip.State.Loading;
    }
}
