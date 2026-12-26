using System.Collections.ObjectModel;
using A_Finner.Core.Models;
using A_Finner.Core.Navigation;
using A_Finner.Core.Security;
using A_Finner.Core.Storage;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;
using A_Finner.Features.Home;

namespace A_Finner.Features.Accounts;

/// <summary>One account: current balance, account number for SMS matching, and a virtualized history.</summary>
public sealed class AccountPage : GlassPage, IRequiresUnlock
{
    private readonly VaultService _vault;
    private readonly Navigator _navigator;
    private readonly Label _balance = Glass.Text("", Tokens.Text.Display, Tokens.Text.Bold, Tokens.Palette.Firouzeh);
    private readonly Entry _number = Glass.Input("اختیاری", Keyboard.Numeric, maxLength: 32);
    private readonly ObservableCollection<SmsTransaction> _rows = [];
    private readonly CollectionView _list;
    private Feed<SmsTransaction>? _feed;
    private BankAccount? _account;

    public AccountPage(VaultService vault, Navigator navigator)
    {
        (_vault, _navigator) = (vault, navigator);

        var editor = new VerticalStackLayout
        {
            Spacing = Tokens.Space.S,
            IsVisible = false,
            Children =
            {
                Glass.Field("شماره حساب در پیامک بانک", _number),
                Glass.Button("ذخیره شماره حساب", SaveNumber, ButtonKind.Glass),
            },
        };
        var summary = new VerticalStackLayout
        {
            Spacing = Tokens.Space.M,
            Children =
            {
                Glass.Surface(new VerticalStackLayout
                {
                    Children =
                    {
                        Glass.Text("موجودی فعلی", Tokens.Text.Label, tone: Tokens.Palette.InkSoft),
                        _balance,
                    },
                }),
                Glass.Button("شماره حساب", () => editor.IsVisible = !editor.IsVisible, ButtonKind.Plain),
                editor,
                Glass.Text("تاریخچه", Tokens.Text.Title, Tokens.Text.Medium),
            },
        };

        // CollectionView is Android's RecyclerView: only visible rows exist. The feed adds 30 at a time.
        _list = new CollectionView
        {
            ItemsSource = _rows,
            ItemTemplate = new DataTemplate(() => new TransactionView()),
            ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Vertical) { ItemSpacing = Tokens.Space.M },
            RemainingItemsThreshold = 8,
        };
        // Deferred: the list must not change while it is still laying out.
        _list.RemainingItemsThresholdReached += (_, _) => Dispatcher.Dispatch(LoadMore);

        var content = new Grid
        {
            RowDefinitions = [new(GridLength.Auto), new(GridLength.Star)],
            RowSpacing = Tokens.Space.M,
        };
        content.Add(summary);
        content.Add(_list, 0, 1);
        SetContent(content);
        SetNavigation(AppNav.For(AppScreen.Account, navigator, vault, top: ScrollToTop));
    }

    public void Show(string accountId) => Run(async () =>
    {
        var (account, history) = await Task.Run(() =>
        {
            var accounts = _vault.GetAccounts();
            var found = accounts.First(a => a.Id == accountId);
            return (found, Ledger.History(found, accounts, _vault.GetTransactions()));
        });
        if (!_vault.IsUnlocked) return;

        _account = account;
        SetHeader(account.Title, $"بانک {account.BankName}");
        _balance.Text = PersianText.Toman(Ledger.BalanceRial(account, history) / 10);
        _number.Text = account.AccountNumber ?? "";
        _list.EmptyView = Glass.Text("هنوز تراکنشی از پیامک ثبت نشده است.", tone: Tokens.Palette.InkSoft);
        _feed = new Feed<SmsTransaction>(history);
        _rows.Clear();
        LoadMore();
    });

    private void LoadMore()
    {
        if (_feed is not { HasMore: true }) return;
        foreach (var t in _feed.Next()) _rows.Add(t);
    }

    private void ScrollToTop()
    {
        if (_rows.Count > 0) _list.ScrollTo(0, position: ScrollToPosition.Start, animate: false);
    }

    private void SaveNumber()
    {
        if (_account is not { } account || !_vault.IsUnlocked) return;
        var number = Validation.NormalizeAccountNumber(_number.Text);
        var error = Validation.AccountNumber(_number.Text);
        if (error is null && number is not null && _vault.GetAccounts()
                .Any(a => a.Id != account.Id && a.BankName == account.BankName && a.AccountNumber == number))
            error = "این شماره حساب برای حساب دیگری ثبت شده است.";
        ShowError(error);
        if (error is not null) return;

        _vault.SaveAccount(account with { AccountNumber = number });
        _navigator.Go<AccountPage>(p => p.Show(account.Id));
    }

    protected override bool OnBackButtonPressed()
    {
        _navigator.Go<HomePage>();
        return true;
    }
}
