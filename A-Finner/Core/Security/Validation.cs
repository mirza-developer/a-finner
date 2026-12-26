using A_Finner.Core.Text;

namespace A_Finner.Core.Security;

/// <summary>Each method returns a Persian error message, or null when the value is valid.</summary>
public static class Validation
{
    public static string? Name(string? v) =>
        (v?.Trim().Length ?? 0) is >= 2 and <= 60 ? null : "نام باید بین ۲ تا ۶۰ حرف باشد.";

    public static string? Age(string? v) =>
        int.TryParse(PersianText.ToLatinDigits(v).Trim(), out var a) && a is >= 1 and <= 120
            ? null : "سن را به عدد بین ۱ تا ۱۲۰ وارد کنید.";

    public static string? Username(string? v) =>
        NormalizeUsername(v).Length is >= 3 and <= 32 ? null : "نام کاربری باید بین ۳ تا ۳۲ نویسه باشد.";

    public static string? Password(string? v)
    {
        var p = NormalizePassword(v);
        return p.Length is >= 8 and <= 128 && p.Any(char.IsLetter) && p.Any(char.IsDigit)
            ? null : "رمز عبور حداقل ۸ نویسه و شامل حرف و عدد باشد.";
    }

    /// <summary>Optional; digits only when given.</summary>
    public static string? AccountNumber(string? v)
    {
        var n = NormalizeAccountNumber(v);
        return n is null || (n.Length is >= 5 and <= 26 && n.All(char.IsAsciiDigit))
            ? null : "شماره حساب باید ۵ تا ۲۶ رقم باشد.";
    }

    public static string? NormalizeAccountNumber(string? v)
    {
        var n = PersianText.ToLatinDigits(v).Replace(" ", "").Replace("-", "");
        return n.Length == 0 ? null : n;
    }

    public static string NormalizeUsername(string? v) => PersianText.ToLatinDigits(v).Trim().ToLowerInvariant();

    // Digits are unified so a password typed on a Persian keyboard still matches.
    public static string NormalizePassword(string? v) => PersianText.ToLatinDigits(v);
}
