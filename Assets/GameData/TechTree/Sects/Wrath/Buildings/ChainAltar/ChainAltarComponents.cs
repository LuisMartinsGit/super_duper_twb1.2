// ECS components of the Chain Altar (Sect of Wrath). Global namespace per project convention.

using Unity.Entities;

/// <summary>Marks the Chain Altar, the Sect of Wrath's building.</summary>
public struct ChainAltarTag : IComponentData { }

/// <summary>What the altar has gathered: its owner's units killed by an enemy,
/// and the seconds until all of it is forgotten (FeraldisSects.NoteDeath).</summary>
public struct AltarGrief : IComponentData
{
    public int Deaths;
    public float Left;
}
