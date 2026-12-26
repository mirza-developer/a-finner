using A_Finner.Core.Navigation;
using A_Finner.Core.Storage;
using A_Finner.DesignSystem;
using A_Finner.Features.Accounts;
using A_Finner.Features.Home;
using A_Finner.Features.Login;
using A_Finner.Features.Settings;

namespace A_Finner.Features;

/// <summary>Turns a screen's <see cref="NavSpec"/> into a navigation bar.</summary>
internal static class AppNav
{
    /// <summary>Bar shown while a payment is selected; <paramref name="active"/> is the open editor.</summary>
    public static GlassNavBar ForSelection(NavAction? active, Action<NavAction> pick, Action cancel) =>
        new(NavSpec.For(AppScreen.PaymentSelection).Select(action =>
        {
            var (label, icon) = action switch
            {
                NavAction.Category => ("دسته‌بندی", Icons.Category),
                NavAction.Label => ("برچسب", Icons.Tag),
                NavAction.Description => ("توضیحات", Icons.Note),
                _ => ("انصراف", Icons.Close),
            };
            return new NavItem(label, icon,
                action == NavAction.Cancel ? cancel : () => pick(action), action == active);
        }).ToList());

    public static GlassNavBar For(AppScreen screen, Navigator navigator, VaultService vault,
        Action? top = null, Action? save = null) =>
        new(NavSpec.For(screen).Select(action => action switch
        {
            NavAction.Home => new NavItem("خانه", Icons.Home,
                () => { if (screen != AppScreen.Home) navigator.Go<HomePage>(); }, screen == AppScreen.Home),
            NavAction.AddAccount => new NavItem("حساب جدید", Icons.Add, () => navigator.Go<AccountFormPage>()),
            NavAction.Settings => new NavItem("تنظیمات", Icons.Settings,
                () => { if (screen != AppScreen.Settings) navigator.Go<SettingsPage>(); }, screen == AppScreen.Settings),
            NavAction.Lock => new NavItem("خروج", Icons.Lock, () =>
            {
                vault.Lock();
                navigator.Go<LoginPage>();
            }),
            NavAction.Top => new NavItem("ابتدای فهرست", Icons.Top, top ?? throw new ArgumentNullException(nameof(top))),
            NavAction.Save => new NavItem("افزودن", Icons.Check, save ?? throw new ArgumentNullException(nameof(save))),
            _ => throw new ArgumentOutOfRangeException(nameof(screen)),
        }).ToList());
}
