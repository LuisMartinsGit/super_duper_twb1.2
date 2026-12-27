// PaintedBuildingArt.cs
// Which land a painted building stands in, and what lies on it there
// (docs/Design/Art_Direction.md § 6.8). The maps are the resource nodes' table
// (ResourceNodeVisual.asset): a building, a rock and a veilstone seam of one place
// wear the same sand, moss, snow or ash. Presentation only.

using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    public static class PaintedBuildingArt
    {
        /// <summary>The lands of TWBPaintedLands.hlsl. The order is the shader's.</summary>
        public enum Land { Dry, Forest, Winter, Volcano, Savannah }

        /// <summary>What a building at some place wears.</summary>
        public struct Look
        {
            public Land Land;
            /// <summary>Snow over another land, and rain: 0..1.</summary>
            public float Snow, Wet;
        }

        private const float RoundAbout = 5f;                // metres
        private static readonly int LandId = Shader.PropertyToID("_Land"), SnowId = Shader.PropertyToID("_Snow"), WetId = Shader.PropertyToID("_Wet");

        private static PaintedBuildingArtConfig _config;
        /// <summary>The shared materials and limits, or null when the art is not in the project.</summary>
        public static PaintedBuildingArtConfig Config => _config != null ? _config : (_config = ComponentConfig.Find<PaintedBuildingArtConfig>());

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin() => _config = null;

        /// <summary>By the map's row and, on a painted map with two lands, by the ground right there.</summary>
        public static Look At(Vector3 place)
        {
            var look = new Look { Land = Land.Forest };
            var maps = ComponentConfig.Find<ResourceNodeVisualConfig>();
            if (maps == null) return look;
            var node = ResourceNodeArt.At(place, maps);
            switch (node.Land)
            {
                case NodeLand.Savannah: look.Land = Land.Savannah; break;
                case NodeLand.Citadel: look.Land = Land.Dry; break;
                case NodeLand.Volcano: look.Land = Land.Volcano; break;
            }
            // Eight steps are all of it (ResourceNodeArt.Steps). Where it lies in patches, as much as there is round about.
            float amount = 0f;
            for (int i = 0; i < 9; i++)
            {
                var near = ResourceNodeArt.At(place + new Vector3((i % 3 - 1) * RoundAbout, 0f, (i / 3 - 1) * RoundAbout), maps);
                amount += near.Step / 72f;
                if (near.Weather != NodeWeather.Clear) node.Weather = near.Weather;
            }
            if (node.Weather == NodeWeather.Rain) look.Wet = amount;
            if (node.Weather == NodeWeather.Snow)
            {
                // A land under deep snow is painted as such; anywhere else snow lies over what is there.
                if (look.Land == Land.Forest && amount > 0.99f) look.Land = Land.Winter;
                else look.Snow = amount;
            }
            return look;
        }

        private static readonly int StripeId = Shader.PropertyToID("_StripeColor"), GroundPlaneId = Shader.PropertyToID("_GroundPlane");
        private static readonly int PiecesId = Shader.PropertyToID("_Pieces"), BendId = Shader.PropertyToID("_Bend"), OpenId = Shader.PropertyToID("_Open"), GapsId = Shader.PropertyToID("_Gaps"), BeatId = Shader.PropertyToID("_Beat");
        private static readonly int WaveOnId = Shader.PropertyToID("_WaveOn"), AmountId = Shader.PropertyToID("_DissolveAmount"), InvertedId = Shader.PropertyToID("_Inverted");
        private static readonly int[] WaveIds =
        {
            WaveOnId, AmountId, InvertedId, Shader.PropertyToID("_WaveOriginY"), Shader.PropertyToID("_WaveSpan"),
            Shader.PropertyToID("_NoiseScale"), Shader.PropertyToID("_NoiseStrength"), Shader.PropertyToID("_AmountPad"),
        };

        /// <summary>Its owner's colour, the land it stands in, the ground under it, the wall it follows and what is left out of it, from
        /// one painted material to another.</summary>
        public static void CopyWear(Material from, Material to)
        {
            to.SetColor(StripeId, from.GetColor(StripeId));
            to.SetVector(GroundPlaneId, from.GetVector(GroundPlaneId));
            to.SetFloat(LandId, from.GetFloat(LandId));
            to.SetFloat(SnowId, from.GetFloat(SnowId));
            to.SetFloat(WetId, from.GetFloat(WetId));
            to.SetVector(BendId, from.GetVector(BendId));
            to.SetVector(GapsId, from.GetVector(GapsId));
        }

        /// <summary>A level-up passes over it (BuildingDissolveTransition).</summary>
        public static bool Waves(Material worn) => worn != null && worn.HasProperty(WaveOnId) && worn.GetFloat(WaveOnId) > 0.5f;

        public static void CopyWave(Material from, Material to)
        {
            foreach (int id in WaveIds) to.SetFloat(id, from.GetFloat(id));
        }

        /// <summary>How much of a building a level-up has left of it, or brought: 1 when none passes over it.</summary>
        public static float There(Material worn)
        {
            if (!Waves(worn)) return 1f;
            float amount = Mathf.Clamp01(worn.GetFloat(AmountId));
            return worn.GetFloat(InvertedId) > 0.5f ? amount : 1f - amount;
        }

        /// <summary>A material whose shader moves its pieces about: only itself knows where they are (BuildingDissolveTransition).</summary>
        public static bool MovesItself(Material worn)
            => worn != null && (worn.IsKeywordEnabled("_TWB_FALLING") || worn.IsKeywordEnabled("_TWB_CLOTH") || worn.IsKeywordEnabled("_TWB_RISING"));

        /// <summary>What is thrown up there: dust of the building with some of the map's own ground in it, linear.</summary>
        public static Vector3 Stirred(Vector3 building, Land land) => building * 0.58f + Dust(land) * 0.42f;

        public static void SetGround(Material worn, Vector4 plane) => worn.SetVector(GroundPlaneId, plane);
        public static void SetOwner(Material worn, Color owner) => worn.SetColor(StripeId, owner);
        public static void SetBend(Material worn, Vector4 bend) => worn.SetVector(BendId, bend);
        public static void SetDoors(Material worn, float open) => worn.SetFloat(OpenId, open);
        public static void SetGaps(Material worn, Vector4 gaps) => worn.SetVector(GapsId, gaps);
        /// <summary>What its prefab leaves out from the start: the signs of the paths a ritual building may follow.</summary>
        public static Vector4 GapsOf(Material worn) => worn != null && worn.HasProperty(GapsId) ? worn.GetVector(GapsId) : Vector4.zero;
        public static void SetBeat(Material worn, Vector4 beat) => worn.SetVector(BeatId, beat);

        /// <summary>A material of a painted building: its owner's colour is only where it is painted so (WallModuleArt).</summary>
        public static bool IsPainted(Material worn) => worn != null && worn.HasProperty(PiecesId) && worn.HasProperty(StripeId);

        /// <summary>The owner's colour for whatever shows such a material: its own copy of it in a match, a block in the editor.</summary>
        public static void SetOwner(Renderer on, Color owner)
        {
            // While a level-up passes over it the wave's copy is its own: another one would never see the wave end.
            if (Application.isPlaying) { SetOwner(Waves(on.sharedMaterial) ? on.sharedMaterial : on.material, owner); return; }
            var block = new MaterialPropertyBlock();
            on.GetPropertyBlock(block);
            block.SetColor(StripeId, owner);
            on.SetPropertyBlock(block);
        }

        public static void Dress(Material material, in Look look)
        {
            if (material == null) return;
            material.SetFloat(LandId, (float)look.Land);
            material.SetFloat(SnowId, look.Snow);
            material.SetFloat(WetId, look.Wet);
        }

        /// <summary>What is stirred up when something falls there (TWBPB_Dust in TWBPaintedLands.hlsl), linear.</summary>
        public static Vector3 Dust(Land land)
        {
            switch (land)
            {
                case Land.Dry: return new Vector3(0.36f, 0.26f, 0.17f);
                case Land.Winter: return new Vector3(0.44f, 0.48f, 0.56f);
                case Land.Volcano: return new Vector3(0.155f, 0.15f, 0.14f);
                case Land.Savannah: return new Vector3(0.36f, 0.24f, 0.14f);
                default: return new Vector3(0.16f, 0.13f, 0.10f);
            }
        }
    }
}
