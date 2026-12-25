// PaintedBend.cs
// A section of a painted wall is made straight and level, three metres long, and
// follows the wall's own line where it stands (docs/Design/Art_Direction.md
// § 6.8): round the bend, stretched to the ground its cell holds, up and down with
// the terrain. The shader does it to every corner (PB_Follow in
// TWBPaintedBuilding.hlsl); here is the same for what is thrown up or burns there.

using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public static class PaintedBend
    {
        /// <summary>Metres from one end of a section to the other, as it is made.</summary>
        public const float Section = 3f;

        /// <summary>Where a place of the section is on the wall. bend: its turn per metre, how far it is stretched along the wall (0: it
        /// is no section), and the ground under its left and its right end.</summary>
        public static Vector3 Follow(in Vector4 bend, Vector3 p)
        {
            if (bend.y == 0f) return p;
            float along = p.x * bend.y, turn = bend.x * along, s = Mathf.Sin(turn), c = Mathf.Cos(turn);
            bool bends = Mathf.Abs(turn) > 1e-3f;
            float right = bends ? s / bend.x : along, back = bends ? (1f - c) / bend.x : 0.5f * turn * along;
            return new Vector3(right - p.y * s, back + p.y * c, p.z + Mathf.LerpUnclamped(bend.z, bend.w, p.x / Section + 0.5f));
        }

        /// <summary>The bend of the section between two places of the wall's line, and where it stands: on an arc through both of them
        /// and the one half way between. Two sections that share an end meet there exactly.</summary>
        public static Vector4 Between(Vector3 from, Vector3 middle, Vector3 to, out Vector3 at, out Quaternion turned)
        {
            var way = new Vector3(to.x - from.x, 0f, to.z - from.z);
            float half = way.magnitude * 0.5f;
            if (half < 1e-3f) { at = from; turned = Quaternion.identity; return new Vector4(0f, 1e-3f, 0f, 0f); }
            way /= half * 2f;
            // Its right end lies along the wall, its front looks out to the wall's right.
            turned = Quaternion.LookRotation(way, Vector3.up) * Quaternion.Euler(0f, 90f, 0f);
            Vector3 back = turned * Vector3.back, centre = (from + to) * 0.5f;
            float off = Vector3.Dot(new Vector3(centre.x - middle.x, 0f, centre.z - middle.z), back);
            float bend = 2f * off / (half * half + off * off), arc = Mathf.Abs(bend * half) > 1e-4f ? Mathf.Asin(Mathf.Clamp(bend * half, -1f, 1f)) / bend : half;
            at = centre - back * off;
            at.y = centre.y;
            float rise = (to.y - from.y) * 0.5f;
            return new Vector4(bend, arc * 2f / Section, -rise, rise);
        }
    }
}
