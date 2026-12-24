#!/bin/bash
# The signed app bundle for Google Play: UnityCheese/Build/CheeseRider.aab. With "apk": the same program as an APK, to try it on an emulator.
# The key comes from Tools/make_upload_key.sh, the password from the Mac's keychain. Raise the version code (Project Settings, Player, Bundle Version Code) before every upload after the first.
set -euo pipefail; cd "$(dirname "$0")/.."
export CHEESE_KEY="${CHEESE_KEY:-$HOME/.cheeserider/upload.jks}" CHEESE_APK=$([ "${1:-}" = apk ] && echo 1 || echo 0)
CHEESE_KEYPW=${CHEESE_KEYPW:-$(security find-generic-password -a upload -s "Cheese Rider upload key" -w)} || { echo "No password in the keychain: run Tools/make_upload_key.sh once."; exit 1; }; export CHEESE_KEYPW
U=$(ls -d /Applications/Unity/Unity-*/Unity.app /Applications/Unity/Hub/Editor/*/Unity.app 2>/dev/null | tail -1 || true); log=${LOG:-UnityCheese/Build/store.log}; mkdir -p UnityCheese/Build
# Photon's release library for the store, its debug library for development. The builder refuses the wrong one.
photon() { (cd UnityCheese/Assets/Photon/Fusion/Assemblies; rm -f Fusion.*.pdb Fusion.*.pdb.meta; for f in Common Log Realtime Runtime Sockets; do cp "$1/Fusion.$f.dll.$2" "Fusion.$f.dll"; [ ! -e "$1/Fusion.$f.pdb.$2" ] || cp "$1/Fusion.$f.pdb.$2" "Fusion.$f.pdb"; done); }
trap 'photon Debug debug' EXIT; photon Release release
nice -n 15 "$U/Contents/MacOS/Unity" -batchmode -quit -projectPath "$PWD/UnityCheese" -buildTarget Android -executeMethod Builder.BuildStore -logFile "$log" || { grep -E "error CS|Exception" "$log" | sort -u | head; exit 1; }
grep "CHEESE apk built" "$log" | tail -1
