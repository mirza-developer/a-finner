using A_Finner.Core.Input;

namespace A_Finner.DesignSystem;

/// <summary>
/// Content that reports left and right swipes, also when they start on a button inside it.
/// Wired to Android in MauiProgram.
/// </summary>
public class SwipeArea : ContentView
{
    public event Action<PageSwipe>? Swiped;

    internal void RaiseSwiped(PageSwipe swipe) => Swiped?.Invoke(swipe);
}
