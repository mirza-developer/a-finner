using A_Finner.Core.Security;
using Android.Content;
using Android.Content.PM;
using Android.Hardware.Biometrics;
using Android.OS;
using Android.Security.Keystore;
using Javax.Crypto;
using Microsoft.Maui.ApplicationModel;

namespace A_Finner.Droid;

/// <summary>
/// Fingerprint check bound to a Keystore cipher: success is proven cryptographically,
/// not by a boolean callback that could be bypassed.
/// </summary>
public sealed class BiometricGate : IBiometricGate
{
    private const string Alias = "afinner.biometric.v1";

    public bool IsSupported =>
        Android.App.Application.Context.PackageManager!.HasSystemFeature(PackageManager.FeatureFingerprint);

    public async Task<(byte[] Iv, byte[] Wrapped)?> WrapAsync(byte[] key)
    {
        Cipher cipher;
        try
        {
            Keystore.Delete(Alias);
            cipher = Keystore.Encryptor(Keystore.Create(Alias, requireBiometric: true));
        }
        catch (Java.Lang.Exception) { return null; }      // nothing enrolled

        var authenticated = await AuthenticateAsync(cipher, "فعال‌سازی ورود با اثر انگشت");
        if (authenticated is null) return null;
        var wrapped = authenticated.DoFinal(key)!;
        return (authenticated.GetIV()!, wrapped);
    }

    public async Task<byte[]?> UnwrapAsync(byte[] iv, byte[] wrapped)
    {
        Cipher cipher;
        try
        {
            var key = Keystore.Find(Alias) ?? throw new BiometricInvalidatedException();
            cipher = Keystore.Decryptor(key, iv);
        }
        catch (KeyPermanentlyInvalidatedException) { throw new BiometricInvalidatedException(); }

        var authenticated = await AuthenticateAsync(cipher, "ورود به A-Finner");
        return authenticated?.DoFinal(wrapped);
    }

    private static Task<Cipher?> AuthenticateAsync(Cipher cipher, string title)
    {
        var activity = Platform.CurrentActivity ?? throw new InvalidOperationException("No activity.");
        var result = new TaskCompletionSource<Cipher?>();
        var builder = new BiometricPrompt.Builder(activity);
        builder.SetTitle(title);
        builder.SetNegativeButton("استفاده از رمز عبور", activity.MainExecutor!,
            new Cancel(() => result.TrySetResult(null)));
        builder.Build().Authenticate(new BiometricPrompt.CryptoObject(cipher),
            new CancellationSignal(), activity.MainExecutor!, new Callback(result));
        return result.Task;
    }

    private sealed class Cancel(Action action) : Java.Lang.Object, IDialogInterfaceOnClickListener
    {
        public void OnClick(IDialogInterface? dialog, int which) => action();
    }

    private sealed class Callback(TaskCompletionSource<Cipher?> result) : BiometricPrompt.AuthenticationCallback
    {
        public override void OnAuthenticationSucceeded(BiometricPrompt.AuthenticationResult? r) =>
            result.TrySetResult(r?.CryptoObject?.Cipher);

        public override void OnAuthenticationError(BiometricErrorCode errorCode, Java.Lang.ICharSequence? errString) =>
            result.TrySetResult(null);
    }
}
