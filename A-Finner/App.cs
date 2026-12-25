using A_Finner.Core.Storage;
using A_Finner.Features.Login;

namespace A_Finner;

public sealed class App(Navigator navigator, VaultService vault) : Application
{
    private static readonly TimeSpan AutoLockAfter = TimeSpan.FromSeconds(30);
    private long? _stoppedAt;

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(navigator.StartPage());
        window.Stopped += (_, _) => _stoppedAt = Android.OS.SystemClock.ElapsedRealtime();
        window.Resumed += (_, _) =>
        {
            if (_stoppedAt is not { } at) return;
            _stoppedAt = null;
            if (vault.IsUnlocked && Android.OS.SystemClock.ElapsedRealtime() - at > AutoLockAfter.TotalMilliseconds)
            {
                vault.Lock();
                navigator.Go<LoginPage>();
            }
        };
        return window;
    }
}
