using A_Finner.Core.Assistant;
using A_Finner.DesignSystem;

namespace A_Finner.Features.Assistant;

/// <summary>
/// Recyclable chat row. The person's messages are solid firouzeh at the start (right),
/// the assistant's are glass at the end (left).
/// </summary>
internal sealed class ChatBubble : ContentView
{
    private readonly Label _text = Glass.Text("");
    private readonly Border _surface;

    public ChatBubble()
    {
        _surface = Glass.Surface(_text, Tokens.Radius.Field, Tokens.Space.M, shadow: false);
        Content = _surface;
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (BindingContext is not ChatMessage message) return;

        _text.Text = message.Text;
        _text.Tint(Label.TextColorProperty,
            message.FromUser ? Tokens.Palette.OnFirouzeh : Tokens.Palette.Ink);
        Glass.SetSelected(_surface, message.FromUser); // the solid firouzeh fill
        _surface.HorizontalOptions = message.FromUser ? LayoutOptions.Start : LayoutOptions.End;
        // The inset on the far side tells the two speakers apart.
        _surface.Margin = message.FromUser
            ? new Thickness(0, 0, Tokens.Space.Xxl, 0)
            : new Thickness(Tokens.Space.Xxl, 0, 0, 0);
        SemanticProperties.SetDescription(_surface, $"{(message.FromUser ? "شما" : "دستیار")}: {message.Text}");
    }
}
