using A_Finner.Core.Navigation;
using A_Finner.Core.Storage;
using A_Finner.DesignSystem;
using A_Finner.Features.Accounts;
using A_Finner.Features.Assistant;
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

    /// <summary>Bar shown on the main page while an account is selected.</summary>
    public static GlassNavBar ForAccount(Action edit, Action history, Action cancel) =>
        new(NavSpec.For(AppScreen.AccountSelection).Select(action => action switch
        {
            NavAction.EditAccount => new NavItem("ویرایش حساب", Icons.Edit, edit),
            NavAction.History => new NavItem("تاریخچه", Icons.History, history),
            _ => new NavItem("انصراف", Icons.Close, cancel),
        }).ToList());

    /// <summary>Bar shown on the manage page while an account is selected.</summary>
    public static GlassNavBar ForManagement(Action delete, Action update, Action cancel) =>
        new(NavSpec.For(AppScreen.ManageSelection).Select(action => action switch
        {
            NavAction.Delete => new NavItem("حذف", Icons.Delete, delete, Destructive: true),
            NavAction.Update => new NavItem("بروزرسانی", Icons.Edit, update),
            _ => new NavItem("انصراف", Icons.Close, cancel),
        }).ToList());

    public static GlassNavBar For(AppScreen screen, Navigator navigator, VaultService vault,
        Action? top = null, Action? save = null, string saveLabel = "افزودن",
        Action? filter = null, bool filtering = false, Action? back = null) =>
        new(NavSpec.For(screen).Select(action => action switch
        {
            NavAction.Home => new NavItem("خانه", Icons.Home,
                () => { if (screen != AppScreen.Home) navigator.Go<HomePage>(); }, screen == AppScreen.Home),
            NavAction.Back => new NavItem("بازگشت", Icons.Back,
                back ?? throw new ArgumentNullException(nameof(back))),
            NavAction.DateFilter => new NavItem("فیلتر تاریخ", Icons.Calendar,
                filter ?? throw new ArgumentNullException(nameof(filter)), filtering),
            NavAction.Assistant => new NavItem("AI", Icons.Sparkle,
                () => { if (screen != AppScreen.Assistant) navigator.Go<AiChatPage>(); },
                screen == AppScreen.Assistant),
            NavAction.Settings => new NavItem("تنظیمات", Icons.Settings,
                () => { if (screen != AppScreen.Settings) navigator.Go<SettingsPage>(); }, screen == AppScreen.Settings),
            NavAction.Lock => new NavItem("خروج", Icons.Lock, () =>
            {
                vault.Lock();
                navigator.Go<LoginPage>();
            }),
            NavAction.Top => new NavItem("ابتدای فهرست", Icons.Top, top ?? throw new ArgumentNullException(nameof(top))),
            NavAction.Save => new NavItem(saveLabel, Icons.Check, save ?? throw new ArgumentNullException(nameof(save))),
            _ => throw new ArgumentOutOfRangeException(nameof(screen)),
        }).ToList());
}
