using A_Finner.Core.Models;
using A_Finner.Core.Security;
using A_Finner.Core.Storage;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;
using A_Finner.Features.Home;

namespace A_Finner.Features.Accounts;

/// <summary>One account: current balance, account number for SMS matching, and history.</summary>
public sealed class AccountPage(VaultService vault, Navigator navigator) : GlassPage, IRequiresUnlock
{
    private const int Shown = 100;
    private readonly Entry _number = Glass.Input("اختیاری", Keyboard.Numeric, maxLength: 32);

    public void Show(string accountId)
    {
        var accounts = vault.GetAccounts();
        var account = accounts.First(a => a.Id == accountId);
        var history = Ledger.History(account, accounts, vault.GetTransactions());

        SetHeader(account.Title, $"بانک {account.BankName}");
        Body.Add(Glass.Surface(new VerticalStackLayout
        {
            Children =
            {
                Glass.Text("موجودی فعلی", Tokens.Text.Label, tone: Tokens.Palette.InkSoft),
                Glass.Text(PersianText.Toman(Ledger.BalanceRial(account, history) / 10),
                    Tokens.Text.Display, Tokens.Text.Bold, Tokens.Palette.Firouzeh),
            },
        }));

        _number.Text = account.AccountNumber ?? "";
        Body.Add(Glass.Field("شماره حساب در پیامک بانک", _number));
        Body.Add(Glass.Button("ذخیره شماره حساب", () => SaveNumber(account), ButtonKind.Glass));

        Body.Add(Glass.Text("تاریخچه", Tokens.Text.Title, Tokens.Text.Medium));
        if (history.Count == 0) Body.Add(Glass.Text("هنوز تراکنشی از پیامک ثبت نشده است.", tone: Tokens.Palette.InkSoft));
        foreach (var t in history.Take(Shown)) Body.Add(TransactionView.Create(t));
        if (history.Count > Shown)
            Body.Add(Glass.Text($"{PersianText.ToPersianDigits(Shown.ToString())} تراکنش آخر نمایش داده شده است.",
                Tokens.Text.Caption, tone: Tokens.Palette.InkSoft));

        Footer.Add(Glass.Button("بازگشت", () => navigator.Go<HomePage>(), ButtonKind.Glass));
    }

    private void SaveNumber(BankAccount account)
    {
        var number = Validation.NormalizeAccountNumber(_number.Text);
        var error = Validation.AccountNumber(_number.Text);
        if (error is null && number is not null && vault.IsUnlocked && vault.GetAccounts()
                .Any(a => a.Id != account.Id && a.BankName == account.BankName && a.AccountNumber == number))
            error = "این شماره حساب برای حساب دیگری ثبت شده است.";
        ShowError(error);
        if (error is not null || !vault.IsUnlocked) return;

        vault.SaveAccount(account with { AccountNumber = number });
        navigator.Go<AccountPage>(p => p.Show(account.Id));
    }

    protected override bool OnBackButtonPressed()
    {
        navigator.Go<HomePage>();
        return true;
    }
}
