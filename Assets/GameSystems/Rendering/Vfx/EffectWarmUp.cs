// EffectWarmUp.cs
// The materials the effects make in code, handed to the loading screen
// (BuildingPrefabPrewarm) so that it draws each once before the match does:
// dust and debris of buildings, thrown torches, arrow trails, the sparkle of a
// trained unit, the skills' particles, corpses fading, the curse's motes, the
// procedural buildings' two base materials, the painted buildings' own, the
// pulse of a Litharch's ward, and what every ground decal is a copy of.
//
// Each owner keeps its maker private and has a WarmUp of its own; this only
// calls them. An effect added later needs one line here, or it is drawn for
// the first time in the match.
//
// Not here: what stands in the scene with its materials on a renderer, active
// or not (the projectile templates). The loading screen finds those itself.
// And UnitVisualOverlaySystem's bars: they are drawn instanced, which is
// another shader variant than a stand-in renderer asks for. (So are the unit
// skills' shapes, and those the loading screen draws that way: SkillLight.WarmUp.)
//
// Presentation only.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TheWaningBorder.Rendering
{
    public static class EffectWarmUp
    {
        /// <summary>
        /// <paramref name="meshed"/>: drawn on a mesh. <paramref name="projected"/>: decals, drawn by a projector
        /// (<see cref="Projector"/>). <paramref name="owned"/>: made only for this, the caller destroys them after
        /// drawing. Nulls may be among them.
        /// </summary>
        public static void Collect(List<Material> meshed, List<Material> projected, List<Material> owned)
        {
            BuildingEffectSystem.WarmUp(meshed);
            UnitTrainedSparkle.WarmUp(meshed);
            ArrowTrailTiers.WarmUp(meshed);
            ProceduralBorderParticleGenerator.WarmUp(meshed);
            UnitSkillVfx.WarmUp(meshed, projected);
            ProjectileVisualSystem.WarmUp(meshed);
            meshed.Add(CorpseDissolver.WarmUpMaster());
            meshed.Add(ProceduralMaterialHelper.BaseLit);
            meshed.Add(ProceduralMaterialHelper.BaseLitEmissive);

            var torches = Object.FindFirstObjectByType<TorchThrowVisual>(FindObjectsInactive.Include);
            if (torches != null) torches.WarmUp(meshed);

            var painted = PaintedBuildingArt.Config;
            if (painted != null)
            {
                meshed.Add(painted.standing);
                meshed.Add(painted.falling);
                meshed.Add(painted.cloth);
                meshed.Add(painted.rising);
                meshed.Add(painted.flame);
                meshed.Add(painted.smoke);
                meshed.Add(painted.footing);
            }

            WardPulseVfx.WarmUp(meshed, projected);
            CurseCreatures.WarmUp(meshed);
            projected.Add(GroundDecals.WarmUpSource());
        }

        /// <summary>A decal projector with this material, a metre across, under <paramref name="parent"/>.</summary>
        public static GameObject Projector(Material material, Transform parent, int layer)
        {
            var go = new GameObject("Warm Decal") { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var projector = go.AddComponent<DecalProjector>();
            projector.material = material;
            projector.size = Vector3.one;
            return go;
        }
    }
}
