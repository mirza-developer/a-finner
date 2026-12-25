using System.Security.Cryptography;
using System.Text;

namespace A_Finner.Core.Security;

/// <summary>AES-256-GCM. Output layout: nonce(12) | tag(16) | ciphertext.</summary>
public static class AesGcmBox
{
    private const int NonceSize = 12, TagSize = 16;

    public static byte[] Seal(byte[] key, byte[] plain, string context)
    {
        var box = new byte[NonceSize + TagSize + plain.Length];
        RandomNumberGenerator.Fill(box.AsSpan(0, NonceSize));
        using var gcm = new AesGcm(key, TagSize);
        gcm.Encrypt(box.AsSpan(0, NonceSize), plain, box.AsSpan(NonceSize + TagSize),
            box.AsSpan(NonceSize, TagSize), Encoding.UTF8.GetBytes(context));
        return box;
    }

    /// <exception cref="CryptographicException">Wrong key, wrong context or tampered data.</exception>
    public static byte[] Open(byte[] key, byte[] box, string context)
    {
        if (box.Length < NonceSize + TagSize) throw new CryptographicException("Invalid box.");
        var plain = new byte[box.Length - NonceSize - TagSize];
        using var gcm = new AesGcm(key, TagSize);
        gcm.Decrypt(box.AsSpan(0, NonceSize), box.AsSpan(NonceSize + TagSize),
            box.AsSpan(NonceSize, TagSize), plain, Encoding.UTF8.GetBytes(context));
        return plain;
    }
}

public static class PasswordKey
{
    public const int DefaultIterations = 600_000;

    public static byte[] Derive(string password, byte[] salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
}
