// Dependency-free test runner: dotnet run --project tests/Core.Tests
using A_Finner.Core.Appearance;
using A_Finner.Core.Assistant;
using A_Finner.Core.Calendar;
using A_Finner.Core.Input;
using A_Finner.Core.Messaging;
using A_Finner.Core.Models;
using A_Finner.Core.Navigation;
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

// ---- Bank SMS: real bank formats, with made-up names, numbers and balances ----
const string BluFrom = "+989999987641", MellatFrom = "Bank Mellat";
var at = new DateTimeOffset(2026, 12, 26, 6, 0, 0, TimeSpan.Zero);
SmsMessage Sms(string from, string body) => new(from, body, at);
var cashback = Sms(BluFrom, "بلو\nبرگشت پول\nسارا عزیز ،241,200 ریال معادل 3.0 درصد از خرید فروشگاه نمونه به حساب شما برگشت.\nموجودی: 52,000,200 ریال\n۱۴۰۵.۰۹.۳۰\n۱۸:۳۹");
var bluIn = Sms(BluFrom, "بلو\nواریز پول\nسارا عزیز، 220,000,000ریال به حساب شما نشست.\nموجودی: 120,289,100 ریال\n۱:۲۲\n۱۴۰۵.۰۹.۲۹");
var bluOut = Sms(BluFrom, "بلو\r\nبرداشت پول\r\nسارا عزیز، 1,790,000ریال از حساب شما پرید.\r\nموجودی: 2,500,200 ریال\r\n۸:۲۳\r\n۱۴۰۵.۱۰.۰۵");
var melIn = Sms(MellatFrom, "حساب1234567890\nواریز707,422,549\nمانده808,486,095\n05/10/01-09:32");
var melOut = Sms(MellatFrom, "حساب1234567890\nبرداشت118,302,500\nمانده690,183,595\n05/10/01-09:36");

bool Is(SmsMessage m, TransactionKind kind, long amount, long balance, string date)
{
    var t = BankSmsParser.Parse(m);
    return t is not null && t.Kind == kind && t.AmountRial == amount && t.BalanceRial == balance
        && BankSmsParser.FormatDate(t.OccurredAtUnix) == PersianText.ToPersianDigits(date);
}
Check("blu cashback", Is(cashback, TransactionKind.Cashback, 241_200, 52_000_200, "1405/09/30، 18:39"));
Check("blu cashback merchant", BankSmsParser.Parse(cashback)!.Merchant == "فروشگاه نمونه");
Check("blu deposit", Is(bluIn, TransactionKind.Deposit, 220_000_000, 120_289_100, "1405/09/29، 01:22"));
Check("blu withdrawal", Is(bluOut, TransactionKind.Withdrawal, 1_790_000, 2_500_200, "1405/10/05، 08:23"));
Check("mellat deposit", Is(melIn, TransactionKind.Deposit, 707_422_549, 808_486_095, "1405/10/01، 09:32"));
Check("mellat withdrawal", Is(melOut, TransactionKind.Withdrawal, 118_302_500, 690_183_595, "1405/10/01، 09:36"));
Check("mellat account number", BankSmsParser.Parse(melIn)!.AccountNumber == "1234567890");
Check("blu sender forms", new[] { "0999 998 7641", "09999987641", "+989999987641", "00989999987641" }.All(x => BankSmsParser.BankOf(x) == Banks.Blu));
Check("unknown sender ignored", BankSmsParser.Parse(Sms("+989121234567", bluIn.Body)) is null);
Check("non-transaction ignored", BankSmsParser.Parse(Sms(MellatFrom, "رمز یکبار مصرف: 123456")) is null);

// ---- Import, matching and balances ----
var bank = New();
bank.Create("ali", "secret123", new UserProfile("علی", 30),
    [new BankAccount("m", Banks.Mellat, "ملت", 100), new BankAccount("b", Banks.Blu, "بلو", 200)]);
