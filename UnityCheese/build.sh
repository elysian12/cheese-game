#!/bin/bash
# Build the level and Mac app. Usage: ./build.sh [--test]   (--test lets a bot ride the whole course)
set -euo pipefail
cd "$(dirname "$0")"
UNITY="${UNITY:-/Applications/Unity/Unity-6000.6.7f1/Unity.app/Contents/MacOS/Unity}"
mkdir -p Build
python3 ../Tools/level.py --json > Assets/Art/level.json
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod Builder.BuildApp -logFile Build/build.log || {
	grep -E "error CS|Exception|No valid Unity" Build/build.log | sort -u | head -20; echo "Build failed, see Build/build.log"; exit 1; }
echo "Built $PWD/Build/CheeseRider.app"
if [ "${1:-}" = "--test" ]; then
	(cd Build && rm -f autotest_*.png && "$(ls "$PWD"/CheeseRider.app/Contents/MacOS/* | head -1)" -autotest -logFile test.log >/dev/null) && s=0 || s=$?
	grep AUTOTEST Build/test.log; exit $s
fi
