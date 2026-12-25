using A_Finner.Core.Security;
using A_Finner.Core.Storage;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;
using A_Finner.Features.Login;

namespace A_Finner.Features.Home;

public sealed class HomePage : GlassPage
{
    private readonly VaultService _vault;
    private readonly IBiometricGate _biometric;
    private readonly Switch _fingerprint = new();
    private bool _syncing;

    public HomePage(VaultService vault, IBiometricGate biometric, Navigator navigator)
    {
        (_vault, _biometric) = (vault, biometric);
        var profile = vault.GetProfile();
        var accounts = vault.GetAccounts();
        SetHeader($"سلام، {profile.Name}", "نمای کلی حساب‌ها");

        // Saturating sum: absurdly large inputs must not crash the screen.
        var total = accounts.Aggregate(0L, (sum, a) =>
            a.InitialBalanceToman > long.MaxValue - sum ? long.MaxValue : sum + a.InitialBalanceToman);
        Body.Add(Glass.Surface(new VerticalStackLayout
        {
            Children =
            {
                Glass.Text("مجموع موجودی اولیه", Tokens.Text.Label, tone: Tokens.Palette.InkSoft),
                Glass.Text(PersianText.Toman(total), Tokens.Text.Display, Tokens.Text.Bold, Tokens.Palette.Firouzeh),
            },
        }));

        foreach (var a in accounts)
            Body.Add(Glass.Surface(new VerticalStackLayout
            {
                Spacing = Tokens.Space.Xs,
                Children =
                {
                    Glass.Text(a.Title, Tokens.Text.Title, Tokens.Text.Medium),
                    Glass.Text($"بانک {a.BankName}", Tokens.Text.Label, tone: Tokens.Palette.InkSoft),
                    Glass.Text(PersianText.Toman(a.InitialBalanceToman), font: Tokens.Text.Bold),
                },
            }, Tokens.Radius.Field, Tokens.Space.L));

        if (biometric.IsSupported)
        {
            _fingerprint.IsToggled = vault.HasBiometric;
            _fingerprint.Toggled += (_, e) => { if (!_syncing) Run(() => SetFingerprintAsync(e.Value)); };
            Body.Add(Glass.SwitchRow("ورود با اثر انگشت", _fingerprint));
        }

        Footer.Add(Glass.Button("قفل و خروج", () =>
        {
            vault.Lock();
            navigator.Go<LoginPage>();
        }, ButtonKind.Glass));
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
            _syncing = true;
            _fingerprint.IsToggled = false;
            _syncing = false;
            ShowError("اثر انگشت فعال نشد. ابتدا در تنظیمات دستگاه اثر انگشت ثبت کنید.");
        }
    }
}
