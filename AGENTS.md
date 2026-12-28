# Guide for AI agents and contributors

## Project
Android-only .NET MAUI app (net11.0-android, min API 30), Persian and RTL. UI is C#, not XAML.

## Layout
- `A-Finner/Core/`: pure C#, no MAUI or Android references. Models, crypto, vault, validation.
- `A-Finner/Platforms/Android/`: Keystore, biometric, SQLite (namespace `A_Finner.Droid`).
- `A-Finner/DesignSystem/`: tokens and components. Read `DESIGN.md` before any UI change.
- `A-Finner/Features/<Name>/`: one folder per screen or feature.
- `tests/Core.Tests/`: run `dotnet run --project tests/Core.Tests` after any Core change.

## Rules
- UI strings are Persian. Code and comments are English.
- No raw colors, sizes or unstyled controls in Features; use `Tokens` and `Glass`.
- Money is `long` toman. Parse input with `PersianText`.
- All personal data goes through `VaultService`. Never use Preferences or plain files for it. The only Preferences value is the theme choice, which the login screen needs while the vault is locked.
- Colors and material values exist for light and dark (`Tokens`); see "Dark mode" in `DESIGN.md`.
- Never log personal data, passwords, keys or SMS content.
- New permissions or NuGet packages need a stated reason in the change.
- A new record type: add the model, a `[JsonSerializable]` line in `VaultJson`, and vault methods using a new collection name. Changes to existing models must stay readable by old data.
- Change `vault.db` schema only with a migration in `OnUpgrade`. Change the crypto format only with a new version and a migration.

## Bank SMS
- Parsing: `Core/Messaging/BankSmsParser.cs`. New bank or format: add the sender in `BankOf`, a parse method, the name in `Banks`, and a real-format message with made-up personal values as a test. Never guess a format.
- Matching and balances: `Core/Models/Ledger.cs`. Import: `SmsSync`, `VaultService.AddTransactions` (idempotent).
- Android: `Platforms/Android/Sms/InboxSmsSource.cs`. Only `READ_SMS`, requested when the user turns the feature on. Do not add `RECEIVE_SMS` or `SEND_SMS` without a stated need.
- Store extracted fields only, never the message text. Never log or transmit it.
- Android 17 delays messages with one-time codes by 3 hours for apps targeting API 37. Build no OTP flow on raw SMS.
- Google Play strictly restricts SMS permissions; check eligibility before planning a Play release.

## Categories and notes
- `Core/Models/Categories.cs` holds the categories and their stored numbers. Add new ones with new numbers; never renumber.
- Notes live in the `notes` collection keyed by transaction id, so SMS re-import cannot overwrite them. Write only through `VaultService.SaveNote`, which validates.

## Selecting and editing
- Use `HoldableView` for press-and-hold; do not use `LongPressGestureRecognizer` (Android fixes it at about 400 ms).
- Account input is validated by `AccountRules`, for both add and edit. Before saving an edit, warn if `Ledger.DetachedBy` is above zero.

## Screens and access
- Every signed-in page sets a navigation bar: add the screen to `NavSpec`, wire actions in `AppNav`, test the items.
- Settings belong in `Features/Settings`, not on Home. Account management is reached only from Settings; do not add it to the Home bar.
- Shamsi dates come from `Core/Calendar` (`PersianDates`, Tehran days); date choice uses `DesignSystem/PersianDatePicker`; swipe handling is `SwipeArea` + `Core/Input/SwipeRules`.
- Navigation: the account history bar has no settings or lock item; manage accounts goes back to Settings, and the account form goes back to manage accounts. Keep `NavSpec` and its tests in step.
- There are no database migrations to write for UI-only changes: storage is one encrypted record table (`SqliteRecordStore`).
- `AccountFormPage.ReturnTo<T>()` sets where save and back lead.
- Lists that can grow use `CollectionView` + `Feed<T>`, with a recyclable row like `TransactionView`.
- `VaultService` caches decrypted transactions per session; any new write or lock path must keep that cache correct.
- A page showing personal data implements `IRequiresUnlock`; open pages only through `Navigator.Go<T>`.
- There is one local user and no roles: the unlocked vault is the authorization. Every data read or write goes through `VaultService`, which throws when locked.
- Secondary pages provide a back button and override `OnBackButtonPressed`.

## Deleting accounts
- Only through `VaultService.DeleteAccount`, after a confirmation dialog. It removes the account, its transactions and their notes in one `IRecordStore.Apply` transaction.
- It also writes a `RemovedAccount` record, so SMS import does not restore the history or give new messages of that account number to another account. Keep this check in `AddTransactions`.

## AI chat
- `Core/Assistant`: `IAssistant` gets only the text the person typed. `PlaceholderAssistant` returns a fixed reply.
- Chat is kept in memory and is not stored.
- A real service is a security change: it needs the network permission (absent in Release today), the person's consent, and an update to `docs/SECURITY.md`. Never send vault or SMS data without that.

## Releases
- `.github/workflows/android-release.yml` publishes on push to `master`; build logic is in `scripts/publish-android.sh`.
- Never commit keys or passwords, print them, or make the key available to other branches or pull requests. Keep actions pinned to commit hashes.
- The application id and signing key must not change, or updates stop installing.

## Before finishing
Build the app, run the tests, check light, dark, RTL, large font and fingerprint on a real device, and update the docs.
