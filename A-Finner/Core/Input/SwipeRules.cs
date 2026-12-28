namespace A_Finner.Core.Input;

/// <summary>Where the finger went, in screen terms.</summary>
public enum PageSwipe { None, ToLeft, ToRight }

/// <summary>When a drag counts as turning a page.</summary>
public static class SwipeRules
{
    /// <summary>A horizontal drag past the touch slop belongs to the swipe, not to a tap or a scroll.</summary>
    public static bool Claims(float dx, float dy, float slop) => Math.Abs(dx) > slop && Math.Abs(dx) > Math.Abs(dy);

    public static PageSwipe Read(float dx, float dy, float minimum) =>
        Math.Abs(dx) < minimum || Math.Abs(dx) <= Math.Abs(dy) ? PageSwipe.None
        : dx > 0 ? PageSwipe.ToRight : PageSwipe.ToLeft;

    /// <summary>Right-to-left pages, as in a Persian book: dragging right brings the next one.</summary>
    public static int Step(PageSwipe swipe) => swipe switch
    {
        PageSwipe.ToRight => 1,
        PageSwipe.ToLeft => -1,
        _ => 0,
    };
}
