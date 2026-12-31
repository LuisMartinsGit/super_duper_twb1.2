// GuildmasterGoldConfig.cs
// The gold that comes and goes about the Guildmaster, as it is drawn (docs/Design/
// Art_Direction.md § 6.16). The asset is GuildmasterGold.asset, beside GuildmasterGold.cs;
// GuildmasterHeroAuthor fills in the art. How far and how long his skills reach is not
// here but on their cards. No field initialisers.

using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Guildmaster Gold", fileName = "GuildmasterGold")]
    public sealed class GuildmasterGoldConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>A coin that lies flat and a cube, each a metre large, with his own paint.</summary>
        public Mesh coin, cube;
        public Material coinPaint, cubePaint;
        /// <summary>The light in the air, and what of it lies on the ground (TWBCurseLight.shader).</summary>
        public Material light, ground;

        /// <summary>What gold shines in, and the light of his machine.</summary>
        public Color shine, aether;
        /// <summary>How strong that light is (0: none).</summary>
        public float glints, rings;

        // ── a handful of coins ──

        public int coins;
        /// <summary>Metres across: larger than a coin is, or nobody would see one from up there.</summary>
        public float coinSize;
        /// <summary>How high they fly over the straight way, metres.</summary>
        public float coinArc;
        /// <summary>How far apart they come down, metres from the middle.</summary>
        public float coinSpread;
        /// <summary>The coin over whoever goes for them, or has been bought: metres across, and over his head.</summary>
        public float headCoin, overHead;

        // ── small cubes ──

        /// <summary>Metres a side.</summary>
        public float cubeSize;
        /// <summary>Seconds one flies.</summary>
        public float cubeSeconds;
        /// <summary>How high it flies over the straight way, metres.</summary>
        public float cubeArc;
        /// <summary>A death that pays so much (all resources together) sends one cube, at least cubesLeast, at most cubesMost.</summary>
        public float payForCube;
        public int cubesLeast, cubesMost;
        /// <summary>Cubes for everybody he buys.</summary>
        public int cubesToBuy;
    }
}
