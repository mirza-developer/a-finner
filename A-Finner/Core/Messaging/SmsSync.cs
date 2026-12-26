using A_Finner.Core.Storage;

namespace A_Finner.Core.Messaging;

/// <summary>Reads bank messages and records new transactions in the unlocked vault.</summary>
public sealed class SmsSync(ISmsSource source, VaultService vault, TimeProvider? clock = null)
{
    public static readonly TimeSpan Lookback = TimeSpan.FromDays(90);

    /// <returns>The number of new transactions.</returns>
    public async Task<int> RunAsync(CancellationToken cancellation = default)
    {
        var since = (clock ?? TimeProvider.System).GetUtcNow() - Lookback;
        var messages = await source.ReadSinceAsync(since, cancellation);
        var parsed = messages.Select(BankSmsParser.Parse).Where(t => t is not null).Select(t => t!).ToList();
        return vault.AddTransactions(parsed);
    }
}
