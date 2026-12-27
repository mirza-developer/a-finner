using System.Text.Json.Serialization;
using A_Finner.Core.Models;

namespace A_Finner.Core.Storage;

public sealed record VaultHeader
{
    public int Version { get; init; } = 1;
    public required string Username { get; init; }
    public required byte[] Salt { get; init; }
    public required int Iterations { get; init; }
    public required byte[] WrappedKey { get; init; }
    public byte[]? BiometricIv { get; init; }
    public byte[]? BiometricWrappedKey { get; init; }
    public int FailedAttempts { get; init; }
    public long LockedUntilUnix { get; init; }
}

// Source generated so trimming in Release builds cannot break serialization.
[JsonSerializable(typeof(VaultHeader))]
[JsonSerializable(typeof(UserProfile))]
[JsonSerializable(typeof(BankAccount))]
[JsonSerializable(typeof(SmsTransaction))]
[JsonSerializable(typeof(TransactionNote))]
[JsonSerializable(typeof(RemovedAccount))]
internal partial class VaultJson : JsonSerializerContext;
