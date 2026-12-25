using System.Globalization;
using System.Text;

namespace A_Finner.Core.Text;

public static class PersianText
{
    /// <summary>Converts Persian (۰-۹) and Arabic-Indic (٠-٩) digits to ASCII.</summary>
    public static string ToLatinDigits(string? text)
    {
        var sb = new StringBuilder(text ?? "");
        for (var i = 0; i < sb.Length; i++)
        {
            var c = sb[i];
            if (c is >= '۰' and <= '۹') sb[i] = (char)('0' + (c - '۰'));
            else if (c is >= '٠' and <= '٩') sb[i] = (char)('0' + (c - '٠'));
        }
        return sb.ToString();
    }

    public static string ToPersianDigits(string text)
    {
        var sb = new StringBuilder(text);
        for (var i = 0; i < sb.Length; i++)
            if (sb[i] is >= '0' and <= '9') sb[i] = (char)('۰' + (sb[i] - '0'));
        return sb.ToString();
    }

    public static string Toman(long amount) =>
        ToPersianDigits(amount.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", "٬")) + " تومان";

    /// <summary>Accepts Persian digits and grouping separators. Rejects signs, decimals and overflow.</summary>
    public static bool TryParseAmount(string? text, out long amount)
    {
        var clean = ToLatinDigits(text).Replace(",", "").Replace("٬", "").Replace("،", "").Replace(" ", "");
        return long.TryParse(clean, NumberStyles.None, CultureInfo.InvariantCulture, out amount);
    }
}
