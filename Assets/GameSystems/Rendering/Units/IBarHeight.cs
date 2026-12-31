// IBarHeight.cs
// A unit's health bar hangs at the height of a man's head. A unit that is taller, or
// carries something over its head, says itself where its bar belongs: a component on
// its view that implements this is asked (FloatingHealthBars).

namespace TheWaningBorder.Rendering
{
    public interface IBarHeight
    {
        /// <summary>World height at which its bar hangs.</summary>
        float BarHeight { get; }
    }
}
