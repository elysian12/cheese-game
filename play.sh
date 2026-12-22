#!/bin/bash
# Compile, build the level if needed, and play. Usage: ./play.sh [--rebuild-level] [--editor]
set -euo pipefail
cd "$(dirname "$0")"
UE="${UE_ROOT:-/Users/Shared/Epic Games/UE_5.9}"
PROJ="$PWD/Cheese.uproject"
BIN="$UE/Engine/Binaries/Mac"
[ -d "$UE/Engine" ] || { echo "Unreal Engine 5.9 not found at: $UE"; echo "Install it, or set UE_ROOT to its folder."; exit 1; }

"$UE/Engine/Build/BatchFiles/Mac/Build.sh" CheeseEditor Mac Development -project="$PROJ" -waitmutex

if [ ! -f Saved/level_ok ] || [[ " $* " == *" --rebuild-level "* ]]; then
	rm -f Saved/level_ok
	"$BIN/UnrealEditor.app/Contents/MacOS/UnrealEditor" "$PROJ" -ExecutePythonScript="$PWD/Tools/build_level.py" -unattended -nosplash || true
	[ -f Saved/level_ok ] || { echo "Level build failed. Errors:"; grep -E "LogPython: Error|Fatal" Saved/Logs/Cheese.log | tail -20; exit 1; }
fi

ARGS=(-game -windowed -ResX=1600 -ResY=900)
[[ " $* " == *" --editor "* ]] && ARGS=()
"$BIN/UnrealEditor.app/Contents/MacOS/UnrealEditor" "$PROJ" ${ARGS[@]+"${ARGS[@]}"}
