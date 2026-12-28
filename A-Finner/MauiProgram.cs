using A_Finner.Core.Assistant;
using A_Finner.Core.Messaging;
using A_Finner.Core.Security;
using A_Finner.Core.Storage;
using A_Finner.DesignSystem;
using A_Finner.Droid;
using A_Finner.Features.Accounts;
using A_Finner.Features.Assistant;
using A_Finner.Features.Home;
using A_Finner.Features.Login;
using A_Finner.Features.Onboarding;
using A_Finner.Features.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Storage;

namespace A_Finner
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureMauiHandlers(handlers => handlers.AddHandler<SwipeArea, SwipeAreaHandler>())
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("Vazirmatn-Regular.ttf", "VazirRegular");
                    fonts.AddFont("Vazirmatn-Medium.ttf", "VazirMedium");
                    fonts.AddFont("Vazirmatn-Bold.ttf", "VazirBold");
                });

            // The glass containers draw the field chrome, so remove the native underline.
            static void Clear(Android.Views.View view) => view.BackgroundTintList =
                Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
            EntryHandler.Mapper.AppendToMapping("Glass", (h, _) => Clear(h.PlatformView));
            EditorHandler.Mapper.AppendToMapping("Glass", (h, _) => Clear(h.PlatformView));
            PickerHandler.Mapper.AppendToMapping("Glass", (h, _) => Clear(h.PlatformView));

            ContentViewHandler.Mapper.AppendToMapping("Hold", (h, view) =>
            {
                if (view is HoldableView holdable) HoldGesture.Attach(h.PlatformView, holdable.RaiseHeld);
            });

            var services = builder.Services;
            services.AddSingleton<IRecordStore, SqliteRecordStore>();
            services.AddSingleton<IDeviceSealer, KeystoreSealer>();
            services.AddSingleton<IBiometricGate, BiometricGate>();
            services.AddSingleton<IKeyFile>(_ => new FileKeyFile(Path.Combine(FileSystem.AppDataDirectory, "vault.key")));
            services.AddSingleton(p => new VaultService(p.GetRequiredService<IKeyFile>(),
                p.GetRequiredService<IDeviceSealer>(), p.GetRequiredService<IRecordStore>()));
            services.AddSingleton<ISmsInbox, InboxSmsSource>();
            services.AddSingleton(p => new SmsSync(p.GetRequiredService<ISmsInbox>(), p.GetRequiredService<VaultService>()));
            services.AddSingleton<IAssistant, PlaceholderAssistant>();
            services.AddSingleton<Navigator>();
            services.AddTransient<ManageAccountsPage>();
            services.AddTransient<AiChatPage>();
            services.AddTransient<AccountPage>();
            services.AddTransient<SettingsPage>();
            services.AddTransient<AccountFormPage>();
            services.AddTransient<OnboardingPage>();
            services.AddTransient<LoginPage>();
            services.AddTransient<HomePage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif
            return builder.Build();
        }
    }
}
