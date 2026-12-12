using UnityEngine;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Data;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// The authored wall art. The palisade (level 0) is one
    /// <see cref="WallPieceArtSO"/> per part (Age0/Buildings/Palisade/Lvl0/);
    /// the stone wall is one <see cref="WallLevelDefSO"/> per level, 1 Stone,
    /// 2 Battlemented, 3 Shielded (Civs/Alanthor/Buildings/StoneWall/
    /// Wall_Lvl1..3.asset), each holding every part's prefab at that level.
    /// The asset is WallModuleArt.asset, beside WallModuleArt.cs. A part with
    /// no prefab at a level draws nothing and is logged.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Rendering/WallModuleArt",
                     fileName = "WallModuleArt")]
    public sealed class WallModuleArtConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>The palisade's pieces (level 0); Bind Building Art fills the list.</summary>
        public WallPieceArtSO[] pieces;

        /// <summary>The stone wall, one complete set per level (Wall_Lvl1..3).</summary>
        public WallLevelDefSO[] stoneLevels;

        /// <summary>
        /// A CULTURE's own wall set, used in place of the level ladder above
        /// from wall level 1 up (the palisade, level 0, stays shared). One
        /// prefab per part: a culture whose wall has no further levels (the
        /// Feraldis sturdy log wall, docs/Design/Age_1_Feraldis.md) needs
        /// exactly one look. An empty slot falls back to the level ladder.
        /// Authored by Waning Border > Art > Author Feraldis Kit Art.
        /// </summary>
        [System.Serializable]
        public sealed class CultureSet
        {
            /// <summary>Cultures.Runai / Alanthor / Feraldis.</summary>
            public byte culture;
            public GameObject curtain;
            public GameObject hub;
            public GameObject gate;
            public GameObject tower;
            public GameObject ballistaMount;
            public GameObject trebuchetMount;
        }

        /// <summary>Per-culture wall sets (see <see cref="CultureSet"/>).</summary>
        public CultureSet[] cultureSets;
    }
}
