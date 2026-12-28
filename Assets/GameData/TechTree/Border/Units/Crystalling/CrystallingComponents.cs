// CrystallingComponents.cs
// The Crystalling's own vocabulary. Co-located with its factory and its link
// system, per the entity-folder rule.

using Unity.Entities;

/// <summary>Marks a Crystalling.</summary>
public struct CrystallingTag : IComponentData { }

/// <summary>
/// The Crystallings this one is linked to, nearest first
/// (docs/Design/Curse_And_Shardroot.md § "Links between the curse's creatures").
/// On every Crystalling from birth. CrystallingLinkSystem says who they are,
/// CrystallingLink what a link does.
/// </summary>
public struct CrystallingLinks : IComponentData
{
    /// <summary>As many as BorderSettingsSO.crystallingLinkMax can ask for. Named one by
    /// one, not in a list: a saved world only finds entities again that stand in a
    /// component under a name.</summary>
    public const int Most = 5;

    public Entity A, B, C, D, E;
    public byte Count;

    /// <summary>What it has taken over from the ones it is linked to and not paid yet.</summary>
    public int Owed;
    /// <summary>Who was struck when it last took something over: that one knows by whom.</summary>
    public Entity OwedFor;

    /// <summary>The part of a point of damage its links have earned it so far. A few percent of
    /// so small a number would be rounded away with every single hit.</summary>
    public float Earned;

    public Entity this[int i]
    {
        get => i switch { 0 => A, 1 => B, 2 => C, 3 => D, _ => E };
        set
        {
            switch (i)
            {
                case 0: A = value; break;
                case 1: B = value; break;
                case 2: C = value; break;
                case 3: D = value; break;
                default: E = value; break;
            }
        }
    }
}
