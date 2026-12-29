using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// The edge of the world: the cliffs a map's ground breaks off in, the falls its
    /// rivers leave by, and the sea that goes on (docs/Design/Sky_And_Weather.md § 2).
    /// The asset is WorldEdge.asset, beside WorldEdge.cs; no field initialisers.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/World Edge", fileName = "WorldEdge")]
    public sealed class WorldEdgeConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>TWB/World Edge. Referenced here so it ships in the build.</summary>
        public Shader shader;
        /// <summary>How deep under the mist the cliff goes on (m).</summary>
        public float under;
        /// <summary>How far the cliff leans out at its foot (m).</summary>
        public float leansOut;
        /// <summary>The painted rock it shows (tools/sky/edge_rock.py), the metres one picture of it covers, and how deep its relief is (1 = as painted).</summary>
        public Texture2D face;
        public float faceMetres;
        public float relief;
        /// <summary>Metres a second a river falls over the edge, and how far before the foot of the cliff it comes down.</summary>
        public float fallSpeed;
        public float fallBefore;
        /// <summary>Metres the open sea goes on past the edge.</summary>
        public float seaReach;
    }
}
