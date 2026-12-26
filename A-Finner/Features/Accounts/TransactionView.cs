using A_Finner.Core.Messaging;
using A_Finner.Core.Models;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;

namespace A_Finner.Features.Accounts;

/// <summary>A compact, recyclable history row: two lines, plus one when the payment has notes.</summary>
internal sealed class TransactionView : HoldableView
{
    private readonly Label _kind = Glass.Text("", Tokens.Text.Label, Tokens.Text.Medium);
    private readonly Label _amount = Glass.Text("", Tokens.Text.Label, Tokens.Text.Bold);
    private readonly Label _date = Glass.Text("", Tokens.Text.Caption, tone: Tokens.Palette.InkSoft);
    private readonly Label _balance = Glass.Text("", Tokens.Text.Caption, tone: Tokens.Palette.InkSoft);
    private readonly Label _note = Glass.Text("", Tokens.Text.Caption, Tokens.Text.Medium, Tokens.Palette.Firouzeh);
    private readonly Border _card;

    public TransactionView(Action<HistoryRow> onHold)
    {
        foreach (var label in new[] { _kind, _note })
        {
            label.MaxLines = 1;
            label.LineBreakMode = LineBreakMode.TailTruncation;
        }

        var grid = new Grid
        {
            ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)],
            RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S,
        };
        grid.Add(_kind);
        grid.Add(_amount, 1);
        grid.Add(_date, 0, 1);
        grid.Add(_balance, 1, 1);
        grid.Add(_note, 0, 2);
        Grid.SetColumnSpan(_note, 2);

        _card = Glass.Surface(grid, Tokens.Radius.Field, Tokens.Space.M, shadow: false);
        Content = _card;
        Held += () => { if (BindingContext is HistoryRow row) onHold(row); };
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
        var kind = t.Merchant is null ? label : $"{label}، {t.Merchant}";
        _kind.Text = selected ? $"✓ {kind}" : kind;
        _amount.Text = $"{sign} {PersianText.Toman(t.AmountRial / 10)}";
        _date.Text = BankSmsParser.FormatDate(t.OccurredAtUnix);
        _balance.Text = $"مانده {PersianText.Toman(t.BalanceRial / 10)}";

        var parts = new[]
        {
            note?.Category is { } c ? Categories.Name(c) : null,
            note?.Label is { } l ? $"#{l}" : null,
            note?.Description?.ReplaceLineEndings(" "),
        };
        _note.Text = string.Join(" · ", parts.Where(x => x is not null));
        _note.IsVisible = _note.Text.Length > 0;

        // A selected row turns solid; every text switches to the color made for that fill.
        Glass.SetSelected(_card, selected);
        Paint(_kind, Tokens.Palette.Ink);
        Paint(_amount, tone);
        Paint(_date, Tokens.Palette.InkSoft);
        Paint(_balance, Tokens.Palette.InkSoft);
        Paint(_note, Tokens.Palette.Firouzeh);

        void Paint(Label target, Tone normal) =>
            target.Tint(Label.TextColorProperty, selected ? Tokens.Palette.OnFirouzeh : normal);
    }
}
