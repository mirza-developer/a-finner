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
- All personal data goes through `VaultService`. Never use Preferences or plain files for it.
- Never log personal data, passwords, keys or SMS content.
- New permissions or NuGet packages need a stated reason in the change.
- A new record type: add the model, a `[JsonSerializable]` line in `VaultJson`, and vault methods using a new collection name. Changes to existing models must stay readable by old data.
- Change `vault.db` schema only with a migration in `OnUpgrade`. Change the crypto format only with a new version and a migration.

## Adding SMS (not implemented yet)
1. Implement `ISmsSource` under `Platforms/Android/`; request `READ_SMS` at runtime, only when the user turns the feature on, after explaining why in Persian. Declare `RECEIVE_SMS` only if live import is needed.
2. Android 17: apps targeting API 37 see SMS messages that contain one-time codes only after a 3-hour delay. Do not build any OTP flow on raw SMS.
3. Google Play strictly restricts SMS permissions; confirm eligibility before planning a Play release. Sideloaded apps may also need "Allow restricted settings" in the app's system info page.
4. Filter to known bank senders on device, parse, store only the extracted transaction through the vault. Never send SMS text anywhere.

## Before finishing
Build the app, run the tests, check light, dark, RTL, large font and fingerprint on a real device, and update the docs.
