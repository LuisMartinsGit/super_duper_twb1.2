using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// Tunables for <see cref="FarmCropField"/> — the crops on a Farm's ring and
    /// the tilled ground under them (docs/Design/Age_1_Alanthor.md § The Farm,
    /// "The field's look"). The asset is FarmCropField.asset, beside
    /// FarmCropField.cs. No field initialisers: the values live in the asset.
    /// WHAT grows, and its paint, is each land's own (<see cref="FarmFieldSet"/>);
    /// the field's GEOMETRY (where the ring is) is FarmRing's, read from Farm.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Farm Crop Field",
                     fileName = "FarmCropField")]
    public sealed class FarmCropFieldConfig : ScriptableObject, IComponentConfig
    {
        // -- Rows (FarmFieldLayout) --
        /// <summary>From ridge to ridge, metres. The soil is painted for 1.</summary>
        public float rowSpacing;
        /// <summary>From a channel to the first row beside it, metres.</summary>
        public float firstRow;
        /// <summary>From a channel to where the rows it feeds begin, metres.</summary>
        public float rowGap;
        /// <summary>A plant's size, times its mesh.</summary>
        public float sizeMin;
        public float sizeMax;
        /// <summary>Plants stop this far inside the ring's outer circle, metres, and that much of it is ragged.</summary>
        public float rimInset;
        public float rimRagged;
        /// <summary>Plants keep this far from a building, a node or impassable ground, metres.</summary>
        public float obstacleGap;

        // -- The mill's water: where its sluices are (tools/blender/painted_buildings/economy/farm.py, SLUICE) --
        /// <summary>The channels to the front and to the left lie this far off the Farm's middle, metres.</summary>
        public float sluiceNear;
        /// <summary>The channels to the back and to the right.</summary>
        public float sluiceFar;
        /// <summary>A channel begins this far out from the Farm's middle, metres: at the foot of its walls.</summary>
        public float sluiceStart;
        /// <summary>A channel ends this far inside the ring's outer circle, metres.</summary>
        public float channelStop;

        // -- Growth --
        /// <summary>Seconds from bare soil to ripe with nobody in the Farm.</summary>
        public float growSeconds;
        /// <summary>A full Farm grows (1 + this) times as fast; scales with Workers inside.</summary>
        public float workerGrowthBonus;
        /// <summary>Share of a plant's height and width a sprout has at growth 0.</summary>
        public float sproutHeight;
        public float sproutWidth;
        /// <summary>Growth at which the green starts to turn ripe.</summary>
        public float ripenStart;
        /// <summary>A finished Farm's field opens in this many seconds; when the Farm falls it withers and closes in these.</summary>
        public float appearSeconds;
        public float vanishSeconds;

        // -- Look --
        /// <summary>Brightness from plant to plant, ± share.</summary>
        public float variation;
        /// <summary>Sunlight through the leaves when the sun is behind them.</summary>
        public float backlight;
        /// <summary>Light that reaches the foot of the rows, 0..1.</summary>
        public float footShade;

        // -- Wind (the gusts are those of the tall grass: TWBSavannahLook.hlsl) --
        public Vector3 windDirection;
        /// <summary>How fast a gust travels, metres a second, and how wide it is, metres.</summary>
        public float windSpeed;
        public float gustSize;
        /// <summary>How far downwind the tip of a plant one metre high rests, metres.</summary>
        public float restingLean;
        /// <summary>How far a gust tips a plant, and how much it trembles, degrees.</summary>
        public float sway;
        public float flutter;

        // -- Roads (the road mask's coverage where plants start / stop) --
        public float roadCutLow;
        public float roadCutHigh;

        // -- Feet (FarmCropField.Feet.cs) --
        /// <summary>Round a unit the crop lies flat up to here and stands again from there, metres.</summary>
        public float footFlat;
        public float footReach;
        /// <summary>It takes this long to rise again, seconds.</summary>
        public float riseSeconds;

        // -- Cost --
        /// <summary>From this camera distance on the plants' light versions are drawn, metres.</summary>
        public float farDistance;
        public bool castShadows;
        /// <summary>Seconds between checks for a changed blocked set around each Farm.</summary>
        public float rebuildInterval;

        // -- Soil --
        /// <summary>Soil mesh grid step, metres.</summary>
        public float soilGridMeters;
        /// <summary>The soil mesh floats this far above the terrain, metres.</summary>
        public float soilLift;
    }
}
