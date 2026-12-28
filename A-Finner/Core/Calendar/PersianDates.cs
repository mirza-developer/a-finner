using System.Globalization;
using A_Finner.Core.Text;

namespace A_Finner.Core.Calendar;

/// <summary>Shamsi calendar rules. Days are Tehran days, the same as bank messages.</summary>
public static class PersianDates
{
    public const int MinYear = 1300, MaxYear = 1499;
    public static readonly TimeSpan Tehran = TimeSpan.FromMinutes(210);
    private static readonly PersianCalendar Calendar = new();

    public static readonly string[] MonthNames =
    [
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند",
    ];

    /// <summary>Saturday first.</summary>
    public static readonly string[] WeekDayLetters = ["ش", "ی", "د", "س", "چ", "پ", "ج"];

    public static (int Year, int Month, int Day) Parts(DateOnly date)
    {
        var t = date.ToDateTime(TimeOnly.MinValue);
        return (Calendar.GetYear(t), Calendar.GetMonth(t), Calendar.GetDayOfMonth(t));
    }

    public static DateOnly Date(int year, int month, int day) =>
        DateOnly.FromDateTime(Calendar.ToDateTime(year, month, day, 0, 0, 0, 0));

    public static DateOnly DayOf(long unixSeconds) =>
        DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(unixSeconds).ToOffset(Tehran).DateTime);

    public static DateOnly Today(TimeProvider? clock = null) =>
        DayOf((clock ?? TimeProvider.System).GetUtcNow().ToUnixTimeSeconds());

    /// <summary>Six weeks from the Saturday on or before the first of the month.</summary>
    public static IReadOnlyList<DateOnly> MonthGrid(int year, int month)
    {
        var first = Date(year, month, 1);
        var start = first.AddDays(-(((int)first.DayOfWeek + 1) % 7));
        return Enumerable.Range(0, 42).Select(start.AddDays).ToList();
    }

    public static string Format(DateOnly date)
    {
        var (y, m, d) = Parts(date);
        return PersianText.ToPersianDigits($"{y}/{m:00}/{d:00}");
    }
}
