namespace A_Finner.DesignSystem;

/// <summary>
/// Base of every screen: canvas with color light for the glass to sit on, header,
/// scrolling Body and a Footer docked in the thumb zone. RTL and safe-area aware.
/// </summary>
public abstract class GlassPage : ContentPage
{
    private readonly Label _title = Glass.Text("", Tokens.Text.Display, Tokens.Text.Bold);
    private readonly Label _subtitle = Glass.Text("", tone: Tokens.Palette.InkSoft);
    private readonly Label _error = Glass.Text("", Tokens.Text.Label, Tokens.Text.Medium, Tokens.Palette.Anar);
    private readonly ActivityIndicator _spinner = new() { HeightRequest = 32 };
    private readonly Grid _frame;
    private readonly ScrollView _scroll;
    private readonly VerticalStackLayout _header;
    private readonly ContentView _navigation = new();
    private bool _busy;

    protected VerticalStackLayout Body { get; } = new() { Spacing = Tokens.Space.L };
    protected VerticalStackLayout Footer { get; } = new() { Spacing = Tokens.Space.S };

    protected GlassPage()
    {
        FlowDirection = FlowDirection.RightToLeft;
        this.Tint(VisualElement.BackgroundColorProperty, Tokens.Palette.Canvas);
        _spinner.Tint(ActivityIndicator.ColorProperty, Tokens.Palette.Firouzeh);
        _error.IsVisible = false;

        _frame = new Grid
        {
            RowDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
            RowSpacing = Tokens.Space.L,
            Padding = new Thickness(Tokens.Space.Xl, Tokens.Space.L),
            MaximumWidthRequest = Tokens.Size.ContentMaxWidth,
            SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.All),
        };
        _header = new VerticalStackLayout { Spacing = Tokens.Space.Xs, Children = { _title, _subtitle } };
        _scroll = new ScrollView { Content = Body };
        _frame.Add(_header);
        _frame.Add(_scroll, 0, 1);
        _frame.Add(new VerticalStackLayout
        {
            Spacing = Tokens.Space.S,
            Children = { _error, _spinner, Footer, _navigation },
        }, 0, 2);
        _spinner.IsVisible = false;

        Content = new Grid
        {
            Children =
            {
                Orb(Tokens.Palette.Firouzeh, 340, LayoutOptions.Start, LayoutOptions.Start, -120, -90),
                Orb(Tokens.Palette.Lajvard, 300, LayoutOptions.End, LayoutOptions.Center, 140, 0),
                Orb(Tokens.Palette.Saffron, 260, LayoutOptions.Start, LayoutOptions.End, -90, 80),
                _frame,
            },
        };
    }

    private static View Orb(Tone tone, double size, LayoutOptions x, LayoutOptions y, double dx, double dy)
    {
        var orb = new BoxView
        {
            WidthRequest = size, HeightRequest = size, HorizontalOptions = x, VerticalOptions = y,
            TranslationX = dx, TranslationY = dy, InputTransparent = true, Color = Colors.Transparent,
        };
        orb.SetAppTheme<Brush>(VisualElement.BackgroundProperty,
            Glow(tone.Light, Tokens.Material.OrbLight), Glow(tone.Dark, Tokens.Material.OrbDark));
        return orb;
    }

    private static RadialGradientBrush Glow(Color color, float alpha) => new(
        [new GradientStop(color.WithAlpha(alpha), 0), new GradientStop(color.WithAlpha(0), 1)],
        new Point(0.5, 0.5), 0.5);

    protected void SetHeader(string title, string subtitle)
    {
        _title.Text = title;
        _subtitle.Text = subtitle;
        ShowError(null);
    }

    /// <summary>Shows only the app mark in the header.</summary>
    protected void SetHeaderLogo()
    {
        var logo = new Image
        {
            Source = "logo.png", WidthRequest = Tokens.Size.Logo, HeightRequest = Tokens.Size.Logo,
            HorizontalOptions = LayoutOptions.Center,
        };
        SemanticProperties.SetDescription(logo, "A-Finner");
        _header.Children.Clear();
        _header.Add(logo);
    }

    /// <summary>Replaces title and subtitle with a custom header.</summary>
    protected void SetHeaderContent(View content)
    {
        _header.Children.Clear();
        _header.Add(content);
    }

    /// <summary>Tighter margins for list screens, so more rows fit.</summary>
    protected void UseCompactSpacing()
    {
        _frame.Padding = new Thickness(Tokens.Space.M, Tokens.Space.S);
        _frame.RowSpacing = Tokens.Space.S;
    }

    /// <summary>Replaces the scrolling Body. Needed for virtualized lists, which must not sit in a ScrollView.</summary>
    protected void SetContent(View content)
    {
        _frame.Remove(_scroll);
        _frame.Add(content, 0, 1);
    }

    protected void SetNavigation(GlassNavBar bar) => _navigation.Content = bar.View;

    protected void ShowError(string? message)
    {
        _error.Text = message ?? "";
        _error.IsVisible = message is not null;
        if (message is not null) SemanticScreenReader.Announce(message);
    }

    /// <summary>Runs one action at a time and never shows exception details to the user.</summary>
    protected async void Run(Func<Task> action)
    {
        if (_busy) return;
        _busy = true;
        _spinner.IsVisible = _spinner.IsRunning = true;
        _frame.InputTransparent = true;
        try { await action(); }
        catch (Exception e)
        {
            System.Diagnostics.Debug.WriteLine(e.GetType().Name);
            ShowError("خطایی رخ داد. دوباره تلاش کنید.");
        }
        finally
        {
            _busy = false;
            _spinner.IsVisible = _spinner.IsRunning = false;
            _frame.InputTransparent = false;
        }
    }
}
