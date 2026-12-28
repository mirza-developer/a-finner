namespace A_Finner.DesignSystem;

/// <summary>A light/dark pair. Screens never use raw hex values.</summary>
public readonly record struct Tone(Color Light, Color Dark)
{
    public static Tone Of(string light, string dark) => new(Color.FromArgb(light), Color.FromArgb(dark));
}

/// <summary>Single source of truth. Keep in sync with DESIGN.md.</summary>
public static class Tokens
{
    public static class Palette
    {
        public static readonly Tone Canvas = Tone.Of("#EAF2F4", "#07131C");
        public static readonly Tone Ink = Tone.Of("#0B1E2D", "#EFF8FA");
        public static readonly Tone InkSoft = Tone.Of("#4A6170", "#9FB6C3");
        public static readonly Tone Firouzeh = Tone.Of("#0B7F87", "#3FD3D0");
        public static readonly Tone OnFirouzeh = Tone.Of("#FFFFFF", "#04222A");
        public static readonly Tone Lajvard = Tone.Of("#3552D6", "#6F86FF");
        public static readonly Tone Saffron = Tone.Of("#F2A93B", "#F2B95C");
        public static readonly Tone Anar = Tone.Of("#B9283F", "#FF8294");
        /// <summary>Fill behind the days inside a chosen range.</summary>
        public static readonly Tone Band = Tone.Of("#2E0B7F87", "#3A3FD3D0");

        // Glass: fill from top to bottom, and the rim light (ARGB).
        public static readonly Tone GlassTop = Tone.Of("#CCFFFFFF", "#2EFFFFFF");
        public static readonly Tone GlassBottom = Tone.Of("#8CFFFFFF", "#14FFFFFF");
        public static readonly Tone RimBright = Tone.Of("#FFFFFFFF", "#66FFFFFF");
        public static readonly Tone RimFaint = Tone.Of("#330B7F87", "#12FFFFFF");
    }

    /// <summary>Depth of the glass and light behind it. Dark glass needs a deeper shadow and dimmer orbs.</summary>
    public static class Material
    {
        public const float ShadowLight = 0.10f, ShadowDark = 0.40f, OrbLight = 0.38f, OrbDark = 0.24f;
    }

    public static class Space
    {
        public const double Xs = 4, S = 8, M = 12, L = 16, Xl = 24, Xxl = 32;
    }

    /// <summary>Concentric rule: inner radius = outer radius − padding.</summary>
    public static class Radius
    {
        public const int Card = 32, Field = 16, Control = 28;
    }

    public static class Text
    {
        public const double Display = 30, Title = 20, Body = 16, Label = 14, Caption = 12;
        public const string Regular = "VazirRegular", Medium = "VazirMedium", Bold = "VazirBold";
    }

    public static class Size
    {
        public const double Touch = 56, ContentMaxWidth = 520, Logo = 72, Icon = 24, NavBar = 64, Chip = 48, Panel = 300, DayCell = 44;
    }
}
