namespace A_Finner.Core.Navigation;

public enum AppScreen { Home, Settings, Account, AccountForm, PaymentSelection, AccountSelection }

public enum NavAction { Home, AddAccount, Settings, Lock, Top, Save, Category, Label, Description, Cancel, EditAccount, History }

/// <summary>Which navigation bar items each screen offers, in reading order (right to left).</summary>
public static class NavSpec
{
    public static IReadOnlyList<NavAction> For(AppScreen screen) => screen switch
    {
        AppScreen.Home => [NavAction.Home, NavAction.AddAccount, NavAction.Settings, NavAction.Lock],
        AppScreen.Settings => [NavAction.Home, NavAction.Settings, NavAction.Lock],
        AppScreen.Account => [NavAction.Home, NavAction.Top, NavAction.Settings, NavAction.Lock],
        AppScreen.AccountForm => [NavAction.Home, NavAction.Save],
        // Not a page: the bar of the history screen while a payment is selected.
        AppScreen.PaymentSelection => [NavAction.Category, NavAction.Label, NavAction.Description, NavAction.Cancel],
        // Not a page: the bar of the main page while an account is selected.
        AppScreen.AccountSelection => [NavAction.EditAccount, NavAction.History, NavAction.Cancel],
        _ => throw new ArgumentOutOfRangeException(nameof(screen)),
    };
}
