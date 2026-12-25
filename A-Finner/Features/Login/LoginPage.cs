using A_Finner.Core.Security;
using A_Finner.Core.Storage;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;
using A_Finner.Features.Home;
using A_Finner.Features.Onboarding;

namespace A_Finner.Features.Login;

public sealed class LoginPage : GlassPage
{
    private readonly VaultService _vault;
    private readonly IBiometricGate _biometric;
    private readonly Navigator _navigator;
    private readonly Entry _username = Glass.Input("نام کاربری", Keyboard.Plain, maxLength: 32);
    private readonly Entry _password = Glass.Input("رمز عبور", secret: true);
    private bool _prompted;

    public LoginPage(VaultService vault, IBiometricGate biometric, Navigator navigator)
    {
        (_vault, _biometric, _navigator) = (vault, biometric, navigator);
        SetHeader("ورود", "برای دیدن حساب‌هایتان وارد شوید.");
        Body.Add(Glass.Field("نام کاربری", _username));
        Body.Add(Glass.Field("رمز عبور", _password));
        _password.Completed += (_, _) => Run(LoginAsync);

        Footer.Add(Glass.Button("ورود", () => Run(LoginAsync)));
        if (_vault.HasBiometric)
            Footer.Add(Glass.Button("ورود با اثر انگشت", () => Run(FingerprintAsync), ButtonKind.Glass));
        Footer.Add(Glass.Button("رمز را فراموش کرده‌ام", () => Run(ResetAsync), ButtonKind.Plain));

        Loaded += async (_, _) =>
        {
            if (_prompted || !_vault.HasBiometric) return;
            _prompted = true;
            await Task.Delay(300); // let the activity gain focus before showing the system sheet
            Run(FingerprintAsync);
        };
    }

    private async Task LoginAsync()
    {
        var (user, password) = (_username.Text ?? "", _password.Text ?? "");
        if (user.Length == 0 || password.Length == 0)
        {
            ShowError("نام کاربری و رمز عبور را وارد کنید.");
            return;
        }
        var result = await Task.Run(() => _vault.Login(user, password));
        _password.Text = "";
        if (result.Status == LoginStatus.Success) _navigator.Go<HomePage>();
        else if (result.Status == LoginStatus.LockedOut)
            ShowError($"تلاش‌های ناموفق زیاد. {PersianText.ToPersianDigits(Math.Ceiling(result.Wait.TotalSeconds).ToString())} ثانیه صبر کنید.");
        else ShowError("نام کاربری یا رمز عبور اشتباه است.");
    }

    private async Task FingerprintAsync()
    {
        if (_vault.GetBiometricBlob() is not { } blob) return;
        try
        {
            var key = await _biometric.UnwrapAsync(blob.Iv, blob.Wrapped);
            if (key is null) return; // cancelled: the password form is already visible
            if (_vault.UnlockWithKey(key)) _navigator.Go<HomePage>();
            else ShowError("ورود با اثر انگشت ممکن نشد. رمز عبور را وارد کنید.");
        }
        catch (BiometricInvalidatedException)
        {
            _vault.DisableBiometric();
            ShowError("اثر انگشت‌های دستگاه تغییر کرده است. با رمز وارد شوید و دوباره فعال کنید.");
        }
    }

    private async Task ResetAsync()
    {
        var sure = await DisplayAlertAsync("حذف همه اطلاعات",
            "رمز عبور قابل بازیابی نیست. تنها راه، حذف همیشگی همه اطلاعات این برنامه است.", "حذف همه", "انصراف");
        if (!sure) return;
        _vault.Reset();
        _navigator.Go<OnboardingPage>();
    }
}
