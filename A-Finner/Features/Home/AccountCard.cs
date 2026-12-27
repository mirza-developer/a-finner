using A_Finner.Core.Models;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;

namespace A_Finner.Features.Home;

/// <summary>One account on the main or manage page. Hold to select it.</summary>
internal sealed class AccountCard : HoldableView
{
    private readonly Label _title, _bank, _balance;
    private readonly Button? _history;
    private readonly Border _card;

    public AccountCard(BankAccount account, long balanceRial, Action hold, Action? history = null,
        string hint = "برای ویرایش نگه دارید")
    {
        _title = Glass.Text(account.Title, Tokens.Text.Title, Tokens.Text.Medium);
        _bank = Glass.Text($"بانک {account.BankName}", Tokens.Text.Label, tone: Tokens.Palette.InkSoft);
        _balance = Glass.Text(PersianText.Toman(balanceRial / 10), font: Tokens.Text.Bold);
        var rows = new VerticalStackLayout { Spacing = Tokens.Space.Xs, Children = { _title, _bank, _balance } };
        if (history is not null)
        {
            _history = Glass.Button("تاریخچه", history, ButtonKind.Plain);
            rows.Add(_history);
        }
        _card = Glass.Surface(rows, Tokens.Radius.Field, Tokens.Space.L);
        Content = _card;
        Held += hold;
        SemanticProperties.SetHint(this, hint);
    }

    public void SetSelected(bool selected)
    {
        Glass.SetSelected(_card, selected);
        var on = Tokens.Palette.OnFirouzeh;
        _title.Tint(Label.TextColorProperty, selected ? on : Tokens.Palette.Ink);
        _bank.Tint(Label.TextColorProperty, selected ? on : Tokens.Palette.InkSoft);
        _balance.Tint(Label.TextColorProperty, selected ? on : Tokens.Palette.Ink);
        _history?.Tint(Button.TextColorProperty, selected ? on : Tokens.Palette.Firouzeh);
    }
}
