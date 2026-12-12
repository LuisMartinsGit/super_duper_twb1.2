// WallPieceArtSO.cs
// ONE PALISADE PIECE (docs/Design/Art_Direction.md § 13, 2026-10-21). Each
// lives in its own folder beside its .blend and .fbx, and nothing else:
//
//   Age0/Buildings/Palisade/Lvl0/<Piece>/               the palisade, level 0
//
// The stone wall (levels 1-3) no longer uses these: since 2026-12-08 each of
// its levels is ONE WallLevelDefSO (StoneWall/Wall_Lvl1..3.asset) with a slot
// per part. WallModuleArt.asset lists these pieces (Waning Border > Art > Bind
// Building Art fills the list and each SO's prefab from its folder's FBX);
// WallModuleArt.TierPrefab picks by part and level.

using UnityEngine;

namespace TheWaningBorder.Rendering
{
    [CreateAssetMenu(menuName = "Waning Border/Walls/Wall Piece Art", fileName = "WallPiece")]
    public sealed class WallPieceArtSO : ScriptableObject
    {
        /// <summary>Which wall part this is.</summary>
        public WallModuleArt.WallPart part;
        /// <summary>The wall level it is drawn at: 0 palisade, 1 Stone,
        /// 2 Battlemented, 3 Shielded.</summary>
        public int level;
        /// <summary>The model: the FBX in this SO's own folder.</summary>
        public GameObject prefab;
    }
}
