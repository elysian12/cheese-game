#!/bin/bash
# Makes the upload key for Google Play, once. You choose the password; it goes into your Mac's keychain and nowhere else.
# The key lies outside the project. Back up both: ~/.cheeserider/upload.jks and the password.
set -euo pipefail
dir="$HOME/.cheeserider"; key="$dir/upload.jks"; item="Cheese Rider upload key"
tool=$(ls -d /Applications/Unity/*/PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool /Applications/Unity/Hub/Editor/*/PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool 2>/dev/null | tail -1 || true)
[ -x "$tool" ] || { echo "Unity's keytool was not found."; exit 1; }
[ ! -e "$key" ] || { echo "There is already a key: $key. Nothing was changed."; exit 1; }
if ! security find-generic-password -a upload -s "$item" >/dev/null 2>&1; then
  echo "Choose a password for the upload key (12 characters or more) and write it down in a safe place."
  security add-generic-password -a upload -s "$item" -w
fi
KEYPW=$(security find-generic-password -a upload -s "$item" -w); export KEYPW
[ ${#KEYPW} -ge 12 ] || { security delete-generic-password -a upload -s "$item" >/dev/null; echo "Too short, please run it again."; exit 1; }
mkdir -p "$dir"; chmod 700 "$dir"
"$tool" -genkeypair -keystore "$key" -storetype PKCS12 -alias upload -keyalg RSA -keysize 4096 -validity 10950 -dname "CN=Cheese Rider" -storepass:env KEYPW -keypass:env KEYPW
chmod 600 "$key"; echo; echo "Done: $key"; echo "Now copy this file and the password to a safe place outside this Mac."
