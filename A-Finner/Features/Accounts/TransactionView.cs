using A_Finner.Core.Messaging;
using A_Finner.Core.Models;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;

namespace A_Finner.Features.Accounts;

internal static class TransactionView
{
    public static View Create(SmsTransaction t)
    {
        var (label, sign, tone) = t.Kind switch
        {
            TransactionKind.Deposit => ("واریز", "+", Tokens.Palette.Firouzeh),
            TransactionKind.Cashback => ("برگشت پول", "+", Tokens.Palette.Firouzeh),
            _ => ("برداشت", "−", Tokens.Palette.Anar),
        };
        if (t.Merchant is not null) label += $"، {t.Merchant}";
        // Word and sign carry the meaning; color only supports it.
        return Glass.Surface(new VerticalStackLayout
        {
            Spacing = Tokens.Space.Xs,
            Children =
            {
                Glass.Text(label, font: Tokens.Text.Medium),
                Glass.Text($"{sign} {PersianText.Toman(t.AmountRial / 10)}", font: Tokens.Text.Bold, tone: tone),
                Glass.Text($"مانده: {PersianText.Toman(t.BalanceRial / 10)}", Tokens.Text.Label, tone: Tokens.Palette.InkSoft),
                Glass.Text(BankSmsParser.FormatDate(t.OccurredAtUnix), Tokens.Text.Caption, tone: Tokens.Palette.InkSoft),
            },
        }, Tokens.Radius.Field, Tokens.Space.L);
    }
}
