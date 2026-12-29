// UnitSelectionRing.cs
// The ring scale a unit's selection ring is drawn at, as a multiple of its sim
// Radius. The ring (UnitIndicatorSystem, presentation) sets it on Awake; the
// unit's click collider (PresentationSpawnSystem) reads it, so the click target
// and the ring are the same circle. Presentation-only; lives in Runtime because
// the spawn system does.

namespace TheWaningBorder.Rendering
{
    public static class UnitSelectionRing
    {
        /// <summary>Until UnitIndicatorSystem wakes, the value it ships with.</summary>
        public static float Scale = 1.35f;
    }
}
