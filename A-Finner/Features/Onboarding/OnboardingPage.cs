using A_Finner.Core.Models;
using A_Finner.Core.Security;
using A_Finner.Core.Storage;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;
using A_Finner.Features.Home;

namespace A_Finner.Features.Onboarding;

/// <summary>Five steps: name, age, bank accounts, credentials, fingerprint. Nothing is saved until the end.</summary>
public sealed class OnboardingPage : GlassPage
{
    private static readonly string[] Banks =
    [
        "ملی ایران", "ملت", "تجارت", "صادرات ایران", "سپه", "مسکن", "کشاورزی", "رفاه کارگران", "پاسارگاد",
        "پارسیان", "سامان", "اقتصاد نوین", "شهر", "سینا", "دی", "رسالت", "مهر ایران", "بلوبانک", "سایر",
    ];
    private const int Steps = 5;

    private readonly VaultService _vault;
    private readonly IBiometricGate _biometric;
    private readonly Navigator _navigator;

    private readonly Entry _name = Glass.Input("مثلاً سارا", maxLength: 60);
    private readonly Entry _age = Glass.Input("مثلاً ۳۰", Keyboard.Numeric, maxLength: 3);
    private readonly Picker _bank = new() { Title = "انتخاب بانک", ItemsSource = Banks, FontFamily = Tokens.Text.Regular };
    private readonly Entry _accountTitle = Glass.Input("مثلاً حساب حقوق", maxLength: 40);
    private readonly Entry _amount = Glass.Input("مثلاً ۵٬۰۰۰٬۰۰۰", Keyboard.Numeric, maxLength: 22);
    private readonly Entry _username = Glass.Input("نام کاربری", Keyboard.Plain, maxLength: 32);
    private readonly Entry _password = Glass.Input("حداقل ۸ نویسه، حرف و عدد", secret: true);
    private readonly Entry _confirm = Glass.Input("تکرار رمز عبور", secret: true);
    private readonly Switch _fingerprint = new();
    private readonly List<BankAccount> _accounts = [];
    private readonly VerticalStackLayout _accountList = new() { Spacing = Tokens.Space.S };
    private readonly View?[] _pages = new View?[Steps];
    private int _step;

    public OnboardingPage(VaultService vault, IBiometricGate biometric, Navigator navigator)
    {
        (_vault, _biometric, _navigator) = (vault, biometric, navigator);
        _bank.Tint(Picker.TextColorProperty, Tokens.Palette.Ink).Tint(Picker.TitleColorProperty, Tokens.Palette.InkSoft);
        Render();
    }

    private void Render()
    {
        var (title, subtitle) = _step switch
        {
            0 => ("خوش آمدید", "نام شما چیست؟"),
            1 => ("سن شما", "چند سال دارید؟"),
            2 => ("حساب‌های بانکی", "حداقل یک حساب با موجودی اولیه اضافه کنید."),
            3 => ("امنیت حساب", "رمز عبور قابل بازیابی نیست؛ آن را به خاطر بسپارید."),
            _ => ("اثر انگشت", "برای ورود سریع‌تر، در صورت تمایل فعال کنید."),
        };
        SetHeader(title, $"مرحله {PersianText.ToPersianDigits($"{_step + 1} از {Steps}")}. {subtitle}");

        Body.Children.Clear();
        var progress = new ProgressBar { Progress = (_step + 1d) / Steps };
        progress.Tint(ProgressBar.ProgressColorProperty, Tokens.Palette.Firouzeh);
        Body.Add(progress);

        Body.Add(_pages[_step] ??= BuildStep(_step));

        Footer.Children.Clear();
        Footer.Add(Glass.Button(_step == Steps - 1 ? "ساخت حساب" : "ادامه", Next));
        if (_step > 0) Footer.Add(Glass.Button("مرحله قبل", Back, ButtonKind.Plain));
    }

    private View BuildStep(int step)
    {
        var panel = new VerticalStackLayout { Spacing = Tokens.Space.L };
        switch (step)
        {
            case 0: panel.Add(Glass.Field("نام", _name)); break;
            case 1: panel.Add(Glass.Field("سن", _age)); break;
            case 2:
                panel.Add(_accountList);
                panel.Add(Glass.Field("نام بانک", _bank));
                panel.Add(Glass.Field("عنوان حساب", _accountTitle));
                panel.Add(Glass.Field("موجودی اولیه (تومان)", _amount));
                panel.Add(Glass.Button("افزودن حساب", () => TryAddAccount(), ButtonKind.Glass));
                break;
            case 3:
                panel.Add(Glass.Field("نام کاربری", _username));
                panel.Add(Glass.Field("رمز عبور", _password));
                panel.Add(Glass.Field("تکرار رمز عبور", _confirm));
                break;
            default:
                _fingerprint.IsEnabled = _biometric.IsSupported;
                panel.Add(Glass.SwitchRow("ورود با اثر انگشت", _fingerprint));
                break;
        }
        return panel;
    }

