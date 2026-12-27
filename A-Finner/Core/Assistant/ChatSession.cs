namespace A_Finner.Core.Assistant;

public sealed record ChatMessage(string Text, bool FromUser);

/// <summary>The AI service. It gets the person's text only, never vault data.</summary>
public interface IAssistant
{
    Task<string> ReplyAsync(string message, CancellationToken cancellation = default);
}

/// <summary>Fixed answer until a real service exists. Uses no network.</summary>
public sealed class PlaceholderAssistant : IAssistant
{
    public const string Reply =
        "دستیار هوشمند هنوز آماده نیست. این یک پاسخ نمونه است تا ظاهر گفتگو را ببینید.";

    public Task<string> ReplyAsync(string message, CancellationToken cancellation = default) => Task.FromResult(Reply);
}

/// <summary>One conversation, kept in memory only.</summary>
public sealed class ChatSession(IAssistant assistant)
{
    public const int MaxLength = 1000;
    private readonly List<ChatMessage> _messages = [];

    public IReadOnlyList<ChatMessage> Messages => _messages;

    /// <returns>False when there was nothing to send.</returns>
    public async Task<bool> SendAsync(string? text, CancellationToken cancellation = default)
    {
        var clean = text?.Trim() ?? "";
        if (clean.Length == 0) return false;
        if (clean.Length > MaxLength) clean = clean[..MaxLength];
        _messages.Add(new ChatMessage(clean, true));
        _messages.Add(new ChatMessage(await assistant.ReplyAsync(clean, cancellation), false));
        return true;
    }
}
