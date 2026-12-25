# A-Finner

Android-only personal finance app in Persian (RTL), built with .NET MAUI (.NET 11).

## Features
- Five-step first run: name, age, bank accounts with opening balance (toman), user name and password, optional fingerprint.
- Password or fingerprint login, home overview, lock button, auto-lock after 30 s in the background.
- Encrypted on-device storage. No network permission in Release builds, no cloud backup.
- "Firouzeh Glass" design system ([DESIGN.md](DESIGN.md)).

## Requirements
.NET 11 SDK, `dotnet workload install maui-android`, Android SDK. Devices: Android 11 (API 30) or later.

## Run on a phone (e.g. Galaxy S24 Ultra)
1. On the phone enable Developer options and USB debugging.
2. `dotnet build A-Finner -t:Run -f net11.0-android`

## Release APK
```bash
keytool -genkeypair -v -keystore afinner.keystore -alias afinner -keyalg RSA -keysize 4096 -validity 10000
export AFINNER_PASS='your-keystore-password'
dotnet publish A-Finner -f net11.0-android -c Release \
  -p:AndroidKeyStore=true -p:AndroidSigningKeyStore=$PWD/afinner.keystore \
  -p:AndroidSigningKeyAlias=afinner \
  -p:AndroidSigningKeyPass=env:AFINNER_PASS -p:AndroidSigningStorePass=env:AFINNER_PASS
```
Keep the keystore outside git and back it up: updates must be signed with the same key.
Release builds block screenshots; Debug builds allow them.

## Tests
`dotnet run --project tests/Core.Tests` (needs only the SDK; covers encryption, login, lockout, parsing).

## Important
- A forgotten password cannot be recovered. The only option is to erase the app data.
- Uninstalling the app deletes the data. There is no export yet.

More: [security model](docs/SECURITY.md), [guide for agents and contributors](AGENTS.md).
