namespace A_Finner.Core.Models;

/// <summary>Pure rules that connect SMS transactions to accounts and derive balances.</summary>
public static class Ledger
{
    public static BankAccount? AccountFor(SmsTransaction t, IReadOnlyList<BankAccount> accounts)
    {
        var bank = accounts.Where(a => a.BankName == t.BankName).ToList();
        if (t.AccountNumber is not null && bank.FirstOrDefault(a => a.AccountNumber == t.AccountNumber) is { } exact)
            return exact;

        // Never give a numbered message to an account that holds a different number.
        bool Compatible(BankAccount a) => t.AccountNumber is null || a.AccountNumber is null;
        return bank.FirstOrDefault(a => a.Id == t.AccountId && Compatible(a))
               ?? (bank.Count == 1 && Compatible(bank[0]) ? bank[0] : null);
    }

    /// <summary>Newest first.</summary>
    public static IReadOnlyList<SmsTransaction> History(BankAccount account, IReadOnlyList<BankAccount> accounts,
        IEnumerable<SmsTransaction> all) =>
        all.Where(t => AccountFor(t, accounts)?.Id == account.Id)
            .OrderByDescending(t => t.OccurredAtUnix).ThenByDescending(t => t.ReceivedAtUnix).ToList();

    /// <summary>How many transactions would leave this account if it were saved as <paramref name="updated"/>.</summary>
    public static int DetachedBy(BankAccount updated, IReadOnlyList<BankAccount> accounts,
        IReadOnlyList<SmsTransaction> all)
    {
        var before = accounts.First(a => a.Id == updated.Id);
        var after = accounts.Select(a => a.Id == updated.Id ? updated : a).ToList();
        var kept = History(updated, after, all).Select(t => t.Id).ToHashSet();
        return History(before, accounts, all).Count(t => !kept.Contains(t.Id));
    }

    /// <summary>The bank's balance from the newest message, else the opening balance.</summary>
    public static long BalanceRial(BankAccount account, IReadOnlyList<SmsTransaction> history) =>
        history.Count > 0 ? history[0].BalanceRial
        : account.InitialBalanceToman > long.MaxValue / 10 ? long.MaxValue
        : account.InitialBalanceToman * 10;

    public static long Sum(IEnumerable<long> values) =>
        (long)Int128.Clamp(values.Aggregate((Int128)0, (s, v) => s + v), long.MinValue, long.MaxValue);
}
