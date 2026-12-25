namespace A_Finner.Core.Messaging;

public sealed record SmsMessage(string Sender, string Body, DateTimeOffset ReceivedAt);

/// <summary>
/// Extension point for bank SMS import. Intentionally not implemented and no SMS permission is
/// declared yet. Read AGENTS.md ("Adding SMS") before implementing.
/// </summary>
public interface ISmsSource
{
    Task<IReadOnlyList<SmsMessage>> ReadSinceAsync(DateTimeOffset since, CancellationToken cancellation);
}
