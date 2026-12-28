using Microsoft.Maui.Controls.Shapes;
using IconShape = Microsoft.Maui.Controls.Shapes.Path;

namespace A_Finner.DesignSystem;

/// <summary>24×24 stroke icons drawn as vectors, so they follow the theme without image files.</summary>
public static class Icons
{
    public const string Home = "M3 11 L12 3 L21 11 M5 10 V20 H19 V10";
    public const string Settings = "M4 7 H14 M18 7 H20 M16 5 V9 M4 17 H6 M10 17 H20 M8 15 V19";
    public const string Lock = "M6 11 H18 V20 H6 Z M8 11 V8 C8 3 16 3 16 8 V11";
    public const string Top = "M12 19 V5 M6 11 L12 5 L18 11";
    public const string Check = "M5 12 L10 17 L19 7";
    public const string Category = "M4 4 H10 V10 H4 Z M14 4 H20 V10 H14 Z M4 14 H10 V20 H4 Z M14 14 H20 V20 H14 Z";
    public const string Tag = "M3 12 V4 H11 L21 14 L13 21 Z M7 8 H8";
    public const string Note = "M5 6 H19 M5 12 H19 M5 18 H13";
    public const string Edit = "M4 20 L5 16 L16 5 L19 8 L8 19 Z M14 7 L17 10";
    public const string History = "M12 4 C7 4 4 8 4 12 C4 16 7 20 12 20 C17 20 20 16 20 12 C20 8 17 4 12 4 Z M12 8 V12 L15 14";
    public const string Close = "M6 6 L18 18 M18 6 L6 18";
    public const string Back = "M5 12 H19 M13 6 L19 12 L13 18"; // points right: back in right-to-left
    public const string Calendar = "M4 6 H20 V20 H4 Z M4 10 H20 M8 4 V8 M16 4 V8";
    public const string Sparkle = "M12 3 L14 10 L21 12 L14 14 L12 21 L10 14 L3 12 L10 10 Z";
    public const string Delete = "M4 7 H20 M9 7 V4 H15 V7 M6 7 L7 20 H17 L18 7 M10 11 V16 M14 11 V16";
    public const string Send = "M20 12 L4 4 L7 12 L4 20 Z M7 12 H20";
}

public sealed record NavItem(string Label, string Icon, Action OnTap, bool Selected = false, bool Destructive = false);

/// <summary>Floating glass capsule with equal-width items. Each screen passes its own items.</summary>
public sealed class GlassNavBar
{
    public View View { get; }

    public GlassNavBar(IReadOnlyList<NavItem> items)
    {
        var row = new Grid { ColumnSpacing = Tokens.Space.Xs, MinimumHeightRequest = Tokens.Size.NavBar };
        for (var i = 0; i < items.Count; i++)
        {
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.Add(Item(items[i]), i);
        }
        View = Glass.Surface(row, Tokens.Radius.Card, Tokens.Space.Xs);
    }

    private static View Item(NavItem item)
    {
        var tone = item.Destructive ? Tokens.Palette.Anar
            : item.Selected ? Tokens.Palette.Firouzeh : Tokens.Palette.InkSoft;
        var icon = new IconShape
        {
            Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(item.Icon)!,
            WidthRequest = Tokens.Size.Icon, HeightRequest = Tokens.Size.Icon,
            StrokeThickness = 2, StrokeLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
            HorizontalOptions = LayoutOptions.Center,
        };
        icon.SetAppTheme<Brush>(Shape.StrokeProperty,
            new SolidColorBrush(tone.Light), new SolidColorBrush(tone.Dark));
        var label = Glass.Text(item.Label, Tokens.Text.Caption, Tokens.Text.Medium, tone);
        label.HorizontalTextAlignment = TextAlignment.Center;
        label.MaxLines = 2; // five items leave room for one word per line
        label.LineBreakMode = LineBreakMode.WordWrap;

        var cell = new Grid();
        if (item.Selected)
        {
            var pill = new Border
            {
                StrokeThickness = 0, Opacity = 0.14,
                StrokeShape = new RoundRectangle { CornerRadius = Tokens.Radius.Control },
            };
            pill.Tint(VisualElement.BackgroundColorProperty, Tokens.Palette.Firouzeh);
            cell.Add(pill);
        }
        cell.Add(new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { icon, label } });

        // A real button on top gives ripple, focus and TalkBack behaviour.
        var hit = new Button { BackgroundColor = Colors.Transparent, BorderWidth = 0, CornerRadius = Tokens.Radius.Control };
        SemanticProperties.SetDescription(hit, item.Selected ? $"{item.Label}، انتخاب‌شده" : item.Label);
        hit.Clicked += (_, _) => item.OnTap();
        cell.Add(hit);
        return cell;
    }
}
