#!/usr/bin/env bash
# Builds signed APKs (universal and one per CPU type) plus an AAB into dist/.
# Needs: VERSION_CODE, ANDROID_KEYSTORE_PATH, ANDROID_KEYSTORE_PASSWORD, ANDROID_KEY_ALIAS, ANDROID_HOME.
set -euo pipefail

: "${VERSION_CODE:?}" "${ANDROID_KEYSTORE_PATH:?}" "${ANDROID_KEYSTORE_PASSWORD:?}" "${ANDROID_KEY_ALIAS:?}" "${ANDROID_HOME:?}"
export ANDROID_KEYSTORE_PASSWORD
cd "$(dirname "$0")/.."

PROJECT=A-Finner/A-Finner.csproj
VERSION="$(dotnet msbuild "$PROJECT" -getProperty:MainVersion)"
: "${VERSION:?MainVersion must be set in A-Finner.csproj}"
DIST=dist
APKSIGNER=$(find "$ANDROID_HOME/build-tools" -maxdepth 2 -name apksigner | sort -V | tail -1)
[ -n "$APKSIGNER" ] || { echo "apksigner not found under $ANDROID_HOME/build-tools" >&2; exit 1; }
rm -rf "$DIST" && mkdir -p "$DIST"

publish() { # output-dir, extra MSBuild arguments
  local out=$1; shift
  rm -rf A-Finner/bin A-Finner/obj "$out" # a previous CPU type must not leak into this package
  dotnet publish "$PROJECT" -f net11.0-android -c Release -o "$out" \
    -p:ApplicationVersion="$VERSION_CODE" \
    -p:AndroidKeyStore=true \
    -p:AndroidSigningKeyStore="$ANDROID_KEYSTORE_PATH" \
    -p:AndroidSigningKeyAlias="$ANDROID_KEY_ALIAS" \
    -p:AndroidSigningKeyPass=env:ANDROID_KEYSTORE_PASSWORD \
    -p:AndroidSigningStorePass=env:ANDROID_KEYSTORE_PASSWORD \
    "$@"
}

# A package is accepted only if its signature verifies and it holds exactly the expected CPU types.
check() { # apk, expected ABIs...
  local apk=$1; shift
  "$APKSIGNER" verify --min-sdk-version 30 "$apk"
  local found expected
  found=$(unzip -Z1 "$apk" | sed -n 's#^lib/\([^/]*\)/.*#\1#p' | sort -u | xargs)
  expected=$(printf '%s\n' "$@" | sort -u | xargs)
  [ "$found" = "$expected" ] || { echo "$apk contains [$found], expected [$expected]" >&2; exit 1; }
  echo "OK $apk [$found]"
}

signed() { # directory, extension
  local file
  file=$(find "$1" -maxdepth 1 -name "*-Signed.$2" | head -1)
  [ -n "$file" ] || { echo "No signed $2 in $1" >&2; exit 1; }
  echo "$file"
}

# Universal: every CPU type listed in the project, as APK and AAB.
publish out/universal
apk=$(signed out/universal apk); aab=$(signed out/universal aab)
cp "$apk" "$DIST/A-Finner-$VERSION-universal.apk"
cp "$aab" "$DIST/A-Finner-$VERSION-universal.aab"
check "$DIST/A-Finner-$VERSION-universal.apk" arm64-v8a armeabi-v7a x86_64

# One smaller APK per CPU type: "runtime-identifier abi-name".
for pair in "android-arm64 arm64-v8a" "android-arm armeabi-v7a" "android-x64 x86_64"; do
  read -r rid abi <<< "$pair"
  publish "out/$abi" -p:RuntimeIdentifiers="$rid" -p:AndroidPackageFormats=apk
  apk=$(signed "out/$abi" apk)
  cp "$apk" "$DIST/A-Finner-$VERSION-$abi.apk"
  check "$DIST/A-Finner-$VERSION-$abi.apk" "$abi"
done

"$APKSIGNER" verify --min-sdk-version 30 --print-certs "$DIST/A-Finner-$VERSION-universal.apk" \
  | grep -i 'SHA-256 digest' | head -1 > certificate.txt
(cd "$DIST" && sha256sum A-Finner-* > SHA256SUMS.txt)
ls -l "$DIST"
