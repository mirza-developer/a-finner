using Android.Security.Keystore;
using Java.Security;
using Javax.Crypto;
using Javax.Crypto.Spec;

namespace A_Finner.Droid;

internal static class Keystore
{
    private const string Provider = "AndroidKeyStore";
    private const string Transformation = "AES/GCM/NoPadding";

    public static IKey? Find(string alias)
    {
        var store = KeyStore.GetInstance(Provider)!;
        store.Load(null);
        return store.GetKey(alias, null);
    }

    public static void Delete(string alias)
    {
        var store = KeyStore.GetInstance(Provider)!;
        store.Load(null);
        if (store.ContainsAlias(alias)) store.DeleteEntry(alias);
    }

    /// <summary>Creates a non-exportable AES key, in StrongBox when the device has one.</summary>
    public static IKey Create(string alias, bool requireBiometric)
    {
        try { return Generate(alias, requireBiometric, strongBox: true); }
        catch (ProviderException) { return Generate(alias, requireBiometric, strongBox: false); }
    }

    private static IKey Generate(string alias, bool requireBiometric, bool strongBox)
    {
        var builder = new KeyGenParameterSpec.Builder(alias, KeyStorePurpose.Encrypt | KeyStorePurpose.Decrypt);
        builder.SetBlockModes(KeyProperties.BlockModeGcm);
        builder.SetEncryptionPaddings(KeyProperties.EncryptionPaddingNone);
        builder.SetKeySize(256);
        if (strongBox) builder.SetIsStrongBoxBacked(true);
        if (requireBiometric)
        {
            builder.SetUserAuthenticationRequired(true);
            builder.SetInvalidatedByBiometricEnrollment(true);
        }
        var generator = KeyGenerator.GetInstance(KeyProperties.KeyAlgorithmAes, Provider)!;
        generator.Init(builder.Build());
        return generator.GenerateKey()!;
    }

    public static Cipher Encryptor(IKey key)
    {
        var cipher = Cipher.GetInstance(Transformation)!;
        cipher.Init(Javax.Crypto.CipherMode.EncryptMode, key);
        return cipher;
    }

    public static Cipher Decryptor(IKey key, byte[] iv)
    {
        var cipher = Cipher.GetInstance(Transformation)!;
        cipher.Init(Javax.Crypto.CipherMode.DecryptMode, key, new GCMParameterSpec(128, iv));
        return cipher;
    }
}
