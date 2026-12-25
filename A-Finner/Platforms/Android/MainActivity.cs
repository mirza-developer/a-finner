using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;

namespace A_Finner
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop,
        WindowSoftInputMode = SoftInput.AdjustResize,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
#if !DEBUG
            // No screenshots, screen recording or recent-apps preview of financial data.
            Window!.SetFlags(WindowManagerFlags.Secure, WindowManagerFlags.Secure);
#endif
            // Tapjacking protection.
            Window!.DecorView.FilterTouchesWhenObscured = true;
            if (OperatingSystem.IsAndroidVersionAtLeast(31)) Window.SetHideOverlayWindows(true);
        }
    }
}
