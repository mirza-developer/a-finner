using A_Finner.Core.Calendar;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;

namespace A_Finner.Features.Accounts;

/// <summary>Chooses the first and last day of the history filter.</summary>
internal sealed class DateRangePanel : ContentView
{
    private readonly PersianDatePicker _picker = new();
    private readonly Grid _ends = TwoColumns();
    private readonly Button _apply;
    private readonly Func<DateRange, int> _count;
    private DateOnly? _from, _to;
    private bool _choosingTo;

    public DateRangePanel(DateRange current, Func<DateRange, int> count, Action<DateRange> apply)
    {
        (_from, _to, _count) = (current.From, current.To, count);
        _picker.Picked += Pick;
        _apply = Glass.Button("", () => apply(new DateRange(_from, _to)));

        var today = PersianDates.Today();
        var quick = TwoColumns();
        quick.RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)];
        quick.RowSpacing = Tokens.Space.S;
        quick.Add(Quick("۷ روز اخیر", DateRange.LastDays(today, 7)), 0, 0);
        quick.Add(Quick("۳۰ روز اخیر", DateRange.LastDays(today, 30)), 1, 0);
        quick.Add(Quick("این ماه", DateRange.MonthOf(today)), 0, 1);
        quick.Add(Quick("ماه قبل", DateRange.MonthBefore(today)), 1, 1);

        Content = new ScrollView
        {
            Content = Glass.Surface(new VerticalStackLayout
            {
                Spacing = Tokens.Space.M,
                Children =
                {
                    quick,
                    _ends,
                    _picker,
                    _apply,
                    Glass.Button("حذف فیلتر", () => apply(default), ButtonKind.Plain),
                },
            }, Tokens.Radius.Card, Tokens.Space.M),
        };
        Refresh(_from);
    }

    private static Grid TwoColumns() => new()
    {
        ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)],
        ColumnSpacing = Tokens.Space.S,
    };

    private Button Quick(string label, DateRange range)
    {
        var chip = Glass.Chip(label, false, () =>
        {
            (_from, _to, _choosingTo) = (range.From, range.To, false);
            Refresh(range.From);
        });
        chip.Margin = 0;
        return chip;
    }

    private void Pick(DateOnly day)
    {
        if (_choosingTo) _to = day;
        else _from = day;
        // A new end that crosses the other one replaces the range from this day.
        if (_from > _to)
        {
            if (_choosingTo) _from = null;
            else _to = null;
        }
        // Move on to the end that is still missing.
        if (!_choosingTo && _to is null) _choosingTo = true;
        else if (_choosingTo && _from is null) _choosingTo = false;
        Refresh(day);
    }

    private void Refresh(DateOnly? shown)
    {
        _ends.Children.Clear();
        _ends.Add(End("از", _from, !_choosingTo, false), 0);
        _ends.Add(End("تا", _to, _choosingTo, true), 1);
        _picker.Show(_from, _to, shown);
        // The button says what it will show before it is pressed.
        var count = _count(new DateRange(_from, _to));
        _apply.Text = $"نمایش {PersianText.ToPersianDigits(count.ToString())} تراکنش";
    }

    private Button End(string label, DateOnly? value, bool active, bool isTo)
    {
        var text = value is { } day ? $"{label} {PersianDates.Format(day)}" : $"{label}: انتخاب کنید";
        var chip = Glass.Chip(text, active, () =>
        {
            _choosingTo = isTo;
            Refresh(isTo ? _to ?? _from : _from ?? _to);
        });
        chip.Margin = 0;
        chip.Padding = new Thickness(Tokens.Space.S, 0);
        return chip;
    }
}
