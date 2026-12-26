// FarmFieldWeatherSet.cs
// What one weather lays over a land's fields (docs/Design/Age_1_Alanthor.md
// § The Farm, "The field's look"). Lives in Resources/FarmFields/<Land> <Weather>
// .asset and is only loaded on a map that has that weather; a weather that is not
// there leaves the field clear. Made by Waning Border > Art > Farm Fields.

using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed class FarmFieldWeatherSet : ScriptableObject
    {
        /// <summary>What lies on the crops, and when it gets there (red) and how much it hides (green).</summary>
        public Texture2D cropsPaint, cropsArrival;
        /// <summary>What lies on the soil; alpha: how much it hides. The furrows fill first.</summary>
        public Texture2D soilPaint;
        /// <summary>The light its ground throws back on what stands there, times that of the clear ground.</summary>
        public Vector3 bounce;
    }
}
