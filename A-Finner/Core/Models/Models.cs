namespace A_Finner.Core.Models;

public sealed record UserProfile(string Name, int Age);

/// <summary>Amounts are whole toman stored as long. Never use floating point for money.</summary>
/// <param name="AccountNumber">Matches bank SMS to this account. Optional so older data still loads.</param>
public sealed record BankAccount(string Id, string BankName, string Title, long InitialBalanceToman,
    string? AccountNumber = null);

public enum TransactionKind { Deposit, Withdrawal, Cashback }

/// <summary>Extracted from one bank SMS. Kept in rial, as banks send it. The SMS text is not stored.</summary>
public sealed record SmsTransaction(string Id, string BankName, string? AccountNumber, TransactionKind Kind,
    long AmountRial, long BalanceRial, long OccurredAtUnix, long ReceivedAtUnix, string? Merchant = null,
    string? AccountId = null);

/// <summary>
/// Remembers a deleted account, so a later SMS import neither brings its history back
/// nor gives its new messages to another account.
/// </summary>
public sealed record RemovedAccount(string Id, string BankName, string? AccountNumber, string[] TransactionIds);

public static class Banks
{
    public const string Mellat = "ملت", Blu = "بلوبانک";

    public static readonly string[] All =
    [
        "ملی ایران", Mellat, "تجارت", "صادرات ایران", "سپه", "مسکن", "کشاورزی", "رفاه کارگران", "پاسارگاد",
        "پارسیان", "سامان", "اقتصاد نوین", "شهر", "سینا", "دی", "رسالت", "مهر ایران", Blu, "سایر",
    ];
}
