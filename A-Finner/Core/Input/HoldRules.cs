namespace A_Finner.Core.Input;

/// <summary>When a touch counts as "press and hold".</summary>
public static class HoldRules
{
    /// <summary>Android's default long press (about 400 ms) fired on ordinary touches.</summary>
    public const int DurationMs = 800;

    /// <summary>A finger that travels further than the slop is scrolling, not holding.</summary>
    public static bool Moved(float dx, float dy, float slop) => dx * dx + dy * dy > slop * slop;
}