BankAccount Account(string id) => bank.GetAccounts().Single(a => a.Id == id);
long Balance(string id) => Ledger.BalanceRial(Account(id), Ledger.History(Account(id), bank.GetAccounts(), bank.GetTransactions()));
Check("opening balance in rial before SMS", Balance("m") == 1000);

var source = new FakeSms([melOut, melIn, cashback, bluOut, bluIn]);
var sync = new SmsSync(source, bank, new TestClock());
Check("imports all five", await sync.RunAsync() == 5);
Check("second sync adds nothing", await sync.RunAsync() == 0 && bank.GetTransactions().Count == 5);
Check("mellat balance from newest message, not arrival order", Balance("m") == 690_183_595);
Check("blu balance from newest message", Balance("b") == 2_500_200);
Check("account number learned", Account("m").AccountNumber == "1234567890");
Check("account order kept after update", bank.GetAccounts()[0].Id == "m");
Check("no message text stored", bank.GetTransactions().All(t => !t.ToString().Contains("سارا")));

var other = BankSmsParser.Parse(Sms(MellatFrom, "حساب1111111111\nواریز10\nمانده20\n05/10/02-10:00"))!;
bank.AddTransactions([other]);
Check("other account number stays unmatched", Ledger.AccountFor(other, bank.GetAccounts()) is null && Balance("m") == 690_183_595);
bank.SaveAccount(new BankAccount("m2", Banks.Mellat, "دوم", 0, "1111111111"));
Check("adding its account links it", Balance("m2") == 20);
bank.SaveAccount(new BankAccount("b2", Banks.Blu, "بلو دوم", 0));
Check("second blu account keeps old history", Balance("b") == 2_500_200 && Balance("b2") == 0);
Check("sum saturates", Ledger.Sum([long.MaxValue, 1]) == long.MaxValue);
Check("account number rules", Validation.AccountNumber("") is null && Validation.AccountNumber("۱۲۳۴۵۶۷۸۹۰") is null && Validation.AccountNumber("12ab") is not null);
var old = System.Text.Json.JsonSerializer.Deserialize<BankAccount>("""{"Id":"x","BankName":"ملت","Title":"t","InitialBalanceToman":5}""");
Check("accounts saved by the previous version still load", old is { AccountNumber: null, InitialBalanceToman: 5 });
// ---- Session cache ----
store.Loads.Clear();
var count = bank.GetTransactions().Count;
bank.GetTransactions();
Check("transactions are decrypted once per session", !store.Loads.Contains("transactions"));
bank.AddTransactions([BankSmsParser.Parse(Sms(MellatFrom, "حساب1234567890\nواریز10\nمانده30\n05/10/03-10:00"))!]);
Check("cache includes new transactions", bank.GetTransactions().Count == count + 1);
bank.Lock();
var hidden = false;
try { bank.GetTransactions(); } catch (InvalidOperationException) { hidden = true; }
Check("cache is not readable after lock", hidden);
store.Loads.Clear();
bank.Login("ali", "secret123");
Check("next session reads storage again", bank.GetTransactions().Count == count + 1 && store.Loads.Contains("transactions"));

// ---- History paging ----
var feed = new Feed<int>(Enumerable.Range(1, 75).ToList());
var first = feed.Next();
Check("first take is one page only", first.Count == 30 && first[0] == 1 && feed.HasMore);
var second = feed.Next();
var third = feed.Next();
Check("pages continue without gaps", second[0] == 31 && third.Count == 15 && third[^1] == 75);
Check("feed ends", !feed.HasMore && feed.Next().Count == 0);
Check("empty feed", !new Feed<int>([]).HasMore);

// ---- Navigation bar items per screen ----
Check("home bar", NavSpec.For(AppScreen.Home).SequenceEqual(
    [NavAction.Home, NavAction.Assistant, NavAction.Settings, NavAction.Lock]));
