namespace A_Finner.DesignSystem;

/// <summary>Content that can be selected by pressing and holding. Wired to Android in MauiProgram.</summary>
public class HoldableView : ContentView
{
    public event Action? Held;

    internal void RaiseHeld() => Held?.Invoke();
}