    private bool TryAddAccount()
    {
        var title = _accountTitle.Text?.Trim() ?? "";
        var error = _bank.SelectedItem is not string ? "بانک را انتخاب کنید."
            : title.Length == 0 ? "عنوان حساب را وارد کنید."
            : !PersianText.TryParseAmount(_amount.Text, out _) ? "موجودی را به تومان و بدون اعشار وارد کنید."
            : null;
        ShowError(error);
        if (error is not null) return false;

        PersianText.TryParseAmount(_amount.Text, out var amount);
        _accounts.Add(new BankAccount(Guid.NewGuid().ToString("N"), (string)_bank.SelectedItem!, title, amount));
        _bank.SelectedIndex = -1;
        _accountTitle.Text = _amount.Text = "";
        RenderAccounts();
        return true;
    }

    private void RenderAccounts()
    {
        _accountList.Children.Clear();
        foreach (var account in _accounts)
        {
            var row = new VerticalStackLayout
            {
                Children =
                {
                    Glass.Text($"{account.Title}، بانک {account.BankName}", font: Tokens.Text.Medium),
                    Glass.Text(PersianText.Toman(account.InitialBalanceToman), tone: Tokens.Palette.InkSoft),
                    Glass.Button("حذف", () => { _accounts.Remove(account); RenderAccounts(); }, ButtonKind.Danger),
                },
            };
            _accountList.Add(Glass.Surface(row, Tokens.Radius.Field, Tokens.Space.L));
        }
    }

    private void Next()
    {
        var error = _step switch
        {
            0 => Validation.Name(_name.Text),
            1 => Validation.Age(_age.Text),
            3 => Validation.Username(_username.Text) ?? Validation.Password(_password.Text)
                 ?? (Validation.NormalizePassword(_password.Text) == Validation.NormalizePassword(_confirm.Text)
                     ? null : "تکرار رمز عبور یکسان نیست."),
            _ => null,
        };
        // A half-filled account form is added (or reported) instead of silently dropped.
        if (_step == 2)
        {
            var typing = _bank.SelectedIndex >= 0 || !string.IsNullOrWhiteSpace(_accountTitle.Text)
                         || !string.IsNullOrWhiteSpace(_amount.Text);
            if (typing && !TryAddAccount()) return;
            if (_accounts.Count == 0) error = "حداقل یک حساب بانکی اضافه کنید.";
        }

        ShowError(error);
        if (error is not null) return;
        if (_step < Steps - 1) { _step++; Render(); }
        else Run(FinishAsync);
    }

    private async Task FinishAsync()
    {
        var profile = new UserProfile(_name.Text!.Trim(), int.Parse(PersianText.ToLatinDigits(_age.Text).Trim()));
        var (user, password) = (_username.Text!, _password.Text!);
        var accounts = _accounts.ToList();
        // Key derivation is deliberately slow; keep it off the UI thread.
        await Task.Run(() => _vault.Create(user, password, profile, accounts));
        _password.Text = _confirm.Text = "";

        if (_fingerprint.IsToggled)
        {
            // The account already exists, so a fingerprint failure must not block entry.
            try
            {
                var key = _vault.ExportKeyForWrapping();
                var blob = await _biometric.WrapAsync(key);
                Array.Clear(key);
                if (blob is { } b) _vault.EnableBiometric(b.Iv, b.Wrapped);
                else await DisplayAlertAsync("اثر انگشت فعال نشد", "بعداً از صفحه اصلی می‌توانید فعال کنید.", "باشه");
            }
            catch (Exception)
            {
                await DisplayAlertAsync("اثر انگشت فعال نشد", "بعداً از صفحه اصلی می‌توانید فعال کنید.", "باشه");
            }
        }
        _navigator.Go<HomePage>();
    }

    private void Back()
    {
        _step--;
        Render();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_step == 0) return base.OnBackButtonPressed();
        Back();
        return true;
    }
}
