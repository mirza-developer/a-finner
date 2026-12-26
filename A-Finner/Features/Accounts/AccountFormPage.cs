using A_Finner.Core.Models;
using A_Finner.Core.Security;
using A_Finner.Core.Storage;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;
using A_Finner.Features.Home;

namespace A_Finner.Features.Accounts;

/// <summary>Adds an account after first run, for example when SMS arrives from a new bank.</summary>
public sealed class AccountFormPage : GlassPage, IRequiresUnlock
{
    private readonly VaultService _vault;
    private readonly Navigator _navigator;
    private readonly Picker _bank = new() { Title = "انتخاب بانک", ItemsSource = Banks.All, FontFamily = Tokens.Text.Regular };
    private readonly Entry _title = Glass.Input("مثلاً حساب روزمره", maxLength: 40);
    private readonly Entry _amount = Glass.Input("مثلاً ۵٬۰۰۰٬۰۰۰", Keyboard.Numeric, maxLength: 22);
    private readonly Entry _number = Glass.Input("اختیاری", Keyboard.Numeric, maxLength: 32);

    public AccountFormPage(VaultService vault, Navigator navigator)
    {
        (_vault, _navigator) = (vault, navigator);
        _bank.Tint(Picker.TextColorProperty, Tokens.Palette.Ink).Tint(Picker.TitleColorProperty, Tokens.Palette.InkSoft);
        SetHeader("حساب جدید", "پیامک‌های این بانک به این حساب وصل می‌شوند.");
        Body.Add(Glass.Field("نام بانک", _bank));
        Body.Add(Glass.Field("عنوان حساب", _title));
        Body.Add(Glass.Field("موجودی اولیه (تومان)", _amount));
        Body.Add(Glass.Field("شماره حساب", _number));
        Footer.Add(Glass.Button("افزودن حساب", Save));
        Footer.Add(Glass.Button("بازگشت", () => navigator.Go<HomePage>(), ButtonKind.Plain));
    }

    private void Save()
    {
        var title = _title.Text?.Trim() ?? "";
        var number = Validation.NormalizeAccountNumber(_number.Text);
        var error = _bank.SelectedItem is not string ? "بانک را انتخاب کنید."
            : title.Length == 0 ? "عنوان حساب را وارد کنید."
            : !PersianText.TryParseAmount(_amount.Text, out _) ? "موجودی را به تومان و بدون اعشار وارد کنید."
            : Validation.AccountNumber(_number.Text);
        if (error is null && number is not null && _vault.IsUnlocked && _vault.GetAccounts()
                .Any(a => a.BankName == (string)_bank.SelectedItem! && a.AccountNumber == number))
            error = "این شماره حساب قبلاً ثبت شده است.";
        ShowError(error);
        if (error is not null || !_vault.IsUnlocked) return;

        PersianText.TryParseAmount(_amount.Text, out var amount);
        _vault.SaveAccount(new BankAccount(Guid.NewGuid().ToString("N"), (string)_bank.SelectedItem!,
            title, amount, number));
        _navigator.Go<HomePage>();
    }

    protected override bool OnBackButtonPressed()
    {
        _navigator.Go<HomePage>();
        return true;
    }
}