Check("account bar can scroll to top", NavSpec.For(AppScreen.Account).Contains(NavAction.Top));
Check("form bar saves", NavSpec.For(AppScreen.AccountForm).Contains(NavAction.Save));
Check("every page can go home", Enum.GetValues<AppScreen>().Where(x => x is not (AppScreen.PaymentSelection or AppScreen.AccountSelection or AppScreen.ManageSelection
        or AppScreen.AccountForm))
    .All(x => NavSpec.For(x).Contains(NavAction.Home)));
Check("selection bar", NavSpec.For(AppScreen.PaymentSelection).SequenceEqual(
    [NavAction.Category, NavAction.Label, NavAction.Description, NavAction.Cancel]));

Check("account selection bar", NavSpec.For(AppScreen.AccountSelection).SequenceEqual(
    [NavAction.EditAccount, NavAction.History, NavAction.Cancel]));

// ---- Press and hold ----
Check("hold is clearly longer than a tap", HoldRules.DurationMs >= 700);
Check("small finger jitter still holds", !HoldRules.Moved(3, 4, 8));
Check("scrolling cancels the hold", HoldRules.Moved(0, 30, 8) && HoldRules.Moved(-9, 0, 8));

// ---- Editing an account ----
var all = bank.GetAccounts();
var mellat = all.Single(a => a.Id == "m");
var (renamed, noError) = AccountRules.Build("m", mellat.BankName, " خرج خانه ", "۲٬۰۰۰", mellat.AccountNumber, all);
Check("edit keeps the id and takes every field", noError is null && renamed is { Id: "m", Title: "خرج خانه", InitialBalanceToman: 2000 });
Check("renaming detaches nothing", Ledger.DetachedBy(renamed!, all, bank.GetTransactions()) == 0);
var mellatCount = Ledger.History(mellat, all, bank.GetTransactions()).Count;
Check("changing bank reports lost history", mellatCount > 0
    && Ledger.DetachedBy(renamed! with { BankName = "تجارت" }, all, bank.GetTransactions()) == mellatCount);
Check("changing number reports lost history",
    Ledger.DetachedBy(renamed! with { AccountNumber = "5555555555" }, all, bank.GetTransactions()) == mellatCount);
Check("another account's number is refused", AccountRules.Build("m2", Banks.Mellat, "x", "0", mellat.AccountNumber, all).Error is not null);
Check("own number is accepted", AccountRules.Build("m", Banks.Mellat, "x", "0", mellat.AccountNumber, all).Error is null);
Check("missing fields are refused", AccountRules.Build("z", null, "x", "0", "", all).Error is not null
    && AccountRules.Build("z", Banks.Blu, " ", "0", "", all).Error is not null
    && AccountRules.Build("z", Banks.Blu, "x", "-1", "", all).Error is not null);
bank.SaveAccount(renamed!);
Check("edited account is replaced, not duplicated",
    bank.GetAccounts().Count == all.Count && bank.GetAccounts().Single(a => a.Id == "m").Title == "خرج خانه"
    && Balance("m") == Ledger.BalanceRial(mellat, Ledger.History(mellat, all, bank.GetTransactions())));

// ---- Categories ----
Check("income categories in order", Categories.For(TransactionKind.Deposit).Select(Categories.Name).SequenceEqual(
    ["کش بک", "حقوق", "وام/تسهیلات", "دریافت قرض", "دستمزد خدمات", "متفرقه"]));
Check("cashback uses income categories", Categories.For(TransactionKind.Cashback).SequenceEqual(Categories.For(TransactionKind.Deposit)));
Check("outgoing categories in order", Categories.For(TransactionKind.Withdrawal).Select(Categories.Name).SequenceEqual(
    ["خرید شخصی", "خرید برای خانه", "تفریح", "غذا", "سرمایه گذاری", "قرض دادن", "انتقال به تنخواه", "رفت و آمد", "غیر ضروری", "خرج های ثابت ابتدای ماه"]));
