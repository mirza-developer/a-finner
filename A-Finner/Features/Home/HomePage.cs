using A_Finner.Core.Messaging;
using A_Finner.Core.Models;
using A_Finner.Core.Security;
using A_Finner.Core.Storage;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;
using A_Finner.Features.Accounts;
using A_Finner.Features.Login;

namespace A_Finner.Features.Home;

public sealed class HomePage : GlassPage, IRequiresUnlock
{
    private readonly VaultService _vault;
    private readonly IBiometricGate _biometric;
    private readonly Navigator _navigator;
    private readonly ISmsInbox _inbox;
    private readonly SmsSync _sync;
    private readonly Switch _fingerprint = new();
    private readonly VerticalStackLayout _content = new() { Spacing = Tokens.Space.L };
    private IDisposable? _watch;
    private bool _syncing, _reading, _again, _smsAllowed;

    public HomePage(VaultService vault, IBiometricGate biometric, Navigator navigator, ISmsInbox inbox, SmsSync sync)
    {
        (_vault, _biometric, _navigator, _inbox, _sync) = (vault, biometric, navigator, inbox, sync);
        SetHeader($"سلام، {vault.GetProfile().Name}", "نمای کلی حساب‌ها");
        Body.Add(_content);
        Render();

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

        Loaded += async (_, _) => await StartSmsAsync();
        Unloaded += (_, _) => { _watch?.Dispose(); _watch = null; };
    }

    /// <summary>Rebuilds the balance cards from the vault.</summary>
    private void Render()
    {
        if (!_vault.IsUnlocked) return;
        var accounts = _vault.GetAccounts();
        var transactions = _vault.GetTransactions();
        var rows = accounts.Select(a => (Account: a, History: Ledger.History(a, accounts, transactions))).ToList();

        _content.Children.Clear();
        _content.Add(Glass.Surface(new VerticalStackLayout
        {
            Children =
            {
                Glass.Text("مجموع موجودی", Tokens.Text.Label, tone: Tokens.Palette.InkSoft),
                Glass.Text(PersianText.Toman(Ledger.Sum(rows.Select(r => Ledger.BalanceRial(r.Account, r.History))) / 10),
                    Tokens.Text.Display, Tokens.Text.Bold, Tokens.Palette.Firouzeh),
            },
        }));

        foreach (var (a, history) in rows)
            _content.Add(Glass.Surface(new VerticalStackLayout
            {
                Spacing = Tokens.Space.Xs,
                Children =
                {
                    Glass.Text(a.Title, Tokens.Text.Title, Tokens.Text.Medium),
                    Glass.Text($"بانک {a.BankName}", Tokens.Text.Label, tone: Tokens.Palette.InkSoft),
                    Glass.Text(PersianText.Toman(Ledger.BalanceRial(a, history) / 10), font: Tokens.Text.Bold),
                    Glass.Button("تاریخچه", () => _navigator.Go<AccountPage>(p => p.Show(a.Id)), ButtonKind.Plain),
                },
            }, Tokens.Radius.Field, Tokens.Space.L));

        var unmatched = transactions.Where(t => Ledger.AccountFor(t, accounts) is null).ToList();
        if (unmatched.Count > 0)
        {
            var sources = unmatched.Select(t => t.AccountNumber is null
                ? $"بانک {t.BankName}" : $"بانک {t.BankName}، حساب {t.AccountNumber}").Distinct();
            _content.Add(Glass.Text(
                $"{PersianText.ToPersianDigits(unmatched.Count.ToString())} تراکنش به حسابی وصل نیست: " +
                $"{string.Join("؛ ", sources)}. حساب را اضافه کنید یا شماره حساب را در «تاریخچه» ثبت کنید.",
                Tokens.Text.Label, tone: Tokens.Palette.InkSoft));
        }
        _content.Add(Glass.Button("افزودن حساب", () => _navigator.Go<AccountFormPage>(), ButtonKind.Glass));

        if (!_smsAllowed)
            _content.Add(Glass.Surface(new VerticalStackLayout
            {
                Spacing = Tokens.Space.M,
                Children =
                {
                    Glass.Text("برای به‌روزرسانی خودکار موجودی، اجازه خواندن پیامک لازم است. فقط پیامک‌های بلو و " +
                               "بانک ملت پردازش می‌شوند و چیزی از گوشی خارج نمی‌شود."),
                    Glass.Button("فعال‌سازی خواندن پیامک", () => Run(EnableSmsAsync)),
                },
            }, Tokens.Radius.Field, Tokens.Space.L));
    }

    private async Task EnableSmsAsync()
    {
        if (await _inbox.RequestAccessAsync()) await StartSmsAsync();
        else ShowError("اجازه داده نشد. از تنظیمات برنامه، مجوز پیامک را فعال کنید.");
    }

    private async Task StartSmsAsync()
    {
        try
        {
            _smsAllowed = await _inbox.IsAllowedAsync();
            if (!_smsAllowed) return;
            _watch ??= _inbox.Watch(async () => await SyncAsync());
            Render();
            await SyncAsync();
        }
        catch (Exception e) { Report(e); }
    }

    /// <summary>Quiet background sync; a change that arrives while reading triggers one more pass.</summary>
    private async Task SyncAsync()
    {
        if (_reading) { _again = true; return; }
        _reading = true;
        try
        {
            do
            {
                _again = false;
                if (!_vault.IsUnlocked) return;
                if (await Task.Run(() => _sync.RunAsync()) > 0) Render();
            } while (_again);
        }
        catch (Exception e) { Report(e); }
        finally { _reading = false; }
    }

    private void Report(Exception e)
    {
        System.Diagnostics.Debug.WriteLine(e.GetType().Name); // never log message contents
        if (_vault.IsUnlocked) ShowError("خواندن پیامک‌ها ممکن نشد.");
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
