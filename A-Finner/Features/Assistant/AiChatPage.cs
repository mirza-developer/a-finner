using System.Collections.ObjectModel;
using A_Finner.Core.Assistant;
using A_Finner.Core.Navigation;
using A_Finner.Core.Storage;
using A_Finner.DesignSystem;
using A_Finner.Features.Home;

namespace A_Finner.Features.Assistant;

/// <summary>Chat with the assistant. The conversation lives only as long as the page.</summary>
public sealed class AiChatPage : GlassPage, IRequiresUnlock
{
    private static readonly string[] Starters =
        ["این ماه بیشتر کجا خرج کردم؟", "چطور پس‌انداز کنم؟", "خلاصه حساب‌هایم"];

    private readonly VaultService _vault;
    private readonly Navigator _navigator;
    private readonly ChatSession _session;
    private readonly ObservableCollection<ChatMessage> _messages = [];
    private readonly Entry _input = Glass.Input("پیام خود را بنویسید", maxLength: ChatSession.MaxLength);
    private readonly CollectionView _list;

    public AiChatPage(VaultService vault, Navigator navigator, IAssistant assistant)
    {
        (_vault, _navigator) = (vault, navigator);
        _session = new ChatSession(assistant);
        SetHeader("دستیار هوشمند", "نسخه نمایشی؛ پاسخ‌ها واقعی نیستند.");
        UseCompactSpacing();

        var starters = new VerticalStackLayout { Spacing = Tokens.Space.S, VerticalOptions = LayoutOptions.End };
        foreach (var starter in Starters)
            starters.Add(Glass.Button(starter, () => _input.Text = starter, ButtonKind.Glass));

        _list = new CollectionView
        {
            ItemsSource = _messages,
            ItemTemplate = new DataTemplate(() => new ChatBubble()),
            ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Vertical) { ItemSpacing = Tokens.Space.S },
            ItemsUpdatingScrollMode = ItemsUpdatingScrollMode.KeepLastItemInView,
            EmptyView = starters,
        };
        SetContent(_list);

        _input.ReturnType = ReturnType.Send;
        _input.Completed += (_, _) => Run(SendAsync);
        SemanticProperties.SetDescription(_input, "پیام");
        var send = Glass.Button("ارسال", () => Run(SendAsync));
        var composer = new Grid
        {
            ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S,
        };
        composer.Add(Glass.Surface(_input, Tokens.Radius.Field, Tokens.Space.Xs, shadow: false));
        composer.Add(send, 1);
        Footer.Add(composer);

        SetNavigation(AppNav.For(AppScreen.Assistant, navigator, vault));
    }

    private async Task SendAsync()
    {
        if (!_vault.IsUnlocked) return;
        var shown = _session.Messages.Count;
        if (!await _session.SendAsync(_input.Text)) return;
        _input.Text = "";
        foreach (var message in _session.Messages.Skip(shown)) _messages.Add(message);
        SemanticScreenReader.Announce(_session.Messages[^1].Text);
    }

    protected override bool OnBackButtonPressed()
    {
        _navigator.Go<HomePage>();
        return true;
    }
}
