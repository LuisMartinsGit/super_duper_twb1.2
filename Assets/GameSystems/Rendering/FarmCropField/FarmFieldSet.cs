// FarmFieldSet.cs
// What one land grows on an Alanthor Farm's field and the earth it grows in
// (docs/Design/Age_1_Alanthor.md § The Farm, "The field's look"). Lives in
// Resources/FarmFields/<Land>.asset and is loaded with the first field of a map
// that lies in that land; the land is the resource nodes' (NodeLand,
// ResourceNodeVisual.asset), so a field grows what its land's supplies are.
// Made by Waning Border > Art > Farm Fields.

using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed class FarmFieldSet : ScriptableObject
    {
        [System.Serializable]
        public struct Crop
        {
            /// <summary>Its versions, and the same from afar, one for one.</summary>
            public Mesh[] near, far;
            /// <summary>From plant to plant along the row, metres.</summary>
            public float spacing;
            /// <summary>It creeps along its row (else it stands turned any way).</summary>
            public bool alongRow;
            /// <summary>How much of the wind takes it: 1 = tall and thin, 0 = lies on the ground.</summary>
            public float wind;
            /// <summary>How flat it lies under feet, 0..1.</summary>
            public float lies;
        }

        /// <summary>What stands in the plots to the left and right of the mill, and what lies low before and behind it.</summary>
        public Crop tall, low;
        /// <summary>TheWaningBorder/FarmCrop: both crops are on one painting.</summary>
        public Material crops;
        /// <summary>TheWaningBorder/FarmSoil.</summary>
        public Material soil;

        public Crop CropOf(int plotKind) => plotKind == 0 ? tall : low;
    }
}
