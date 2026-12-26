using A_Finner.Core.Messaging;
using A_Finner.Core.Models;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;
using Microsoft.Maui.Controls.Shapes;

namespace A_Finner.Features.Accounts;

/// <summary>A recyclable history row: built once, refilled for each item it shows. Hold to select.</summary>
internal sealed class TransactionView : ContentView
{
    private readonly Label _kind = Glass.Text("", font: Tokens.Text.Medium);
    private readonly Label _amount = Glass.Text("", font: Tokens.Text.Bold);
    private readonly Label _balance = Glass.Text("", Tokens.Text.Label, tone: Tokens.Palette.InkSoft);
    private readonly Label _date = Glass.Text("", Tokens.Text.Caption, tone: Tokens.Palette.InkSoft);
    private readonly Label _tags = Glass.Text("", Tokens.Text.Label, Tokens.Text.Medium, Tokens.Palette.Firouzeh);
    private readonly Label _description = Glass.Text("", Tokens.Text.Label, tone: Tokens.Palette.InkSoft);
    private readonly Border _outline = new()
    {
        StrokeThickness = 3, InputTransparent = true, IsVisible = false,
        StrokeShape = new RoundRectangle { CornerRadius = Tokens.Radius.Field },
    };

    public TransactionView(Action<HistoryRow> onHold)
    {
        _description.MaxLines = 2;
        _description.LineBreakMode = LineBreakMode.TailTruncation;
        _outline.SetAppTheme<Brush>(Border.StrokeProperty,
            new SolidColorBrush(Tokens.Palette.Firouzeh.Light), new SolidColorBrush(Tokens.Palette.Firouzeh.Dark));

        var card = Glass.Surface(new VerticalStackLayout
        {
            Spacing = Tokens.Space.Xs,
            Children = { _kind, _amount, _balance, _date, _tags, _description },
        }, Tokens.Radius.Field, Tokens.Space.L, shadow: false);
        Content = new Grid { Children = { card, _outline } };

        var hold = new LongPressGestureRecognizer();
        hold.LongPressed += (_, _) => { if (BindingContext is HistoryRow row) onHold(row); };
        GestureRecognizers.Add(hold);
        SemanticProperties.SetHint(this, "برای دسته‌بندی نگه دارید");
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (BindingContext is not HistoryRow(var t, var note, var selected)) return;
        var (label, sign, tone) = t.Kind switch
        {
            TransactionKind.Deposit => ("واریز", "+", Tokens.Palette.Firouzeh),
            TransactionKind.Cashback => ("برگشت پول", "+", Tokens.Palette.Firouzeh),
            _ => ("برداشت", "−", Tokens.Palette.Anar),
        };
        // Word and sign carry the meaning; color only supports it.
        _kind.Text = t.Merchant is null ? label : $"{label}، {t.Merchant}";
        _amount.Text = $"{sign} {PersianText.Toman(t.AmountRial / 10)}";
        _amount.Tint(Label.TextColorProperty, tone);
        _balance.Text = $"مانده: {PersianText.Toman(t.BalanceRial / 10)}";
        _date.Text = BankSmsParser.FormatDate(t.OccurredAtUnix);

        var tags = new[] { note?.Category is { } c ? Categories.Name(c) : null, note?.Label is { } l ? $"#{l}" : null };
        _tags.Text = string.Join(" · ", tags.Where(x => x is not null));
        _tags.IsVisible = _tags.Text.Length > 0;
        _description.Text = note?.Description ?? "";
        _description.IsVisible = note?.Description is not null;
        _outline.IsVisible = selected;
    }
}
