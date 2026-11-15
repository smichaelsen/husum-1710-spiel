#!/bin/sh
# Baut den Low-Fi-Unity-Build reproduzierbar aus den Feature-Dateien.
#   tools/build_unity.sh            → unity/Build/HusumLowFi.app
#   tools/build_unity.sh --test     → zusätzlich Selbsttest mit Bildschirmfotos
set -e
cd "$(dirname "$0")/.."

uv run tools/validate.py
uv run blender/build.py
uv run tools/export_unity.py

VERSION=$(sed -n 's/^m_EditorVersion: //p' unity/ProjectSettings/ProjectVersion.txt)
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/$VERSION/Unity.app/Contents/MacOS/Unity}"
mkdir -p unity/Logs
echo "Unity $VERSION: Szene erzeugen und bauen …"
if ! "$UNITY" -batchmode -quit -projectPath unity \
     -executeMethod Husum.HusumAufbau.BauenMac -logFile unity/Logs/husum_build.log; then
  grep -E "error CS|HUSUM-BUILD|Error" unity/Logs/husum_build.log | head -40
  echo "Build fehlgeschlagen, siehe unity/Logs/husum_build.log"
  exit 1
fi
grep "HUSUM-BUILD" unity/Logs/husum_build.log

if [ "$1" = "--test" ]; then
  AUS="unity/Build/selbsttest"
  rm -rf "$AUS"; mkdir -p "$AUS"
  BIN=$(ls unity/Build/HusumLowFi.app/Contents/MacOS/* | head -1)
  "$BIN" -batchmode -husum-selbsttest "$PWD/$AUS" -logFile "$PWD/$AUS/player.log" || true
  grep "HUSUM-SELBSTTEST" "$AUS/player.log" || true
  cat "$AUS/ergebnis.txt"
  grep -q '^OK' "$AUS/ergebnis.txt"
fi
