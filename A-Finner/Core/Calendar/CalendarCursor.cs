namespace A_Finner.Core.Calendar;

public enum CalendarMode { Days, Months, Years }

/// <summary>What the date picker is showing, and how its arrows and titles move.</summary>
public sealed class CalendarCursor
{
    public const int YearsPerPage = 9;

    public int Year { get; private set; }
    public int Month { get; private set; }
    public CalendarMode Mode { get; private set; }
    private int _firstYear;

    public CalendarCursor(DateOnly shown) => Show(shown);

    public IReadOnlyList<int> Years => Enumerable.Range(_firstYear, YearsPerPage)
        .Where(y => y is >= PersianDates.MinYear and <= PersianDates.MaxYear).ToList();

    public void Show(DateOnly date)
    {
        var (year, month, _) = PersianDates.Parts(date);
        (Year, Month, Mode) = (Math.Clamp(year, PersianDates.MinYear, PersianDates.MaxYear), month, CalendarMode.Days);
    }

    public void ShowMonths() => Mode = CalendarMode.Months;

    public void ShowYears()
    {
        _firstYear = Year - YearsPerPage / 2;
        Mode = CalendarMode.Years;
    }

    public void PickMonth(int month) => (Month, Mode) = (Math.Clamp(month, 1, 12), CalendarMode.Days);

    public void PickYear(int year) =>
        (Year, Mode) = (Math.Clamp(year, PersianDates.MinYear, PersianDates.MaxYear), CalendarMode.Months);

    public void Previous() => Step(-1);
    public void Next() => Step(1);

    /// <summary>One month, one year or one page of years, by what is on screen.</summary>
    private void Step(int by)
    {
        if (Mode == CalendarMode.Years)
        {
            _firstYear = Math.Clamp(_firstYear + by * YearsPerPage,
                PersianDates.MinYear, PersianDates.MaxYear - YearsPerPage + 1);
            return;
        }
        var months = Year * 12 + (Month - 1) + by * (Mode == CalendarMode.Months ? 12 : 1);
        if (months < PersianDates.MinYear * 12 || months > PersianDates.MaxYear * 12 + 11) return;
        (Year, Month) = (months / 12, months % 12 + 1);
    }
}
