namespace A_Finner.Core.Messaging;

public sealed record SmsMessage(string Sender, string Body, DateTimeOffset ReceivedAt);

public interface ISmsSource
{
    /// <summary>Inbox messages from supported bank senders only.</summary>
    Task<IReadOnlyList<SmsMessage>> ReadSinceAsync(DateTimeOffset since, CancellationToken cancellation = default);
}

/// <summary>The device inbox: an SMS source plus permission and change notifications.</summary>
public interface ISmsInbox : ISmsSource
{
    Task<bool> IsAllowedAsync();
    Task<bool> RequestAccessAsync();
    IDisposable Watch(Action onChanged);
}
