using A_Finner.Core.Appearance;
using A_Finner.Droid;
using Microsoft.Maui.Storage;

namespace A_Finner.DesignSystem;

/// <summary>
/// Applies the chosen theme. The choice is not personal data and the login screen needs it
/// before the vault is unlocked, so it lives in Preferences.
/// </summary>
public static class ThemeSwitcher
{
    private const string Key = "theme";

    public static ThemeMode Mode => ThemeChoice.Parse(Preferences.Default.Get(Key, nameof(ThemeMode.System)));

    public static bool IsDark =>
        ThemeChoice.IsDark(Mode, Application.Current?.RequestedTheme == AppTheme.Dark);

    public static void Choose(ThemeMode mode)
    {
        Preferences.Default.Set(Key, mode.ToString());
        Apply();
    }

    public static void Apply()
    {
        var app = Application.Current;
        if (app is null) return;
        var mode = Mode;
        NativeTheme.SetNightMode(mode); // dialogs, pickers and the keyboard
        app.UserAppTheme = mode switch
        {
            ThemeMode.Light => AppTheme.Light,
            ThemeMode.Dark => AppTheme.Dark,
            _ => AppTheme.Unspecified,
        };
        NativeTheme.SetSystemBars(IsDark);
    }
}
