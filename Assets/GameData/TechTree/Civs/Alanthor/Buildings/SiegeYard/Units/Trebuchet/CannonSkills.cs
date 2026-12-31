// CannonSkills.cs
// The Cannon's two skills (docs/Design/Age_1_Alanthor.md § The Cannon's skills,
// 2026-12-28), each researched at the Siege Yard (decision 147). Every Cannon
// carries the clocks; CannonSkillSystem.Has says whether its owner has the skill.

using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Abilities
{
    /// <summary>
    /// The clocks of Shrapnel and Rapid Fire on one Cannon, driven by
    /// CannonSkillSystem. The numbers are on CannonSkillSystem.asset.
    /// </summary>
    public struct CannonSkills : IComponentData
    {
        /// <summary>Seconds until Shrapnel / Rapid Fire may be used again.</summary>
        public float ShrapnelLeft, RapidLeft;

        /// <summary>Seconds of Rapid Fire's warning still to run; 0 = none is running.</summary>
        public float Warning;
        /// <summary>Rounds of the burst still to be shot, and seconds until the next.</summary>
        public byte Rounds;
        public float NextIn;
        /// <summary>Seconds since somebody was last within reach, while it gathers or has rounds in it.</summary>
        public float Alone;

        /// <summary>How many of its shots the skills have made so far: the look
        /// goes by the change (AetherEngine). No rule reads them.</summary>
        public ushort RapidShots, ShrapnelShots;
        /// <summary>Which way the last Shrapnel went.</summary>
        public float3 ShrapnelWay;

        /// <summary>Its light gathers, or the rounds are in it. The ordinary shot
        /// waits only for the rounds (CannonSkillSystem.Holds).</summary>
        public bool Busy => Warning > 0f || Rounds > 0;
    }
}
