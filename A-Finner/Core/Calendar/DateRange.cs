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
