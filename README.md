# A-Finner

Android-only personal finance app in Persian (RTL), built with .NET MAUI (.NET 11).

## Features
- Five-step first run: name, age, bank accounts with opening balance (toman), user name and password, optional fingerprint.
- Password or fingerprint login, home overview, lock button, auto-lock after 30 s in the background.
- Bank SMS tracking (Blu, Mellat): current balance and transaction history per account. See below.
- Hold an account on the main page to edit all of its data.
- Settings → «مدیریت حساب‌ها»: add an account, or hold one to update it or delete it with its history after a confirmation.
- Dark mode switch in Settings; until you use it the app follows the phone.
- Filter an account's history by a Shamsi date range, with quick ranges and a calendar you swipe between months.
- «AI» chat screen. This is a preview of the interface: every message gets the same sample reply.
- Hold a payment to give it a category, a label (with suggestions) and a description.
- Glass navigation bar, settings screen (account management, dark mode, fingerprint, SMS access), history that loads 30 rows at a time.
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

## Releases
Every push to `master` runs the tests, builds signed packages and publishes them under **Releases** as `v<MainVersion>` (pre-release). Set the Android display version and release tag in `A-Finner/A-Finner.csproj` via `MainVersion`; the workflow uses its run number for Android's increasing version code.

| File | For |
|---|---|
| `universal.apk` | any supported phone |
| `arm64-v8a.apk` | most current phones, including Galaxy S24 Ultra |
| `armeabi-v7a.apk` | older 32-bit phones |
| `x86_64.apk` | emulators and x86-64 devices |
| `universal.aab` | Google Play |

32-bit x86 is not offered because .NET 11 cannot build it.

### One-time setup
1. Create the signing key on your own computer: `scripts/create-signing-key.ps1` (Windows) or `scripts/create-signing-key.sh`.
   It saves the key in `~/afinner-signing` and sets the `ANDROID_KEYSTORE_BASE64` and `ANDROID_KEYSTORE_PASSWORD` secrets.
2. Back up that folder. Never commit it. A lost key means installed apps cannot be updated.
3. Push to `master` to publish.

A phone that has a build signed with another key (such as one run from your computer) must uninstall it first,
which **erases the app data**.

## Tests
`dotnet run --project tests/Core.Tests` (needs only the SDK; covers encryption, login, lockout, SMS parsing of real bank formats, import and balances).

## Important
- A forgotten password cannot be recovered. The only option is to erase the app data.
- Uninstalling the app deletes the data. There is no export yet.

More: [security model](docs/SECURITY.md), [guide for agents and contributors](AGENTS.md).
