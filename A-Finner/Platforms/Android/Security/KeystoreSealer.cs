using A_Finner.Core.Storage;

namespace A_Finner.Droid;

/// <summary>Layout: iv(12) | ciphertext+tag. The key never leaves this device.</summary>
public sealed class KeystoreSealer : IDeviceSealer
{
    private const string Alias = "afinner.device.v1";

    public byte[] Seal(byte[] plain)
    {
        var cipher = Keystore.Encryptor(Keystore.Find(Alias) ?? Keystore.Create(Alias, requireBiometric: false));
        var body = cipher.DoFinal(plain)!;
        return [.. cipher.GetIV()!, .. body];
    }

    public byte[] Open(byte[] sealedData)
    {
        var key = Keystore.Find(Alias) ?? throw new InvalidOperationException("Device key is missing.");
        return Keystore.Decryptor(key, sealedData[..12]).DoFinal(sealedData[12..])!;
    }
}
