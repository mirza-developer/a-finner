using A_Finner.Core.Storage;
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

    public void Go<T>() where T : Page => Application.Current!.Windows[0].Page = Create<T>();

    private T Create<T>() where T : Page => services.GetRequiredService<T>();
}
