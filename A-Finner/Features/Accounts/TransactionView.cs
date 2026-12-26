using A_Finner.Core.Messaging;
using A_Finner.Core.Models;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;

namespace A_Finner.Features.Accounts;

/// <summary>A recyclable history row: built once, refilled for each transaction it shows.</summary>
internal sealed class TransactionView : ContentView
{
    private readonly Label _kind = Glass.Text("", font: Tokens.Text.Medium);
    private readonly Label _amount = Glass.Text("", font: Tokens.Text.Bold);
    private readonly Label _balance = Glass.Text("", Tokens.Text.Label, tone: Tokens.Palette.InkSoft);
    private readonly Label _date = Glass.Text("", Tokens.Text.Caption, tone: Tokens.Palette.InkSoft);

    public TransactionView() => Content = Glass.Surface(new VerticalStackLayout
    {
        Spacing = Tokens.Space.Xs,
        Children = { _kind, _amount, _balance, _date },
    }, Tokens.Radius.Field, Tokens.Space.L, shadow: false);

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (BindingContext is not SmsTransaction t) return;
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
    }
}
