using A_Finner.Core.Appearance;
using A_Finner.Core.Messaging;
using A_Finner.Core.Navigation;
using A_Finner.Core.Security;
using A_Finner.Core.Storage;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;
using A_Finner.Features.Accounts;
using A_Finner.Features.Home;

namespace A_Finner.Features.Settings;

/// <summary>New account, theme, fingerprint sign-in and bank SMS access.</summary>
public sealed class SettingsPage : GlassPage, IRequiresUnlock
{
    private readonly VaultService _vault;
    private readonly IBiometricGate _biometric;
    private readonly Navigator _navigator;
    private readonly ISmsInbox _inbox;
    private readonly SmsSync _sync;
    private readonly Switch _fingerprint = new();
    private readonly Label _smsStatus = Glass.Text("", Tokens.Text.Label, tone: Tokens.Palette.InkSoft);
    private readonly Button _smsButton;
    private readonly Switch _darkMode = new();
    private readonly Button _followSystem;
    private bool _reverting, _smsAllowed, _syncingTheme;

    public SettingsPage(VaultService vault, IBiometricGate biometric, Navigator navigator, ISmsInbox inbox, SmsSync sync)
    {
        (_vault, _biometric, _navigator, _inbox, _sync) = (vault, biometric, navigator, inbox, sync);
        SetHeader("تنظیمات", "حساب، ظاهر، امنیت و پیامک بانک");

        Body.Add(Glass.Button("حساب جدید",
            () => navigator.Go<AccountFormPage>(p => p.ReturnTo<SettingsPage>()), ButtonKind.Glass));

        _darkMode.Toggled += (_, e) =>
        {
            if (!_syncingTheme) ChooseTheme(e.Value ? ThemeMode.Dark : ThemeMode.Light);
        };
        _followSystem = Glass.Button("هماهنگ با گوشی", () => ChooseTheme(ThemeMode.System), ButtonKind.Plain);
        Body.Add(Glass.SwitchRow("حالت تاریک", _darkMode));
        Body.Add(_followSystem);
        ShowThemeState();

        if (biometric.IsSupported)
        {
            _fingerprint.IsToggled = vault.HasBiometric;
            _fingerprint.Toggled += (_, e) => { if (!_reverting) Run(() => SetFingerprintAsync(e.Value)); };
            Body.Add(Glass.SwitchRow("ورود با اثر انگشت", _fingerprint));
        }
        else Body.Add(Glass.Text("این دستگاه حسگر اثر انگشت ندارد.", tone: Tokens.Palette.InkSoft));

        _smsButton = Glass.Button("فعال‌سازی خواندن پیامک", () => Run(SmsActionAsync), ButtonKind.Glass);
        Body.Add(Glass.Surface(new VerticalStackLayout
        {
            Spacing = Tokens.Space.M,
            Children =
            {
                Glass.Text("پیامک بانک", Tokens.Text.Title, Tokens.Text.Medium),
                Glass.Text("برای به‌روزرسانی خودکار موجودی. فقط پیامک‌های بلو و بانک ملت پردازش می‌شوند و " +
                           "چیزی از گوشی خارج نمی‌شود."),
                _smsStatus,
                _smsButton,
            },
        }, Tokens.Radius.Field, Tokens.Space.L));
        Body.Add(Glass.Text("برنامه ۳۰ ثانیه پس از رفتن به پس‌زمینه قفل می‌شود.",
            Tokens.Text.Label, tone: Tokens.Palette.InkSoft));

        SetNavigation(AppNav.For(AppScreen.Settings, navigator, vault));
        Loaded += (_, _) => Run(async () => ShowSmsState(await _inbox.IsAllowedAsync()));
    }

    private void ChooseTheme(ThemeMode mode)
    {
        ThemeSwitcher.Choose(mode);
        ShowThemeState();
    }

    private void ShowThemeState()
    {
        _syncingTheme = true;
        _darkMode.IsToggled = ThemeSwitcher.IsDark;
        _syncingTheme = false;
        _followSystem.IsVisible = ThemeSwitcher.Mode != ThemeMode.System;
    }

    private void ShowSmsState(bool allowed)
    {
        _smsAllowed = allowed;
        _smsStatus.Text = allowed ? "وضعیت: فعال" : "وضعیت: غیرفعال";
        _smsButton.Text = allowed ? "همگام‌سازی اکنون" : "فعال‌سازی خواندن پیامک";
    }

    private async Task SmsActionAsync()
    {
        if (!_smsAllowed)
        {
            if (!await _inbox.RequestAccessAsync())
            {
                ShowError("اجازه داده نشد. از تنظیمات اندروید، مجوز پیامک برنامه را فعال کنید.");
                return;
            }
            ShowSmsState(true);
        }
        ShowError(null);
        var added = await Task.Run(() => _sync.RunAsync());
        _smsStatus.Text = $"وضعیت: فعال. {PersianText.ToPersianDigits(added.ToString())} تراکنش جدید ثبت شد.";
    }

    private async Task SetFingerprintAsync(bool enable)
    {
        if (!enable)
        {
            _vault.DisableBiometric();
            return;
        }
        var key = _vault.ExportKeyForWrapping();
        var blob = await _biometric.WrapAsync(key);
        Array.Clear(key);
        if (blob is { } b) _vault.EnableBiometric(b.Iv, b.Wrapped);
        else
        {
            _reverting = true;
            _fingerprint.IsToggled = false;
            _reverting = false;
            ShowError("اثر انگشت فعال نشد. ابتدا در تنظیمات دستگاه اثر انگشت ثبت کنید.");
        }
    }

    protected override bool OnBackButtonPressed()
    {
        _navigator.Go<HomePage>();
        return true;
    }
}
