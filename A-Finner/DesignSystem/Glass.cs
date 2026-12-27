using Microsoft.Maui.Controls.Shapes;

namespace A_Finner.DesignSystem;

public enum ButtonKind { Primary, Glass, Plain, Danger }

/// <summary>Component factories. Build screens only from these.</summary>
public static class Glass
{
    public static T Tint<T>(this T view, BindableProperty property, Tone tone) where T : VisualElement
    {
        view.SetAppThemeColor(property, tone.Light, tone.Dark);
        return view;
    }

    private static LinearGradientBrush Gradient(Color from, Color to) =>
        new([new GradientStop(from, 0), new GradientStop(to, 1)], new Point(0, 0), new Point(0, 1));

    private static Shadow Depth(float opacity) =>
        new() { Brush = Colors.Black, Offset = new Point(0, 10), Radius = 28, Opacity = opacity };

    /// <summary>The glass material: translucent fill, rim light and soft depth.</summary>
    public static Border Surface(View content, int radius = Tokens.Radius.Card, double padding = Tokens.Space.Xl,
        bool shadow = true)
    {
        var border = new Border
        {
            Content = content,
            Padding = padding,
            StrokeThickness = 1.2,
            StrokeShape = new RoundRectangle { CornerRadius = radius },
        };
        // Lists turn the shadow off: it is the costliest part of the material while scrolling.
        if (shadow)
            border.SetAppTheme<Shadow>(VisualElement.ShadowProperty,
                Depth(Tokens.Material.ShadowLight), Depth(Tokens.Material.ShadowDark));
        SetSelected(border, false);
        border.SetAppTheme<Brush>(Border.StrokeProperty,
            Gradient(Tokens.Palette.RimBright.Light, Tokens.Palette.RimFaint.Light),
            Gradient(Tokens.Palette.RimBright.Dark, Tokens.Palette.RimFaint.Dark));
        return border;
    }

    /// <summary>Selected surfaces are solid firouzeh; content on them must use OnFirouzeh.</summary>
    public static void SetSelected(Border surface, bool selected)
    {
        var fill = Tokens.Palette.Firouzeh;
        surface.SetAppTheme<Brush>(VisualElement.BackgroundProperty,
            selected ? new SolidColorBrush(fill.Light)
                : Gradient(Tokens.Palette.GlassTop.Light, Tokens.Palette.GlassBottom.Light),
            selected ? new SolidColorBrush(fill.Dark)
                : Gradient(Tokens.Palette.GlassTop.Dark, Tokens.Palette.GlassBottom.Dark));
    }

    public static Label Text(string text, double size = Tokens.Text.Body, string font = Tokens.Text.Regular,
        Tone? tone = null) =>
        new Label
        {
            Text = text, FontSize = size, FontFamily = font,
            HorizontalTextAlignment = TextAlignment.Start, LineHeight = 1.25,
        }.Tint(Label.TextColorProperty, tone ?? Tokens.Palette.Ink);

    public static Button Button(string text, Action onTap, ButtonKind kind = ButtonKind.Primary)
    {
        var button = new Button
        {
            Text = text, FontFamily = Tokens.Text.Bold, FontSize = Tokens.Text.Body,
            HeightRequest = Tokens.Size.Touch, CornerRadius = Tokens.Radius.Control, BorderWidth = 0,
        };
        var (fill, ink) = kind switch
        {
            ButtonKind.Primary => (Tokens.Palette.Firouzeh, Tokens.Palette.OnFirouzeh),
            ButtonKind.Glass => (Tokens.Palette.GlassTop, Tokens.Palette.Ink),
            ButtonKind.Danger => (Tone.Of("#00FFFFFF", "#00FFFFFF"), Tokens.Palette.Anar),
            _ => (Tone.Of("#00FFFFFF", "#00FFFFFF"), Tokens.Palette.Firouzeh),
        };
        button.Tint(VisualElement.BackgroundColorProperty, fill).Tint(Microsoft.Maui.Controls.Button.TextColorProperty, ink);
        button.Clicked += (_, _) => onTap();
        return button;
    }

    public static Entry Input(string placeholder, Keyboard? keyboard = null, bool secret = false, int maxLength = 128) =>
        new Entry
        {
            Placeholder = placeholder, Keyboard = keyboard ?? Keyboard.Default, IsPassword = secret,
            MaxLength = maxLength, FontFamily = Tokens.Text.Regular, FontSize = Tokens.Text.Body,
            HeightRequest = Tokens.Size.Touch, IsSpellCheckEnabled = false, IsTextPredictionEnabled = false,
        }.Tint(Entry.TextColorProperty, Tokens.Palette.Ink).Tint(Entry.PlaceholderColorProperty, Tokens.Palette.InkSoft);

    public static Editor Multiline(string placeholder, int maxLength) =>
        new Editor
        {
            Placeholder = placeholder, MaxLength = maxLength, HeightRequest = 120,
            FontFamily = Tokens.Text.Regular, FontSize = Tokens.Text.Body,
        }.Tint(Editor.TextColorProperty, Tokens.Palette.Ink).Tint(Editor.PlaceholderColorProperty, Tokens.Palette.InkSoft);

    /// <summary>A compact selectable choice; the selected one is filled and ticked.</summary>
    public static Button Chip(string text, bool selected, Action onTap)
    {
        var chip = Button(selected ? $"✓ {text}" : text, onTap, selected ? ButtonKind.Primary : ButtonKind.Glass);
        chip.HeightRequest = Tokens.Size.Chip;
        chip.FontSize = Tokens.Text.Label;
        chip.Padding = new Thickness(Tokens.Space.L, 0);
        chip.Margin = new Thickness(Tokens.Space.Xs);
        return chip;
    }

    /// <summary>Visible label above a glass input. The label also names the input for TalkBack.</summary>
    public static View Field(string label, View input)
    {
        SemanticProperties.SetDescription(input, label);
        return new VerticalStackLayout
        {
            Spacing = Tokens.Space.Xs,
            Children =
            {
                Text(label, Tokens.Text.Label, Tokens.Text.Medium, Tokens.Palette.InkSoft),
                Surface(input, Tokens.Radius.Field, Tokens.Space.Xs),
            },
        };
    }

    public static View SwitchRow(string title, Switch toggle)
    {
        SemanticProperties.SetDescription(toggle, title);
        toggle.Tint(Switch.OnColorProperty, Tokens.Palette.Firouzeh);
        var row = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = Tokens.Space.M };
        var label = Text(title, font: Tokens.Text.Medium);
        label.VerticalOptions = LayoutOptions.Center;
        row.Add(label);
        row.Add(toggle, 1);
        return Surface(row, Tokens.Radius.Field, Tokens.Space.L);
    }
}