Check("stored category numbers are stable", (int)Category.Cashback == 1 && (int)Category.MonthlyFixed == 110);

// ---- Notes ----
var deposit = bank.GetTransactions().First(t => t.Kind == TransactionKind.Deposit);
var payment = bank.GetTransactions().First(t => t.Kind == TransactionKind.Withdrawal);
bool Rejects(TransactionNote n)
{
    try { bank.SaveNote(n); return false; } catch (ArgumentException) { return true; }
}
bank.SaveNote(new TransactionNote(deposit.Id, Category.Salary, "  كار ", "توضیح محرمانه"));
var note = bank.GetNotes()[deposit.Id];
Check("note saved and trimmed", note is { Category: Category.Salary, Label: "كار", Description: "توضیح محرمانه" });
Check("notes are encrypted", !System.Text.Encoding.UTF8.GetString(store.Rows.Single(r => r.Collection == "notes").Payload).Contains("محرمانه"));
Check("expense category refused for income", Rejects(new TransactionNote(deposit.Id, Category.Food)));
Check("income category refused for payment", Rejects(new TransactionNote(payment.Id, Category.Salary)));
Check("unknown transaction refused", Rejects(new TransactionNote("missing")));
bank.SaveNote(new TransactionNote(payment.Id, Category.Food, "سفر"));
bank.SaveNote(new TransactionNote(deposit.Id, Category.Salary, "کار", new string('x', 900)));
Check("saving again replaces the note", bank.GetNotes().Count == 2 && bank.GetNotes()[deposit.Id].Description!.Length == 500);
var third_ = bank.GetTransactions().First(t => t.Id != deposit.Id && t.Id != payment.Id);
bank.SaveNote(new TransactionNote(third_.Id, Label: "کار"));
Check("most used label first, letter forms merged", bank.GetLabels().SequenceEqual(["کار", "سفر"]));
Check("suggestions filter as typed", Labels.Suggest(bank.GetLabels(), "سف").SequenceEqual(["سفر"]));
Check("exact label is not suggested", Labels.Suggest(bank.GetLabels(), "كار").Count == 0);
bank.SaveNote(new TransactionNote(third_.Id, Label: "  "));
Check("empty values clear a field", bank.GetNotes()[third_.Id].Label is null);
Check("re-import keeps notes", bank.AddTransactions(bank.GetTransactions()) == 0 && bank.GetNotes()[payment.Id].Category == Category.Food);
bank.Lock();
var noteRefused = false;
try { bank.GetNotes(); } catch (InvalidOperationException) { noteRefused = true; }
Check("locked vault hides notes", noteRefused);
bank.Login("ali", "secret123");
Check("notes survive lock and login", bank.GetNotes()[deposit.Id].Category == Category.Salary);

bank.Lock();
var refused = false;
try { await sync.RunAsync(); } catch (InvalidOperationException) { refused = true; }
Check("locked vault refuses SMS import", refused);
bank.Reset();

// ---- New navigation bars ----
Check("manage selection bar", NavSpec.For(AppScreen.ManageSelection).SequenceEqual(
    [NavAction.Delete, NavAction.Update, NavAction.Cancel]));
Check("no bar holds more than five items", Enum.GetValues<AppScreen>().All(x => NavSpec.For(x).Count <= 5));
Check("main, settings and assistant pages can lock", new[] { AppScreen.Home, AppScreen.Settings, AppScreen.Assistant }
    .All(x => NavSpec.For(x).Contains(NavAction.Lock)));

// ---- Deleting an account ----
var del = New();
del.Create("ali", "secret123", new UserProfile("علی", 30),
    [new BankAccount("m", Banks.Mellat, "ملت", 100, "1234567890"), new BankAccount("o", Banks.Mellat, "دوم", 50),
     new BankAccount("b", Banks.Blu, "بلو", 200)]);
