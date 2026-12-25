namespace A_Finner.Core.Security;

/// <summary>Raised when fingerprints were added or removed after biometric login was enabled.</summary>
public sealed class BiometricInvalidatedException : Exception;

public interface IBiometricGate
{
    bool IsSupported { get; }
    /// <summary>Returns null when the user cancels or no strong biometric is enrolled.</summary>
    Task<(byte[] Iv, byte[] Wrapped)?> WrapAsync(byte[] key);
    Task<byte[]?> UnwrapAsync(byte[] iv, byte[] wrapped);
}
