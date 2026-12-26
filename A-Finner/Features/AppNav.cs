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
