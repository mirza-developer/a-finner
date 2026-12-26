using A_Finner.Core.Storage;
using A_Finner.Features;
using A_Finner.Features.Home;
using A_Finner.Features.Login;
using A_Finner.Features.Onboarding;

namespace A_Finner;

/// <summary>Swaps the root page, so the back button can never return to a protected screen.</summary>
public sealed class Navigator(IServiceProvider services, VaultService vault)
{
    public Page StartPage() =>
        !vault.IsRegistered ? Create<OnboardingPage>()
        : vault.IsUnlocked ? Create<HomePage>()
        : Create<LoginPage>();

    /// <summary>Pages marked <see cref="IRequiresUnlock"/> are never built while the vault is locked.</summary>
    public void Go<T>(Action<T>? init = null) where T : Page
    {
        Page page;
        if (typeof(IRequiresUnlock).IsAssignableFrom(typeof(T)) && !vault.IsUnlocked)
            page = Create<LoginPage>();
        else
        {
            var target = Create<T>();
            init?.Invoke(target);
            page = target;
        }
        Application.Current!.Windows[0].Page = page;
    }

    private T Create<T>() where T : Page => services.GetRequiredService<T>();
}
