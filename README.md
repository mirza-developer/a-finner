# A-Finner

Android-only personal finance app in Persian (RTL), built with .NET MAUI (.NET 11).

## Features
- Five-step first run: name, age, bank accounts with opening balance (toman), user name and password, optional fingerprint.
- Password or fingerprint login, home overview, lock button, auto-lock after 30 s in the background.
- Bank SMS tracking (Blu, Mellat): current balance and transaction history per account. See below.
- Hold an account on the main page to edit all of its data.
- Hold a payment to give it a category, a label (with suggestions) and a description.
- Glass navigation bar, settings screen (fingerprint, SMS access), history that loads 30 rows at a time.
- Adaptive app icon with a themed (monochrome) variant.
- Encrypted on-device storage. No network permission in Release builds, no cloud backup.
- "Firouzeh Glass" design system ([DESIGN.md](DESIGN.md)).

## Bank SMS tracking
| Bank | Sender | Recognised messages |
|---|---|---|
| Blu (بلوبانک) | 0999 998 7641 | واریز پول، برداشت پول، برگشت پول |
| Mellat (ملت) | Bank Mellat | واریز، برداشت |

- Turn it on under «تنظیمات» and allow SMS access. The last 90 days are imported, then new messages are read while the app is unlocked, or at the next unlock. A message deleted before that is missed.
- The balance is the one the bank wrote in the newest message; until then it is your opening balance.
- Banks send rial; the app shows toman, rounded down.
- Mellat messages carry an account number. With one Mellat account it is learned automatically; with several, hold each account, choose «ویرایش حساب» and enter its number.
- If the permission is greyed out for a sideloaded APK: system Settings > Apps > A-Finner > ⋮ > Allow restricted settings.

## Categories
Hold a payment in an account's history, then choose «دسته‌بندی», «برچسب» or «توضیحات».

| Money in | Money out |
|---|---|
| کش بک، حقوق، وام/تسهیلات، دریافت قرض، دستمزد خدمات، متفرقه | خرید شخصی، خرید برای خانه، تفریح، غذا، سرمایه گذاری، قرض دادن، انتقال به تنخواه، رفت و آمد، غیر ضروری، خرج های ثابت ابتدای ماه |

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
`dotnet run --project tests/Core.Tests` (needs only the SDK; covers encryption, login, lockout, SMS parsing of real bank formats, import and balances).

## Important
- A forgotten password cannot be recovered. The only option is to erase the app data.
- Uninstalling the app deletes the data. There is no export yet.

More: [security model](docs/SECURITY.md), [guide for agents and contributors](AGENTS.md).
