using A_Finner.Core.Messaging;
using A_Finner.Core.Models;
using A_Finner.Core.Navigation;
using A_Finner.Core.Storage;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;
using A_Finner.Features.Accounts;
using A_Finner.Features.Settings;

namespace A_Finner.Features.Home;

public sealed class HomePage : GlassPage, IRequiresUnlock
{
    private readonly VaultService _vault;
    private readonly Navigator _navigator;
    private readonly ISmsInbox _inbox;
    private readonly SmsSync _sync;
    private readonly VerticalStackLayout _content = new() { Spacing = Tokens.Space.L };
    private readonly Dictionary<string, AccountCard> _cards = [];
    private string? _selectedId;
    private IDisposable? _watch;
    private bool _reading, _again, _smsAllowed;

    public HomePage(VaultService vault, Navigator navigator, ISmsInbox inbox, SmsSync sync)
    {
        (_vault, _navigator, _inbox, _sync) = (vault, navigator, inbox, sync);
        SetHeaderLogo();
        Body.Add(_content);
        SetNavigation(AppNav.For(AppScreen.Home, navigator, vault));

        Loaded += async (_, _) =>
        {
            try
            {
                await Task.Run(() => _vault.GetTransactions()); // decrypt once, off the UI thread
                Render();
                await StartSmsAsync();
            }
            catch (Exception e) { Report(e); }
        };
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

        _cards.Clear();
        foreach (var (a, history) in rows)
        {
            var card = new AccountCard(a, Ledger.BalanceRial(a, history), () => Select(a.Id), () => OpenHistory(a.Id));
            card.SetSelected(a.Id == _selectedId);
            _cards[a.Id] = card;
            _content.Add(card);
        }

        var unmatched = transactions.Where(t => Ledger.AccountFor(t, accounts) is null).ToList();
        if (unmatched.Count > 0)
        {
            var sources = unmatched.Select(t => t.AccountNumber is null
                ? $"بانک {t.BankName}" : $"بانک {t.BankName}، حساب {t.AccountNumber}").Distinct();
            _content.Add(Glass.Text(
                $"{PersianText.ToPersianDigits(unmatched.Count.ToString())} تراکنش به حسابی وصل نیست: " +
                $"{string.Join("؛ ", sources)}. حساب را از تنظیمات اضافه کنید، یا روی حساب نگه دارید و شماره حساب را ویرایش کنید.",
                Tokens.Text.Label, tone: Tokens.Palette.InkSoft));
        }

        if (!_smsAllowed)
            _content.Add(Glass.Surface(new VerticalStackLayout
            {
                Spacing = Tokens.Space.S,
                Children =
                {
                    Glass.Text("خواندن پیامک بانک غیرفعال است."),
                    Glass.Button("فعال‌سازی در تنظیمات", () => _navigator.Go<SettingsPage>(), ButtonKind.Plain),
                },
            }, Tokens.Radius.Field, Tokens.Space.L));
    }

    private void OpenHistory(string id) => _navigator.Go<AccountPage>(p => p.Show(id));

    private void Select(string id)
    {
        if (!_vault.IsUnlocked) return;
        _selectedId = id;
        foreach (var (cardId, card) in _cards) card.SetSelected(cardId == id);
        SemanticScreenReader.Announce("حساب انتخاب شد");
        SetNavigation(AppNav.ForAccount(
            () => _navigator.Go<AccountFormPage>(p => p.Edit(id)), () => OpenHistory(id), Deselect));
    }

    private void Deselect()
    {
        _selectedId = null;
        foreach (var card in _cards.Values) card.SetSelected(false);
        SetNavigation(AppNav.For(AppScreen.Home, _navigator, _vault));
    }

    protected override bool OnBackButtonPressed()
    {
        if (_selectedId is null) return base.OnBackButtonPressed();
        Deselect();
        return true;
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
}
