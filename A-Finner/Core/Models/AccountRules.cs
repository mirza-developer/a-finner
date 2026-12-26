using A_Finner.Core.Security;
using A_Finner.Core.Text;

namespace A_Finner.Core.Models;

/// <summary>Validation shared by adding and editing an account.</summary>
public static class AccountRules
{
    /// <returns>The account to save, or a Persian error message.</returns>
    public static (BankAccount? Account, string? Error) Build(string id, string? bank, string? title,
        string? amountToman, string? number, IReadOnlyList<BankAccount> existing)
    {
        var name = title?.Trim() ?? "";
        if (string.IsNullOrEmpty(bank)) return (null, "بانک را انتخاب کنید.");
        if (name.Length == 0) return (null, "عنوان حساب را وارد کنید.");
        if (!PersianText.TryParseAmount(amountToman, out var amount))
            return (null, "موجودی را به تومان و بدون اعشار وارد کنید.");
        if (Validation.AccountNumber(number) is { } invalid) return (null, invalid);

        var normalized = Validation.NormalizeAccountNumber(number);
        if (normalized is not null && existing.Any(a => a.Id != id && a.BankName == bank && a.AccountNumber == normalized))
            return (null, "این شماره حساب برای حساب دیگری ثبت شده است.");
        return (new BankAccount(id, bank, name, amount, normalized), null);
    }
}
