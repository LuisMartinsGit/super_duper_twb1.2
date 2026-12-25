// UnitShotClip.cs
// On a shooter's prefab: its Attack clip is one whole shot (raise, draw, loose, fetch the next
// arrow), and the string lets go this long into it. UnitAnimationSync starts the clip so that
// this moment falls on the tick the simulation makes the arrow.

using UnityEngine;

namespace TheWaningBorder.Rendering
{
    [DisallowMultipleComponent]
    public sealed class UnitShotClip : MonoBehaviour
    {
        /// <summary>Seconds into the Attack clip at which the arrow leaves.</summary>
        public float releaseSeconds;
    }
}
