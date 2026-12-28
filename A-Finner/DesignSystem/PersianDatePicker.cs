using A_Finner.Core.Calendar;
using A_Finner.Core.Input;
using A_Finner.Core.Text;

namespace A_Finner.DesignSystem;

/// <summary>
/// Inline Shamsi calendar with day, month and year views. Swipe to turn pages; tap the month
/// or year to jump. It draws no surface of its own, so place it inside one.
/// </summary>
public sealed class PersianDatePicker : ContentView
{
    private const int WeekRow = 24;
    // Six weeks and the weekday letters, so the height never jumps between months or views.
    private const double BodyHeight = WeekRow + 6 * (Tokens.Size.DayCell + Tokens.Space.Xs);
    private const uint SlideMs = 180;
    private const double SlideDistance = 64;

    private readonly CalendarCursor _view = new(PersianDates.Today());
    private readonly Grid _header = Columns(2);
    private readonly SwipeArea _pages = new() { HeightRequest = BodyHeight };
    private DateOnly? _from, _to;

    public event Action<DateOnly>? Picked;

    public PersianDatePicker()
    {
        _header.ColumnSpacing = Tokens.Space.S;
        _pages.Swiped += Turn;
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S, Children = { _header, _pages } };
        Render();
    }

    /// <summary>Highlights the range and opens the month of <paramref name="shown"/>.</summary>
    public void Show(DateOnly? from, DateOnly? to, DateOnly? shown)
    {
        (_from, _to) = (from, to);
        _view.Show(shown ?? PersianDates.Today());
        Render();
    }

    private async void Turn(PageSwipe swipe)
    {
        var step = SwipeRules.Step(swipe);
        if (step == 0) return;
        if (step > 0) _view.Next();
        else _view.Previous();
        Render();
        SemanticScreenReader.Announce(Title());

        // The new page follows the finger: dragging right brings it in from the left.
        if (_pages.Content is not { } page) return;
        page.TranslationX = swipe == PageSwipe.ToRight ? -SlideDistance : SlideDistance;
        page.Opacity = 0;
        await Task.WhenAll(page.TranslateToAsync(0, 0, SlideMs, Easing.CubicOut), page.FadeToAsync(1, SlideMs));
    }

    private string Title() =>
        $"{PersianDates.MonthNames[_view.Month - 1]} {PersianText.ToPersianDigits(_view.Year.ToString())}";

    private void Render()
    {
        var month = PersianDates.MonthNames[_view.Month - 1];
        var year = PersianText.ToPersianDigits(_view.Year.ToString());

        _header.Children.Clear();
        _header.Add(Cell(month, () => _view.ShowMonths(), $"انتخاب ماه، {month}", ButtonKind.Glass), 0);
        _header.Add(Cell(year, () => _view.ShowYears(), $"انتخاب سال، {year}", ButtonKind.Glass), 1);

        _pages.Content = _view.Mode switch
        {
            CalendarMode.Days => Days(),
            CalendarMode.Months => Choices(PersianDates.MonthNames.Select((name, i) =>
                Cell(name, () => _view.PickMonth(i + 1), name, Kind(i + 1 == _view.Month)))),
            _ => Choices(_view.Years.Select(y =>
                Cell(PersianText.ToPersianDigits(y.ToString()), () => _view.PickYear(y), $"سال {y}",
                    Kind(y == _view.Year)))),
        };
        SemanticProperties.SetHint(_pages, "برای ماه بعد یا قبل بکشید، یا ماه و سال را انتخاب کنید");
    }

    private static ButtonKind Kind(bool selected) => selected ? ButtonKind.Primary : ButtonKind.Plain;

    private Grid Days()
    {
        var grid = Columns(7);
        grid.VerticalOptions = LayoutOptions.Start;
        grid.RowDefinitions.Add(new RowDefinition(new GridLength(WeekRow)));
        for (var week = 0; week < 6; week++)
            grid.RowDefinitions.Add(new RowDefinition(new GridLength(Tokens.Size.DayCell)));

        for (var i = 0; i < 7; i++)
        {
            var name = Glass.Text(PersianDates.WeekDayLetters[i], Tokens.Text.Caption, Tokens.Text.Medium,
                Tokens.Palette.InkSoft);
            name.HorizontalTextAlignment = TextAlignment.Center;
            grid.Add(name, i, 0);
        }

        var days = PersianDates.MonthGrid(_view.Year, _view.Month);
        for (var i = 0; i < days.Count; i++)
        {
            if (PersianDates.Parts(days[i]).Month != _view.Month) continue; // other months stay blank
            grid.Add(Day(days[i]), i % 7, i / 7 + 1);
        }
        return grid;
    }

    /// <summary>A round day over the band that joins the two ends of the range.</summary>
    private View Day(DateOnly day)
    {
        var today = day == PersianDates.Today();
        var end = day == _from || day == _to;
        var inside = day > _from && day < _to;
        var cell = Columns(2);

        // Right-to-left: column 0 is the earlier side, column 1 the later one.
        if (inside)
        {
            var whole = Band();
            cell.Add(whole, 0, 0);
            Grid.SetColumnSpan(whole, 2);
        }
        else if (end && _from is not null && _to is not null && _from != _to)
            cell.Add(Band(), day == _from ? 1 : 0, 0);

        var number = Cell(PersianText.ToPersianDigits(PersianDates.Parts(day).Day.ToString()),
            () => Picked?.Invoke(day),
            PersianDates.Format(day) + (end ? "، انتخاب‌شده" : inside ? "، در بازه" : today ? "، امروز" : ""),
            end ? ButtonKind.Primary : ButtonKind.Plain, redraw: false);
        number.WidthRequest = Tokens.Size.DayCell;
        number.CornerRadius = (int)(Tokens.Size.DayCell / 2);
        number.HorizontalOptions = LayoutOptions.Center;
        if (!end)
        {
            number.Tint(Button.TextColorProperty, today ? Tokens.Palette.Firouzeh : Tokens.Palette.Ink);
            if (today)
            {
                number.BorderWidth = 1;
                number.Tint(Button.BorderColorProperty, Tokens.Palette.Firouzeh);
            }
            else number.FontFamily = Tokens.Text.Regular;
        }
        cell.Add(number, 0, 0);
        Grid.SetColumnSpan(number, 2);
        return cell;
    }

    private static BoxView Band() =>
        new BoxView { InputTransparent = true }.Tint(VisualElement.BackgroundColorProperty, Tokens.Palette.Band);

    private static Grid Choices(IEnumerable<Button> cells)
    {
        var grid = Columns(3);
        grid.VerticalOptions = LayoutOptions.Start;
        var i = 0;
        foreach (var cell in cells)
        {
            if (i % 3 == 0) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            grid.Add(cell, i % 3, i / 3);
            i++;
        }
        return grid;
    }

    private static Grid Columns(int count)
    {
        var grid = new Grid { ColumnSpacing = 0, RowSpacing = Tokens.Space.Xs };
        for (var i = 0; i < count; i++) grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        return grid;
    }

    private Button Cell(string text, Action tap, string description, ButtonKind kind, bool redraw = true)
    {
        var cell = Glass.Button(text, () =>
        {
            tap();
            if (redraw) Render();
        }, kind);
        cell.HeightRequest = cell.MinimumHeightRequest = Tokens.Size.DayCell;
        cell.MinimumWidthRequest = 0;
        cell.Padding = 0;
        cell.FontSize = Tokens.Text.Label;
        SemanticProperties.SetDescription(cell, description);
        return cell;
    }
}
