#!/bin/bash
# Names for crash reports: sends the symbols of an IL2CPP build to Firebase Crashlytics, so that its console shows functions instead of numbers.
# After a build:  Tools/upload_symbols.sh test     or     Tools/upload_symbols.sh store
# Uses Google's own tool (firebase-crashlytics-buildtools) and Unity's Java. Needs no Firebase login: the app id in google-services.json says where they belong.
set -euo pipefail; cd "$(dirname "$0")/.."; V=3.0.8
case "${1:-}" in test) pkg=com.cheeserider.game.dev; name=CheeseRider;; store) pkg=com.cheeserider.game; name=CheeseRider;; *) echo "test or store?"; exit 1;; esac
root=$PWD; app=$(python3 -c "import json,sys; print(next(c['client_info']['mobilesdk_app_id'] for c in json.load(open('UnityCheese/Assets/google-services.json'))['client'] if c['client_info']['android_client_info']['package_name']==sys.argv[1]))" $pkg)
zip=${2:-$(ls -t UnityCheese/Build/$name-*.symbols*.zip | head -1 || true)}; tmp=$(mktemp -d); trap 'rm -rf "$tmp"' EXIT; echo "$zip -> $pkg ($app)"; unzip -q "$zip" 'arm64-v8a/*' -d "$tmp/lib"; for f in "$tmp"/lib/arm64-v8a/*.so.sym; do mv "$f" "${f%.sym}"; done      # the tool looks for .so
jar=$(ls ~/.gradle/caches/modules-2/files-2.1/com.google.firebase/firebase-crashlytics-buildtools/$V/*/*-$V.jar 2>/dev/null | head -1 || true)
[ -n "$jar" ] || { jar=$tmp/tool.jar; curl -fsSo "$jar" https://dl.google.com/dl/android/maven2/com/google/firebase/firebase-crashlytics-buildtools/$V/firebase-crashlytics-buildtools-$V.jar; }
java=$(ls -d /Applications/Unity/Unity-*/PlaybackEngines/AndroidPlayer/OpenJDK/bin/java /Applications/Unity/Hub/Editor/*/PlaybackEngines/AndroidPlayer/OpenJDK/bin/java 2>/dev/null | tail -1 || true)
cp=$jar:$(find ~/.gradle/caches/modules-2 \( -name 'commons-cli-*.jar' -o -name 'guava-3*jre.jar' -o -name 'gson-2.*.jar' -o -name 'commons-io-2*.jar' -o -name 'commons-logging*.jar' -o -name 'commons-codec*.jar' \) ! -name '*sources*' | tr '\n' ':' || true)
cd "$tmp"; t="$java -cp $cp com.google.firebase.crashlytics.buildtools.CommandLineHelper"
$t -symbolGenerator breakpad -generateNativeSymbols -unstrippedLibrariesDir "$tmp/lib" -symbolFileCacheDir "$tmp/sym"; ls -la "$tmp/sym"
$t -symbolGenerator breakpad -uploadNativeSymbols -symbolFileCacheDir "$tmp/sym" -googleAppId "$app"
