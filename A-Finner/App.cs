using A_Finner.Core.Storage;
using A_Finner.Features.Login;

namespace A_Finner;

public sealed partial class App : Application
{
    private static readonly TimeSpan AutoLockAfter = TimeSpan.FromSeconds(30);
    private readonly Navigator _navigator;
    private readonly VaultService _vault;
    private long? _stoppedAt;

    public App(Navigator navigator, VaultService vault)
    {
        InitializeComponent();
        _navigator = navigator;
        _vault = vault;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(_navigator.StartPage());
        window.Stopped += (_, _) => _stoppedAt = Android.OS.SystemClock.ElapsedRealtime();
        window.Resumed += (_, _) =>
        {
            if (_stoppedAt is not { } at) return;
            _stoppedAt = null;
            if (_vault.IsUnlocked && Android.OS.SystemClock.ElapsedRealtime() - at > AutoLockAfter.TotalMilliseconds)
            {
                _vault.Lock();
                _navigator.Go<LoginPage>();
            }
        };
        return window;
    }
}
