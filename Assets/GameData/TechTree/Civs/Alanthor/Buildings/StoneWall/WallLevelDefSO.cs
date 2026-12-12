// WallLevelDefSO.cs
// ONE STONE WALL LEVEL, complete (2026-12-08): the level's numbers (it IS the
// wall's BuildingLevelDefSO — Wall_Lvl1..3.asset, buildingId Alanthor_Wall)
// and every part's prefab at that level, in one asset:
//
//   Wall_Lvl1   hub, segment, gate, tower
//   Wall_Lvl2   + ballista mount
//   Wall_Lvl3   + trebuchet mount
//
// Replaces the one-SO-per-piece WallPieceArtSO under StoneWall/Lvl<N>/<Piece>/
// (the prefabs stay in those folders). WallModuleArt.asset lists the three in
// `stoneLevels`; WallModuleArt.TierPrefab reads them for levels 1-3. The
// palisade (level 0) keeps its WallPieceArtSOs, a culture's own set its
// cultureSets entry. An empty slot draws nothing at that level and is logged.

using UnityEngine;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.Data
{
    [CreateAssetMenu(fileName = "Wall_Lvl", menuName = "Waning Border/Walls/Wall Level Def", order = 3)]
    public sealed class WallLevelDefSO : BuildingLevelDefSO
    {
        [Header("Wall parts at this level")]
        public GameObject hub;
        public GameObject segment;
        public GameObject gate;
        public GameObject tower;
        [Tooltip("From wall level 2.")]
        public GameObject ballistaMount;
        [Tooltip("From wall level 3.")]
        public GameObject trebuchetMount;

        /// <summary>The prefab in <paramref name="part"/>'s slot; null when empty.</summary>
        public GameObject Part(WallModuleArt.WallPart part) => part switch
        {
            WallModuleArt.WallPart.Curtain => segment,
            WallModuleArt.WallPart.Hub => hub,
            WallModuleArt.WallPart.Gate => gate,
            WallModuleArt.WallPart.Tower => tower,
            WallModuleArt.WallPart.BallistaMount => ballistaMount,
            _ => trebuchetMount,
        };
    }
}