var delSync = new SmsSync(source, del, new TestClock());
await delSync.RunAsync();
var goner = del.GetTransactions().First(t => t.BankName == Banks.Mellat);
var stays = del.GetTransactions().First(t => t.BankName == Banks.Blu);
del.SaveNote(new TransactionNote(goner.Id, Label: "الف"));
del.SaveNote(new TransactionNote(stays.Id, Label: "ب"));
Check("unknown account is not deleted", !del.DeleteAccount("zzz") && del.GetAccounts().Count == 3);
Check("account is deleted", del.DeleteAccount("m") && del.GetAccounts().Select(a => a.Id).SequenceEqual(["o", "b"]));
Check("its history is deleted, others stay", del.GetTransactions().Count == 3
    && del.GetTransactions().All(t => t.BankName == Banks.Blu));
Check("its notes are deleted, others stay", del.GetNotes().Keys.SequenceEqual([stays.Id]));
Check("rows left storage", store.Rows.Count(r => r.Collection == "transactions") == 3
    && !store.Rows.Any(r => r.Collection == "accounts" && r.Id == "m"));
Check("re-import does not bring history back", await delSync.RunAsync() == 0 && del.GetTransactions().Count == 3);
SmsTransaction Later(string day) =>
    BankSmsParser.Parse(Sms(MellatFrom, $"حساب1234567890\nواریز10\nمانده30\n05/10/{day}-10:00"))!;
Check("new messages of a deleted number are not given to another account",
    del.AddTransactions([Later("04")]) == 0 && del.GetAccounts().Single(a => a.Id == "o").AccountNumber is null);
del.SaveAccount(new BankAccount("m3", Banks.Mellat, "ملت", 0, "1234567890"));
Check("adding the number again accepts new messages", del.AddTransactions([Later("05")]) == 1);
del.Lock();
Check("deletion survives lock and login", del.Login("ali", "secret123").Status == LoginStatus.Success
    && del.GetAccounts().Count == 3 && del.GetTransactions().Count == 4);
del.Lock();
var deleteRefused = false;
try { del.DeleteAccount("b"); } catch (InvalidOperationException) { deleteRefused = true; }
Check("locked vault refuses delete", deleteRefused && store.Rows.Count(r => r.Collection == "accounts") == 3);
del.Login("ali", "secret123");
Check("every account can be deleted", del.GetAccounts().ToList().All(a => del.DeleteAccount(a.Id))
    && del.GetAccounts().Count == 0 && del.GetTransactions().Count == 0 && del.GetNotes().Count == 0);
del.Reset();

// ---- Account management moved into settings ----
Check("manage page bar", NavSpec.For(AppScreen.ManageAccounts).SequenceEqual(
    [NavAction.Home, NavAction.Settings, NavAction.Back]));
Check("account bar filters by date", NavSpec.For(AppScreen.Account).SequenceEqual(
    [NavAction.Home, NavAction.Top, NavAction.DateFilter]));
Check("account form goes back or saves", NavSpec.For(AppScreen.AccountForm).SequenceEqual(
    [NavAction.Back, NavAction.Save]));

// ---- Shamsi calendar ----
var nowruz = new DateOnly(2026, 3, 21);
Check("shamsi parts", PersianDates.Parts(nowruz) == (1405, 1, 1) && PersianDates.Date(1405, 1, 1) == nowruz);
Check("shamsi format", PersianDates.Format(nowruz) == "۱۴۰۵/۰۱/۰۱");
var grid = PersianDates.MonthGrid(1405, 10);
Check("month grid is six weeks from a Saturday", grid.Count == 42 && grid[0].DayOfWeek == DayOfWeek.Saturday);
Check("month grid holds the whole month", grid.Count(d => PersianDates.Parts(d).Month == 10) == 30
    && grid.Take(7).Contains(PersianDates.Date(1405, 10, 1)));
