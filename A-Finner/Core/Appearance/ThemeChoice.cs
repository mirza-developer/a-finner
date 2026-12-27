namespace A_Finner.Core.Appearance;

public enum ThemeMode { System, Light, Dark }

public static class ThemeChoice
{
    /// <summary>Anything unknown follows the phone.</summary>
    public static ThemeMode Parse(string? stored) => stored switch
    {
        nameof(ThemeMode.Light) => ThemeMode.Light,
        nameof(ThemeMode.Dark) => ThemeMode.Dark,
        _ => ThemeMode.System,
    };

    public static bool IsDark(ThemeMode mode, bool systemIsDark) =>
        mode == ThemeMode.Dark || (mode == ThemeMode.System && systemIsDark);
}
