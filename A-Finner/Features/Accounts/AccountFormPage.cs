using A_Finner.Core.Models;
using A_Finner.Core.Navigation;
using A_Finner.Core.Storage;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;
using A_Finner.Features.Home;

namespace A_Finner.Features.Accounts;

/// <summary>Adds an account after first run, or edits all data of an existing one.</summary>
public sealed class AccountFormPage : GlassPage, IRequiresUnlock
{
    private readonly VaultService _vault;
    private readonly Navigator _navigator;
    private readonly Picker _bank = new() { Title = "انتخاب بانک", ItemsSource = Banks.All, FontFamily = Tokens.Text.Regular };
    private readonly Entry _title = Glass.Input("مثلاً حساب روزمره", maxLength: 40);
    private readonly Entry _amount = Glass.Input("مثلاً ۵٬۰۰۰٬۰۰۰", Keyboard.Numeric, maxLength: 22);
    private readonly Entry _number = Glass.Input("اختیاری", Keyboard.Numeric, maxLength: 32);
    private string? _editingId;
    // Where saving leads. Going back always leads to account management.
    private Action _done;

    public AccountFormPage(VaultService vault, Navigator navigator)
    {
        (_vault, _navigator) = (vault, navigator);
        _done = () => _navigator.Go<HomePage>();
        _bank.Tint(Picker.TextColorProperty, Tokens.Palette.Ink).Tint(Picker.TitleColorProperty, Tokens.Palette.InkSoft);
        SetHeader("حساب جدید", "پیامک‌های این بانک به این حساب وصل می‌شوند.");
        Body.Add(Glass.Field("نام بانک", _bank));
        Body.Add(Glass.Field("عنوان حساب", _title));
        Body.Add(Glass.Field("موجودی اولیه (تومان)", _amount));
        Body.Add(Glass.Field("شماره حساب", _number));
        SetNavigation(AppNav.For(AppScreen.AccountForm, navigator, vault, save: Save, back: Back));
    }

    /// <summary>Saving returns to <typeparamref name="T"/>, the page the form was opened from.</summary>
    public void ReturnTo<T>() where T : Page => _done = () => _navigator.Go<T>();

    public void Edit(string accountId)
    {
        var account = _vault.GetAccounts().First(a => a.Id == accountId);
        _editingId = account.Id;
        SetHeader("ویرایش حساب", account.Title);
        _bank.SelectedItem = account.BankName;
        _title.Text = account.Title;
        _amount.Text = account.InitialBalanceToman.ToString();
        _number.Text = account.AccountNumber ?? "";
        Body.Add(Glass.Text("پس از ثبت پیامک بانک، موجودی از پیامک خوانده می‌شود.",
            Tokens.Text.Caption, tone: Tokens.Palette.InkSoft));
        SetNavigation(AppNav.For(AppScreen.AccountForm, _navigator, _vault, save: Save, saveLabel: "ذخیره", back: Back));
    }

    private void Save() => Run(async () =>
    {
        if (!_vault.IsUnlocked) return;
        var accounts = _vault.GetAccounts();
        var (account, error) = AccountRules.Build(_editingId ?? Guid.NewGuid().ToString("N"),
            _bank.SelectedItem as string, _title.Text, _amount.Text, _number.Text, accounts);
        ShowError(error);
        if (account is null) return;

        if (_editingId is not null)
        {
            var lost = Ledger.DetachedBy(account, accounts, _vault.GetTransactions());
            if (lost > 0 && !await DisplayAlertAsync("جدا شدن تراکنش‌ها",
                    $"با این تغییر {PersianText.ToPersianDigits(lost.ToString())} تراکنش از این حساب جدا می‌شود.",
                    "ذخیره", "انصراف"))
                return;
        }
        if (!_vault.IsUnlocked) return;
        _vault.SaveAccount(account);
        _done();
    });

    private void Back() => _navigator.Go<ManageAccountsPage>();

    protected override bool OnBackButtonPressed()
    {
        Back();
        return true;
    }
}