Check("leap Esfand has 30 days", PersianDates.MonthGrid(1403, 12).Count(d => PersianDates.Parts(d).Month == 12) == 30);
Check("a day starts at Tehran midnight",
    PersianDates.DayOf(new DateTimeOffset(2026, 3, 20, 20, 30, 0, TimeSpan.Zero).ToUnixTimeSeconds()) == nowruz
    && PersianDates.DayOf(new DateTimeOffset(2026, 3, 20, 20, 29, 59, TimeSpan.Zero).ToUnixTimeSeconds()) == nowruz.AddDays(-1));

var view = new CalendarCursor(nowruz);
view.Previous();
Check("previous month crosses the year", (view.Year, view.Month) == (1404, 12));
view.Next();
Check("next month crosses back", (view.Year, view.Month) == (1405, 1));
view.ShowMonths();
view.Next();
Check("arrows step a year on the month list", view.Year == 1406 && view.Mode == CalendarMode.Months);
view.PickMonth(7);
Check("picking a month shows its days", view.Month == 7 && view.Mode == CalendarMode.Days);
view.ShowYears();
Check("year page surrounds the shown year", view.Years.Count == 9 && view.Years[0] == 1402 && view.Years.Contains(1406));
view.Next();
Check("arrows step a page of years", view.Years[0] == 1411);
view.PickYear(1412);
Check("picking a year offers its months", view.Year == 1412 && view.Mode == CalendarMode.Months);
view.Show(PersianDates.Date(PersianDates.MinYear, 1, 1));
view.Previous();
Check("calendar stops at its first month", (view.Year, view.Month) == (PersianDates.MinYear, 1));

// ---- Date range filter ----
SmsTransaction On(int day, int hour) => new($"d{day}-{hour}", Banks.Blu, null, TransactionKind.Deposit, 1, 1,
    new DateTimeOffset(PersianDates.Date(1405, 10, day).ToDateTime(new TimeOnly(hour, 0)), PersianDates.Tehran)
        .ToUnixTimeSeconds(), 0);
IReadOnlyList<SmsTransaction> days = [On(5, 23), On(5, 0), On(3, 12), On(1, 0)];
DateOnly Dey(int day) => PersianDates.Date(1405, 10, day);
string Ids(DateRange r) => string.Join(",", r.Apply(days).Select(t => t.Id));
Check("both ends are included", Ids(new DateRange(Dey(3), Dey(5))) == "d5-23,d5-0,d3-12");
Check("one day range", Ids(new DateRange(Dey(5), Dey(5))) == "d5-23,d5-0");
Check("open ends", Ids(new DateRange(Dey(4), null)) == "d5-23,d5-0" && Ids(new DateRange(null, Dey(1))) == "d1-0");
Check("reversed ends are swapped", new DateRange(Dey(5), Dey(3)) == new DateRange(Dey(3), Dey(5)));
Check("no dates shows everything", new DateRange(null, null).IsEmpty && ReferenceEquals(new DateRange(null, null).Apply(days), days));
Check("empty result", Ids(new DateRange(Dey(10), Dey(12))) == "");
Check("range label", new DateRange(Dey(1), null).ToString() == "از ۱۴۰۵/۱۰/۰۱");

// ---- Quick ranges ----
var azar30 = PersianDates.Date(1405, 9, 30);
Check("last seven days include today", DateRange.LastDays(Dey(7), 7) == new DateRange(Dey(1), Dey(7)));
Check("this month is whole", DateRange.MonthOf(Dey(15)) == new DateRange(Dey(1), Dey(30)));
Check("month before", DateRange.MonthBefore(Dey(15)) == new DateRange(PersianDates.Date(1405, 9, 1), azar30));
Check("month before Farvardin is last Esfand", DateRange.MonthBefore(PersianDates.Date(1404, 1, 10))
    == new DateRange(PersianDates.Date(1403, 12, 1), PersianDates.Date(1403, 12, 30)));
