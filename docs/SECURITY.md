# Security model

## Key hierarchy
- A random 256-bit data key (DEK) encrypts every record with AES-256-GCM. Collection and id are authenticated, so rows cannot be swapped.
- The DEK is wrapped by PBKDF2-HMAC-SHA256 (600,000 iterations, random salt) of the password. The password is never stored.
- Optionally it is also wrapped by a Keystore key that requires a strong biometric for each use and is invalidated when fingerprints change.
- The header holding these values is sealed by a second, non-exportable Keystore key (StrongBox when available), so copied files cannot be attacked on another machine.

## SMS
- `READ_SMS` only, requested on demand. Messages from other senders are skipped on device; only extracted fields are stored, encrypted. SMS text is not stored, logged or sent.
- A sender name can be spoofed, so SMS balances are informational, not proof of funds.

## Access control
Single local user. Pages with personal data are not built while locked, and the vault refuses reads and writes without the key.

## Deleting an account
The account, its transactions and notes are removed in one database transaction. A small encrypted record (bank, account number, transaction ids) stays so SMS import does not restore them. Deleted rows may remain, still encrypted, in free database space. The SMS messages on the phone are not touched.

## AI chat
No AI service is connected. Messages stay in memory, are not stored or sent, and no vault data is given to the assistant.

## Release signing
The key is created on the owner's computer and kept outside the repository. CI receives it through GitHub Actions
secrets, writes it to a temporary file for the build and deletes it. Anyone who can change workflows on `master` can reach
those secrets, so limit write access. Releases of a public repository are downloadable by anyone.

## Protections
Categories, labels and descriptions are encrypted like all other records and never logged.
Decrypted transactions are cached in memory while unlocked and dropped on lock.
Persistent login lockout (30 s after 5 failures, doubling to 1 h), auto-lock, FLAG_SECURE (Release),
overlay/tapjacking defenses, backup and device transfer excluded, no network use.

## Limits
- The theme choice is stored unencrypted in Preferences. It holds no personal data.
- A rooted or compromised device can read memory while the app is unlocked. Passwords pass through immutable .NET strings.
- Lockout uses the wall clock, so changing the device time can shorten a wait.
- Record counts, collection names and timestamps are not encrypted.
- Resetting the app erases everything, and anyone holding the unlocked phone can do it from the login screen.
- Not independently audited.
