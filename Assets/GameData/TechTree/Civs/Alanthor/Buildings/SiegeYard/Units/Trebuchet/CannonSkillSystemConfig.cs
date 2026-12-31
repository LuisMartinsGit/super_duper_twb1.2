using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Abilities
{
    /// <summary>
    /// Numbers for <see cref="CannonSkillSystem"/>. The asset is
    /// CannonSkillSystem.asset, beside the class.
    ///
    /// No field initialisers: the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Abilities/CannonSkillSystem",
                     fileName = "CannonSkillSystem")]
    public sealed class CannonSkillSystemConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>Seconds between two looks for a formation to shoot Shrapnel at.</summary>
        public float lookEvery;
        public float shrapnelCooldown;
        /// <summary>How far the cone reaches, metres.</summary>
        public float shrapnelRange;
        /// <summary>Degrees from the middle of the cone to its side. The mesh of
        /// its look (tools/blender/unit_skills, Fan) is made for eighteen.</summary>
        public float shrapnelHalfAngle;
        /// <summary>Damage to every enemy unit in the cone, before armour, right
        /// at the muzzle; <see cref="shrapnelFarShare"/> of it at the far end.</summary>
        public int shrapnelDamage;
        public float shrapnelFarShare;
        /// <summary>It is kept for at least so many enemies in the cone.</summary>
        public int shrapnelUnits;
        /// <summary>Degrees off its facing that a cone may be aimed.</summary>
        public float shrapnelTurn;

        public float rapidCooldown;
        /// <summary>Seconds everybody can see it coming.</summary>
        public float rapidWarning;
        public int rapidRounds;
        /// <summary>Seconds between two rounds.</summary>
        public float rapidInterval;
        /// <summary>Seconds without anybody in reach after which the light goes out again.</summary>
        public float rapidKeeps;
    }
}
