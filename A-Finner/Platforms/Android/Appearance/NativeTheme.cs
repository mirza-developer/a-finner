using A_Finner.Core.Appearance;
using AndroidX.AppCompat.App;
using AndroidX.Core.View;

namespace A_Finner.Droid;

/// <summary>Keeps Android's own surfaces in step with the chosen theme.</summary>
internal static class NativeTheme
{
    public static void SetNightMode(ThemeMode mode) => AppCompatDelegate.DefaultNightMode = mode switch
    {
        ThemeMode.Light => AppCompatDelegate.ModeNightNo,
        ThemeMode.Dark => AppCompatDelegate.ModeNightYes,
        _ => AppCompatDelegate.ModeNightFollowSystem,
    };

    /// <summary>Dark icons on a light theme and light icons on a dark one.</summary>
    public static void SetSystemBars(bool dark)
    {
        if (Platform.CurrentActivity?.Window is not { } window) return;
        if (WindowCompat.GetInsetsController(window, window.DecorView) is not { } bars) return;
        bars.AppearanceLightStatusBars = !dark;
        bars.AppearanceLightNavigationBars = !dark;
    }
}
