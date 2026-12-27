using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using A_Finner.Core.Models;
using A_Finner.Core.Security;
using A_Finner.Core.Text;

namespace A_Finner.Core.Storage;

public enum LoginStatus { Success, WrongCredentials, LockedOut }
public readonly record struct LoginResult(LoginStatus Status, TimeSpan Wait = default);

/// <summary>
/// Owns the data encryption key (DEK). The DEK is random, wrapped by a password-derived key and
/// optionally by a biometric Keystore key. The header file is additionally sealed to the device.
/// </summary>
public sealed class VaultService(IKeyFile keyFile, IDeviceSealer sealer, IRecordStore store,
    TimeProvider? clock = null, int iterations = PasswordKey.DefaultIterations)
{
    private const string WrapContext = "a-finner/dek/v1";
    private const string Profile = "profile", Accounts = "accounts", Transactions = "transactions", Notes = "notes", Removed = "removed";
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly Lock _gate = new();
    private byte[]? _key;
    // Decrypted once per unlocked session; dropped on Lock.
    private List<SmsTransaction>? _transactions;

    public bool IsRegistered => keyFile.Exists;
    public bool IsUnlocked => _key is not null;
    public bool HasBiometric => IsRegistered && ReadHeader().BiometricWrappedKey is not null;

    public void Create(string username, string password, UserProfile profile, IReadOnlyList<BankAccount> accounts)
    {
        lock (_gate)
        {
            if (IsRegistered) throw new InvalidOperationException("Vault already exists.");
            var key = RandomNumberGenerator.GetBytes(32);
            var salt = RandomNumberGenerator.GetBytes(16);
            var kek = PasswordKey.Derive(Validation.NormalizePassword(password), salt, iterations);

            var records = new List<StoredRecord> { Encrypt(key, Profile, "me", profile, VaultJson.Default.UserProfile) };
            records.AddRange(accounts.Select(a => Encrypt(key, Accounts, a.Id, a, VaultJson.Default.BankAccount)));
            store.Clear();
            store.Save(records);

            // Written last: its existence means registration completed.
            WriteHeader(new VaultHeader
            {
                Username = Validation.NormalizeUsername(username),
                Salt = salt,
                Iterations = iterations,
                WrappedKey = AesGcmBox.Seal(kek, key, WrapContext),
            });
            CryptographicOperations.ZeroMemory(kek);
            _key = key;
        }
    }

    public LoginResult Login(string username, string password)
    {
        lock (_gate)
        {
            var header = ReadHeader();
            var now = _clock.GetUtcNow().ToUnixTimeSeconds();
            if (header.LockedUntilUnix > now)
                return new(LoginStatus.LockedOut, TimeSpan.FromSeconds(header.LockedUntilUnix - now));

            // Count the attempt before checking, so killing the app mid-check does not give a free try.
            var failures = header.FailedAttempts + 1;
            var delay = LockoutPolicy.DelayAfter(failures);
            WriteHeader(header with { FailedAttempts = failures, LockedUntilUnix = now + (long)delay.TotalSeconds });

            var kek = PasswordKey.Derive(Validation.NormalizePassword(password), header.Salt, header.Iterations);
            try
            {
                var key = AesGcmBox.Open(kek, header.WrappedKey, WrapContext);
                if (Validation.NormalizeUsername(username) == header.Username)
                {
                    _key = key;
                    WriteHeader(header with { FailedAttempts = 0, LockedUntilUnix = 0 });
                    return new(LoginStatus.Success);
                }
                CryptographicOperations.ZeroMemory(key);
            }
            catch (CryptographicException) { }
            finally { CryptographicOperations.ZeroMemory(kek); }

            return delay > TimeSpan.Zero ? new(LoginStatus.LockedOut, delay) : new(LoginStatus.WrongCredentials);
        }
    }

    public (byte[] Iv, byte[] Wrapped)? GetBiometricBlob()
    {
        var h = ReadHeader();
        return h.BiometricIv is { } iv && h.BiometricWrappedKey is { } w ? (iv, w) : null;
    }

    /// <summary>Gives the DEK to the biometric layer for wrapping. The caller zeroes the copy.</summary>
    public byte[] ExportKeyForWrapping() => (byte[])Key.Clone();

    public void EnableBiometric(byte[] iv, byte[] wrapped)
    {
        lock (_gate) WriteHeader(ReadHeader() with { BiometricIv = iv, BiometricWrappedKey = wrapped });
    }

    public void DisableBiometric()
    {
        lock (_gate) WriteHeader(ReadHeader() with { BiometricIv = null, BiometricWrappedKey = null });
    }

    public bool UnlockWithKey(byte[] key)
    {
        lock (_gate)
        {
            try
            {
                _ = Decrypt(key, store.Load(Profile).Single(), VaultJson.Default.UserProfile);
            }
            catch (Exception e) when (e is CryptographicException or InvalidOperationException)
            {
                return false;
            }
            _key = key;
            WriteHeader(ReadHeader() with { FailedAttempts = 0, LockedUntilUnix = 0 });
            return true;
        }
    }

    public UserProfile GetProfile() => Decrypt(Key, store.Load(Profile).Single(), VaultJson.Default.UserProfile);

    public IReadOnlyList<BankAccount> GetAccounts() =>
        store.Load(Accounts).Select(r => Decrypt(Key, r, VaultJson.Default.BankAccount)).ToList();

    public IReadOnlyList<SmsTransaction> GetTransactions()
    {
        lock (_gate)
        {
            var key = Key; // throws when locked, even if a cache existed
            _transactions ??= store.Load(Transactions)
                .Select(r => Decrypt(key, r, VaultJson.Default.SmsTransaction)).ToList();
            return _transactions.ToList();
        }
    }

    /// <summary>Adds an account or replaces the one with the same id.</summary>
    public void SaveAccount(BankAccount account)
    {
        lock (_gate) store.Save([Encrypt(Key, Accounts, account.Id, account, VaultJson.Default.BankAccount)]);
    }

    /// <summary>
    /// Deletes an account with its history and notes. This cannot be undone.
    /// </summary>
    /// <returns>False when there is no such account.</returns>
    public bool DeleteAccount(string accountId)
    {
        lock (_gate)
        {
            var key = Key;
            var accounts = GetAccounts();
            var account = accounts.FirstOrDefault(a => a.Id == accountId);
            if (account is null) return false;

            var ids = Ledger.History(account, accounts, GetTransactions()).Select(t => t.Id).ToArray();
            var removed = new RemovedAccount(account.Id, account.BankName, account.AccountNumber, ids);
            var delete = new List<RecordKey> { new(Accounts, account.Id) };
            delete.AddRange(ids.Select(id => new RecordKey(Transactions, id)));
            delete.AddRange(ids.Select(id => new RecordKey(Notes, id)));
            store.Apply([Encrypt(key, Removed, account.Id, removed, VaultJson.Default.RemovedAccount)], delete);

            var gone = ids.ToHashSet();
            _transactions!.RemoveAll(t => gone.Contains(t.Id));
            return true;
        }
    }

    /// <summary>Stores only unseen transactions and returns how many were new.</summary>
    public int AddTransactions(IReadOnlyList<SmsTransaction> incoming)
    {
        lock (_gate)
        {
            var key = Key;
            var accounts = GetAccounts().ToList();
            var known = GetTransactions().Select(t => t.Id).ToHashSet();
            var removed = store.Load(Removed)
                .Select(r => Decrypt(key, r, VaultJson.Default.RemovedAccount)).ToList();
            known.UnionWith(removed.SelectMany(r => r.TransactionIds));
            // A deleted number stays ignored until an account with that number is added again.
            bool OfRemoved(SmsTransaction t) => t.AccountNumber is not null
                && removed.Any(r => r.BankName == t.BankName && r.AccountNumber == t.AccountNumber)
                && !accounts.Any(a => a.BankName == t.BankName && a.AccountNumber == t.AccountNumber);
            var added = new List<SmsTransaction>();
            var records = new List<StoredRecord>();
            foreach (var t in incoming.Where(t => !OfRemoved(t) && known.Add(t.Id)))
            {
                var account = Ledger.AccountFor(t, accounts);
                // First numbered message of a bank with a single account: remember the number.
                if (account is { AccountNumber: null } && t.AccountNumber is not null)
                {
                    var learned = account with { AccountNumber = t.AccountNumber };
                    accounts[accounts.IndexOf(account)] = learned;
                    records.Add(Encrypt(key, Accounts, learned.Id, learned, VaultJson.Default.BankAccount));
                }
                var stored = t with { AccountId = account?.Id };
                added.Add(stored);
                records.Add(Encrypt(key, Transactions, t.Id, stored, VaultJson.Default.SmsTransaction));
            }
            if (records.Count > 0) store.Save(records);
            _transactions!.AddRange(added);
            return added.Count;
        }
    }

    /// <summary>Notes keyed by transaction id.</summary>
    public IReadOnlyDictionary<string, TransactionNote> GetNotes()
    {
        lock (_gate)
        {
            var key = Key;
            return store.Load(Notes).Select(r => Decrypt(key, r, VaultJson.Default.TransactionNote))
                .ToDictionary(n => n.TransactionId);
        }
    }

    /// <summary>Saves the whole note; empty fields clear earlier values. Returns what was stored.</summary>
    public TransactionNote SaveNote(TransactionNote note)
    {
        lock (_gate)
        {
            var key = Key;
            var transaction = GetTransactions().FirstOrDefault(t => t.Id == note.TransactionId)
                ?? throw new ArgumentException("Unknown transaction.", nameof(note));
            if (note.Category is { } category && !Categories.For(transaction.Kind).Contains(category))
                throw new ArgumentException("Category does not fit the transaction.", nameof(note));

            var clean = note with
            {
                Label = Clean(note.Label, TransactionNote.MaxLabel),
                Description = Clean(note.Description, TransactionNote.MaxDescription),
            };
            store.Save([Encrypt(key, Notes, clean.TransactionId, clean, VaultJson.Default.TransactionNote)]);
            return clean;
        }
    }

    /// <summary>Labels used before: most used first, then most recently saved.</summary>
    public IReadOnlyList<string> GetLabels()
    {
        lock (_gate)
        {
            var key = Key;
            return store.Load(Notes)
                .Select(r => (r.UpdatedAt, Decrypt(key, r, VaultJson.Default.TransactionNote).Label))
                .Where(x => x.Label is not null)
                .GroupBy(x => Labels.Key(x.Label))
                .OrderByDescending(g => g.Count()).ThenByDescending(g => g.Max(x => x.UpdatedAt))
                .Select(g => g.MaxBy(x => x.UpdatedAt).Label!)
                .ToList();
        }
    }

    private static string? Clean(string? text, int max)
    {
        var t = text?.Trim() ?? "";
        return t.Length == 0 ? null : t.Length > max ? t[..max] : t;
    }

    public void Lock()
    {
        lock (_gate)
        {
            if (_key is not null) CryptographicOperations.ZeroMemory(_key);
            _key = null;
            _transactions = null;
        }
    }

    /// <summary>Irreversibly erases all data.</summary>
    public void Reset()
    {
        lock (_gate)
        {
            Lock();
            keyFile.Delete();
            store.Clear();
        }
    }

    private byte[] Key => _key ?? throw new InvalidOperationException("Vault is locked.");

    private VaultHeader ReadHeader() =>
        JsonSerializer.Deserialize(sealer.Open(keyFile.Read()), VaultJson.Default.VaultHeader)
        ?? throw new CryptographicException("Invalid header.");

    private void WriteHeader(VaultHeader header) =>
        keyFile.Write(sealer.Seal(JsonSerializer.SerializeToUtf8Bytes(header, VaultJson.Default.VaultHeader)));

    private static string Context(string collection, string id) => $"a-finner/v1/{collection}/{id}";

    private StoredRecord Encrypt<T>(byte[] key, string collection, string id, T value, JsonTypeInfo<T> type) =>
        new(collection, id, _clock.GetUtcNow().ToUnixTimeMilliseconds(),
            AesGcmBox.Seal(key, JsonSerializer.SerializeToUtf8Bytes(value, type), Context(collection, id)));

    private static T Decrypt<T>(byte[] key, StoredRecord r, JsonTypeInfo<T> type) =>
        JsonSerializer.Deserialize(AesGcmBox.Open(key, r.Payload, Context(r.Collection, r.Id)), type)
        ?? throw new CryptographicException("Invalid record.");
}
