namespace A_Finner.Core.Text;

public static class Labels
{
    /// <summary>Comparison key: Arabic and Persian letter forms, digits and case are treated alike.</summary>
    public static string Key(string? label) =>
        PersianText.ToLatinDigits(label).Replace('ي', 'ی').Replace('ك', 'ک').Trim().ToLowerInvariant();

    /// <summary>Previous labels matching what is typed, keeping the given order.</summary>
    public static IReadOnlyList<string> Suggest(IReadOnlyList<string> previous, string? typed, int max = 6)
    {
        var key = Key(typed);
        return previous.Where(l => Key(l).Contains(key, StringComparison.Ordinal) && Key(l) != key)
            .Take(max).ToList();
    }
}
