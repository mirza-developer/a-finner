using A_Finner.Core.Models;
using A_Finner.Core.Navigation;
using A_Finner.Core.Storage;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;
using A_Finner.Features.Home;
using A_Finner.Features.Settings;

namespace A_Finner.Features.Accounts;

/// <summary>All accounts. Hold one to update or delete it.</summary>
public sealed class ManageAccountsPage : GlassPage, IRequiresUnlock
{
    private readonly VaultService _vault;
    private readonly Navigator _navigator;
    private readonly Dictionary<string, AccountCard> _cards = [];
    private string? _selectedId;

    public ManageAccountsPage(VaultService vault, Navigator navigator)
    {
        (_vault, _navigator) = (vault, navigator);
        SetHeader("مدیریت حساب‌ها", "حساب‌های ثبت‌شده شما");
        Footer.Add(Glass.Button("حساب جدید",
            () => _navigator.Go<AccountFormPage>(p => p.ReturnTo<ManageAccountsPage>())));
        ShowPageBar();
        Loaded += (_, _) => Run(LoadAsync);
    }

    private async Task LoadAsync()
    {
        var rows = await Task.Run(() =>
        {
            var accounts = _vault.GetAccounts();
            var transactions = _vault.GetTransactions();
            return accounts.Select(a => (Account: a,
                Balance: Ledger.BalanceRial(a, Ledger.History(a, accounts, transactions)))).ToList();
        });
        if (!_vault.IsUnlocked) return;

        Body.Children.Clear();
        _cards.Clear();
        foreach (var (account, balance) in rows)
        {
            var card = new AccountCard(account, balance, () => Select(account.Id), hint: "برای مدیریت نگه دارید");
            _cards[account.Id] = card;
            Body.Add(card);
        }
        if (rows.Count == 0) Body.Add(Glass.Text("هنوز حسابی ثبت نشده است.", tone: Tokens.Palette.InkSoft));
    }

    private void Select(string id)
    {
        if (!_vault.IsUnlocked) return;
        _selectedId = id;
        foreach (var (cardId, card) in _cards) card.SetSelected(cardId == id);
        SemanticScreenReader.Announce("حساب انتخاب شد");
        SetNavigation(AppNav.ForManagement(() => Run(DeleteAsync), Update, Deselect));
    }

    private void Deselect()
    {
        _selectedId = null;
        foreach (var card in _cards.Values) card.SetSelected(false);
        ShowPageBar();
    }

    private void ShowPageBar() =>
        SetNavigation(AppNav.For(AppScreen.ManageAccounts, _navigator, _vault, back: Back));

    private void Back() => _navigator.Go<SettingsPage>();

    private void Update()
    {
        if (_selectedId is not { } id || !_vault.IsUnlocked) return;
        _navigator.Go<AccountFormPage>(p =>
        {
            p.Edit(id);
            p.ReturnTo<ManageAccountsPage>();
        });
    }

    private async Task DeleteAsync()
    {
        if (_selectedId is not { } id || !_vault.IsUnlocked) return;
        var accounts = _vault.GetAccounts();
        if (accounts.FirstOrDefault(a => a.Id == id) is not { } account) return;
        var count = Ledger.History(account, accounts, _vault.GetTransactions()).Count;

        var sure = await DisplayAlertAsync("حذف حساب",
            $"حساب «{account.Title}» با {PersianText.ToPersianDigits(count.ToString())} تراکنش و توضیحات آن‌ها " +
            "برای همیشه حذف می‌شود.", "حذف", "انصراف");
        // The app may have locked while the question was open.
        if (!sure || !_vault.IsUnlocked) return;

        await Task.Run(() => _vault.DeleteAccount(id));
        if (!_vault.IsUnlocked) return;
        Deselect();
        await LoadAsync();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_selectedId is not null) Deselect();
        else Back();
        return true;
    }
}
