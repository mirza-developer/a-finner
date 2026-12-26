#!/usr/bin/env bash
# Run ONCE on your own computer. Creates the release key outside the repository
# and stores it as GitHub Actions secrets (needs the GitHub CLI, "gh auth login").
set -euo pipefail

DIR="${1:-$HOME/afinner-signing}"
KEYSTORE="$DIR/afinner-release.keystore"
command -v keytool >/dev/null || { echo "keytool not found: install a JDK (21)." >&2; exit 1; }
[ ! -e "$KEYSTORE" ] || { echo "$KEYSTORE already exists. Never replace a release key." >&2; exit 1; }

umask 077
mkdir -p "$DIR"
AFINNER_PASS=$(head -c 512 /dev/urandom | LC_ALL=C tr -dc 'A-Za-z0-9' | head -c 32)
export AFINNER_PASS
keytool -genkeypair -keystore "$KEYSTORE" -storetype PKCS12 -alias afinner \
  -keyalg RSA -keysize 4096 -validity 10000 -dname "CN=A-Finner" \
  -storepass:env AFINNER_PASS -keypass:env AFINNER_PASS
printf '%s' "$AFINNER_PASS" > "$DIR/password.txt"
base64 < "$KEYSTORE" | tr -d '\n' > "$DIR/keystore.base64.txt"

if command -v gh >/dev/null && gh auth status >/dev/null 2>&1; then
  gh secret set ANDROID_KEYSTORE_BASE64 < "$DIR/keystore.base64.txt"
  gh secret set ANDROID_KEYSTORE_PASSWORD < "$DIR/password.txt"
  echo "GitHub secrets set."
else
  echo "Add these in GitHub > Settings > Secrets and variables > Actions:"
  echo "  ANDROID_KEYSTORE_BASE64   = contents of $DIR/keystore.base64.txt"
  echo "  ANDROID_KEYSTORE_PASSWORD = contents of $DIR/password.txt"
fi
echo "BACK UP $DIR somewhere safe. Without this key you cannot update installed apps."
