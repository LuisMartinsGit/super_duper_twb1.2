// PaintedBuildingModel.cs
// A painted building as it stands, made from its .twbbuilding file by the editor
// (PaintedBuildingImporter): the mesh, the table of its pieces, its flames, the
// ground round its foot and its lamps (docs/Design/Art_Direction.md § 6.8).

using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed class PaintedBuildingModel : ScriptableObject
    {
        /// <summary>One light of the building, in the prefab's space.</summary>
        [System.Serializable]
        public struct Lamp
        {
            public Vector3 place;
            /// <summary>Linear, as strong as a surface one metre away gets it.</summary>
            public Vector3 light;
            public float reach;
        }

        /// <summary>The file's name: site1, age01, al1 .. ru3, house ... How it falls and how it is built are found by it.</summary>
        public string id;
        public Mesh body, flames;
        /// <summary>Lamps, moving parts and pieces (TWBPaintedBuilding.hlsl).</summary>
        public Texture2D pieces;
        /// <summary>Red: how far the ground is from the foot, 16 m wide. Green: how open it is to the sky, 32 m wide.</summary>
        public Texture2D ground;
        /// <summary>The height over which the paint goes from dark to light, metres.</summary>
        public float top;
        public Lamp[] lamps;
        /// <summary>Its highest point, metres over the ground.</summary>
        public float height;

        /// <summary>What a click can hit: the highest point over each square of a grid laid
        /// across the building, in <see cref="ShapeStep"/>s, row after row (PaintedBuildingShape).</summary>
        public byte[] shape;
        /// <summary>The corner and the size of that grid in the prefab's space, metres (x, z, width, depth).</summary>
        public Vector4 shapeOver;

        /// <summary>It stands on the old stones of a ruin, which nothing ever destroys: the Shelter and the fortresses.</summary>
        public bool HasRuin => OnRuin(id);

        /// <summary>A building of the first kind goes up on the rubble of the second: its own, or that of any other fortress.</summary>
        public static bool Rebuilds(string id, string rubble) => id == rubble || (OnRuin(id) && OnRuin(rubble));

        public static bool OnRuin(string id) => id.StartsWith("age") || id.StartsWith("al") || id.StartsWith("fe") || id.StartsWith("ru") || id.StartsWith("site");
    }
}
