using A_Finner.Core.Models;

namespace A_Finner.Core.Calendar;

/// <summary>Whole days, both ends included. A missing end is open.</summary>
public readonly record struct DateRange
{
    public DateOnly? From { get; }
    public DateOnly? To { get; }

    /// <summary>Ends given in the wrong order are swapped.</summary>
    public DateRange(DateOnly? from, DateOnly? to) =>
        (From, To) = from > to ? (to, from) : (from, to);

    /// <summary>Today and the days before it, <paramref name="days"/> in total.</summary>
    public static DateRange LastDays(DateOnly today, int days) => new(today.AddDays(1 - days), today);

    /// <summary>The whole Shamsi month that holds <paramref name="day"/>.</summary>
    public static DateRange MonthOf(DateOnly day)
    {
        var (year, month, number) = PersianDates.Parts(day);
        var first = day.AddDays(1 - number);
        var next = month == 12 ? PersianDates.Date(year + 1, 1, 1) : PersianDates.Date(year, month + 1, 1);
        return new(first, next.AddDays(-1));
    }

    public static DateRange MonthBefore(DateOnly day) => MonthOf(MonthOf(day).From!.Value.AddDays(-1));

    public bool IsEmpty => From is null && To is null;

    public bool Contains(DateOnly day) => !(day < From) && !(day > To);

    public IReadOnlyList<SmsTransaction> Apply(IReadOnlyList<SmsTransaction> history)
    {
        if (IsEmpty) return history;
        var range = this;
        return history.Where(t => range.Contains(PersianDates.DayOf(t.OccurredAtUnix))).ToList();
    }

    public override string ToString() => (From, To) switch
    {
        ({ } f, { } t) => $"از {PersianDates.Format(f)} تا {PersianDates.Format(t)}",
        ({ } f, null) => $"از {PersianDates.Format(f)}",
        (null, { } t) => $"تا {PersianDates.Format(t)}",
        _ => "همه تاریخ‌ها",
    };
}