Check("Esfand of a common year", DateRange.MonthOf(PersianDates.Date(1404, 12, 5)).To == PersianDates.Date(1404, 12, 29));

// ---- Swipe ----
Check("drag right turns to the next page", SwipeRules.Read(90, 10, 48) == PageSwipe.ToRight
    && SwipeRules.Step(PageSwipe.ToRight) == 1);
Check("drag left turns back", SwipeRules.Read(-90, -10, 48) == PageSwipe.ToLeft && SwipeRules.Step(PageSwipe.ToLeft) == -1);
Check("short drag is not a swipe", SwipeRules.Read(30, 0, 48) == PageSwipe.None && SwipeRules.Step(PageSwipe.None) == 0);
Check("vertical drag stays with scrolling", SwipeRules.Read(60, 120, 48) == PageSwipe.None && !SwipeRules.Claims(20, 40, 8));
Check("tap jitter is not claimed", !SwipeRules.Claims(5, 1, 8) && SwipeRules.Claims(20, 4, 8));

// ---- Theme choice ----
Check("no saved theme follows the phone", ThemeChoice.Parse(null) == ThemeMode.System
    && ThemeChoice.Parse("junk") == ThemeMode.System);
Check("saved theme is read back", Enum.GetValues<ThemeMode>().All(m => ThemeChoice.Parse(m.ToString()) == m));
Check("switch position", ThemeChoice.IsDark(ThemeMode.Dark, false) && !ThemeChoice.IsDark(ThemeMode.Light, true)
    && ThemeChoice.IsDark(ThemeMode.System, true) && !ThemeChoice.IsDark(ThemeMode.System, false));

// ---- AI chat (placeholder) ----
var chat = new ChatSession(new PlaceholderAssistant());
Check("blank message is not sent", !await chat.SendAsync("  ") && !await chat.SendAsync(null) && chat.Messages.Count == 0);
Check("message gets the default reply", await chat.SendAsync("  سلام ") && chat.Messages.SequenceEqual(
    [new ChatMessage("سلام", true), new ChatMessage(PlaceholderAssistant.Reply, false)]));
await chat.SendAsync(new string('x', 2000));
Check("long message is cut", chat.Messages[2].Text.Length == ChatSession.MaxLength);

return failed;

sealed class FakeSms(IReadOnlyList<SmsMessage> messages) : ISmsSource
{
    public Task<IReadOnlyList<SmsMessage>> ReadSinceAsync(DateTimeOffset since, CancellationToken cancellation = default) =>
        Task.FromResult(messages);
}

sealed class NoSealer : IDeviceSealer
{
    public byte[] Seal(byte[] plain) => plain;
    public byte[] Open(byte[] data) => data;
}

sealed class MemoryStore : IRecordStore
{
    public List<StoredRecord> Rows { get; } = [];
    public void Save(IReadOnlyList<StoredRecord> records)
    {
        foreach (var r in records)
        {
            var i = Rows.FindIndex(x => x.Collection == r.Collection && x.Id == r.Id);
            if (i < 0) Rows.Add(r); else Rows[i] = r;
        }
    }
    public List<string> Loads { get; } = [];
    public IReadOnlyList<StoredRecord> Load(string collection)
    {
        Loads.Add(collection);
        return Rows.Where(r => r.Collection == collection).ToList();
    }
    public void Apply(IReadOnlyList<StoredRecord> save, IReadOnlyList<RecordKey> delete)
    {
        Rows.RemoveAll(r => delete.Contains(new RecordKey(r.Collection, r.Id)));
        Save(save);
    }
    public void Clear() => Rows.Clear();
}

sealed class TestClock : TimeProvider
{
    private DateTimeOffset _now = DateTimeOffset.UnixEpoch.AddYears(56);
    public override DateTimeOffset GetUtcNow() => _now;
    public void Advance(TimeSpan by) => _now += by;
}
