// Runtime state for the Sect of War's canon actives (docs/Design/Sects.md
// section 6). Components only — the tick lives in WarSectEffectSystem and the
// application in SectActivePowerSystem.War.cs.

using Unity.Entities;

namespace TheWaningBorder.Economy
{
    /// <summary>
    /// Blood Rain's map-wide caster lockout. A SINGLETON: one entity carries it
    /// for the whole match, whoever cast it, because the design effect is "no
    /// ability or sect power can be cast anywhere" — it is not per-faction and
    /// it is deliberately not owner-exempt. The caster is silenced by their own
    /// Blood Rain along with everyone else.
    ///
    /// Enforced at the two cast gates rather than by stripping abilities:
    /// SectActivePowerHelper.Fire refuses to start a power, and
    /// AbilityLifecycleSystem drops an AbilityActivated before it charges a
    /// cooldown. Anything already in flight (a wound-up strike, a cast timer)
    /// resolves — silence stops NEW casts, it does not un-cast.
    /// </summary>
    public struct SectGlobalSilence : IComponentData
    {
        public float TimeRemaining;

        /// <summary>Which faction's Blood Rain is responsible. Presentation and
        /// the AI read it; the effect itself does not care.</summary>
        public Faction Source;
    }
}
