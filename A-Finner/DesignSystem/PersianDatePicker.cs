using A_Finner.Core.Calendar;
using A_Finner.Core.Text;

namespace A_Finner.DesignSystem;

/// <summary>
/// Inline Shamsi calendar with day, month and year views. It draws no surface of its own,
/// so place it inside one.
/// </summary>
public sealed class PersianDatePicker : ContentView
{
    private readonly CalendarCursor _view = new(PersianDates.Today());
    private DateOnly? _from, _to;

    public event Action<DateOnly>? Picked;

    public PersianDatePicker() => Render();

    /// <summary>Highlights the range and opens the month of <paramref name="shown"/>.</summary>
    public void Show(DateOnly? from, DateOnly? to, DateOnly? shown)
    {
        (_from, _to) = (from, to);
        _view.Show(shown ?? PersianDates.Today());
        Render();
    }

    private void Render()
    {
        var month = PersianDates.MonthNames[_view.Month - 1];
        var year = PersianText.ToPersianDigits(_view.Year.ToString());

        var header = Columns(4);
        header.ColumnDefinitions[1].Width = header.ColumnDefinitions[2].Width = new GridLength(1.4, GridUnitType.Star);
        // Words, not arrows: arrow glyphs mirror in right-to-left text.
        header.Add(Cell("قبلی", () => _view.Previous(), "قبلی", ButtonKind.Plain), 0);
        header.Add(Cell(month, () => _view.ShowMonths(), $"انتخاب ماه، {month}", ButtonKind.Glass), 1);
        header.Add(Cell(year, () => _view.ShowYears(), $"انتخاب سال، {year}", ButtonKind.Glass), 2);
        header.Add(Cell("بعدی", () => _view.Next(), "بعدی", ButtonKind.Plain), 3);

        var body = _view.Mode switch
        {
            CalendarMode.Days => Days(),
            CalendarMode.Months => Choices(PersianDates.MonthNames.Select((name, i) =>
                Cell(name, () => _view.PickMonth(i + 1), name, Kind(i + 1 == _view.Month)))),
            _ => Choices(_view.Years.Select(y =>
                Cell(PersianText.ToPersianDigits(y.ToString()), () => _view.PickYear(y), $"سال {y}",
                    Kind(y == _view.Year)))),
        };
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S, Children = { header, body } };
    }

    private static ButtonKind Kind(bool selected) => selected ? ButtonKind.Primary : ButtonKind.Plain;

    private Grid Days()
    {
        var grid = Columns(7);
        for (var row = 0; row < 7; row++) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        for (var i = 0; i < 7; i++)
        {
            var name = Glass.Text(PersianDates.WeekDayLetters[i], Tokens.Text.Caption, Tokens.Text.Medium,
                Tokens.Palette.InkSoft);
            name.HorizontalTextAlignment = TextAlignment.Center;
            grid.Add(name, i, 0);
        }

        var today = PersianDates.Today();
        var days = PersianDates.MonthGrid(_view.Year, _view.Month);
        for (var i = 0; i < days.Count; i++)
        {
            var day = days[i];
            var (_, month, number) = PersianDates.Parts(day);
            if (month != _view.Month) continue; // other months stay blank

            var end = day == _from || day == _to;
            var inside = day > _from && day < _to;
            var cell = Cell(PersianText.ToPersianDigits(number.ToString()), () => Picked?.Invoke(day),
                PersianDates.Format(day) + (end ? "، انتخاب‌شده" : day == today ? "، امروز" : ""),
                end ? ButtonKind.Primary : inside || day == today ? ButtonKind.Glass : ButtonKind.Plain,
                redraw: false);
            // Ends are solid, days between them are glass, today is bold glass with firouzeh digits.
            if (!end) cell.Tint(Button.TextColorProperty,
                day == today ? Tokens.Palette.Firouzeh : Tokens.Palette.Ink);
            if (!end && day != today) cell.FontFamily = Tokens.Text.Regular;
            grid.Add(cell, i % 7, i / 7 + 1);
        }
        return grid;
    }

    private static Grid Choices(IEnumerable<Button> cells)
    {
        var grid = Columns(3);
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
