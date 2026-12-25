// Dependency-free test runner: dotnet run --project tests/Core.Tests
using A_Finner.Core.Models;
using A_Finner.Core.Security;
using A_Finner.Core.Storage;
using A_Finner.Core.Text;

var failed = 0;
void Check(string name, bool ok)
{
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}");
    if (!ok) failed++;
}

var path = Path.GetTempFileName();
File.Delete(path);
var store = new MemoryStore();
var clock = new TestClock();
VaultService New() => new(new FileKeyFile(path), new NoSealer(), store, clock, iterations: 1000);

var vault = New();
vault.Create("Ali", "secret۱۲۳", new UserProfile("علی", 30), [new BankAccount("a1", "ملت", "حقوق", 1_500_000)]);
Check("registered and unlocked", vault.IsRegistered && vault.IsUnlocked);
Check("data round-trips", vault.GetProfile().Name == "علی" && vault.GetAccounts()[0].InitialBalanceToman == 1_500_000);
Check("records are not plaintext", !System.Text.Encoding.UTF8.GetString(store.Rows[1].Payload).Contains("ملت"));
var key = vault.ExportKeyForWrapping();
vault.Lock();
var threw = false;
try { vault.GetProfile(); } catch (InvalidOperationException) { threw = true; }
Check("locked vault refuses reads", threw);
Check("login with Latin digits", New().Login(" ALI ", "secret123").Status == LoginStatus.Success);
Check("wrong username", New().Login("bob", "secret123").Status == LoginStatus.WrongCredentials);
Check("unlock with correct key", New().UnlockWithKey(key));
Check("unlock with wrong key", !New().UnlockWithKey(new byte[32]));

var v = New();
for (var i = 0; i < 4; i++) v.Login("ali", "bad");
Check("5th failure locks", v.Login("ali", "bad").Status == LoginStatus.LockedOut);
Check("lock survives restart", New().Login("ali", "secret123").Status == LoginStatus.LockedOut);
clock.Advance(TimeSpan.FromSeconds(31));
Check("unlocks after delay", New().Login("ali", "secret123").Status == LoginStatus.Success);

var row = store.Rows[0];
store.Rows[0] = row with { Id = "other" };
Check("moved record is rejected", !New().UnlockWithKey((byte[])key.Clone()));
store.Rows[0] = row;

Check("amount parsing", PersianText.TryParseAmount("۱٬۲۵۰٬۰۰۰", out var n) && n == 1_250_000);
Check("negative amount rejected", !PersianText.TryParseAmount("-5", out _));
Check("toman format", PersianText.Toman(1500) == "۱٬۵۰۰ تومان");
Check("password rules", Validation.Password("12345678") is not null && Validation.Password("abcd۱۲۳۴") is null);
Check("lockout cap", LockoutPolicy.DelayAfter(100) == TimeSpan.FromHours(1));

vault.Reset();
Check("reset erases", !vault.IsRegistered && store.Rows.Count == 0);
return failed;

sealed class NoSealer : IDeviceSealer
{
    public byte[] Seal(byte[] plain) => plain;
    public byte[] Open(byte[] data) => data;
}

sealed class MemoryStore : IRecordStore
{
    public List<StoredRecord> Rows { get; } = [];
    public void Save(IReadOnlyList<StoredRecord> records) => Rows.AddRange(records);
    public IReadOnlyList<StoredRecord> Load(string collection) => Rows.Where(r => r.Collection == collection).ToList();
    public void Clear() => Rows.Clear();
}

sealed class TestClock : TimeProvider
{
    private DateTimeOffset _now = DateTimeOffset.UnixEpoch.AddYears(56);
    public override DateTimeOffset GetUtcNow() => _now;
    public void Advance(TimeSpan by) => _now += by;
}
