#!/bin/sh
# Baut den Low-Fi-Unity-Build aus einem Welt-Export.
#   tools/build_unity.sh [--test] [EXPORT]
# EXPORT ist ein Export-Ordner oder ein Release-Archiv (.tar.gz) der Welt. Ohne Angabe gilt
# $HUSUM_WELT_EXPORT, sonst das in welt.lock festgelegte Release (wird nach .cache/ geladen
# und über die SHA-256 geprüft).
# Ergebnis: unity/Build/HusumLowFi.app; mit --test zusätzlich Selbsttest mit Bildschirmfotos.
set -e
cd "$(dirname "$0")/.."

TEST=""
if [ "$1" = "--test" ]; then TEST=1; shift; fi
QUELLE="${1:-$HUSUM_WELT_EXPORT}"
if [ -z "$QUELLE" ]; then
  URL=$(sed -n 's/^archiv: //p' welt.lock); SOLL=$(sed -n 's/^sha256: //p' welt.lock)
  mkdir -p .cache; QUELLE=".cache/$(basename "$URL")"
  [ -f "$QUELLE" ] || curl -fsSL -o "$QUELLE" "$URL"
  IST=$(shasum -a 256 "$QUELLE" | cut -d' ' -f1)
  [ "$IST" = "$SOLL" ] || { echo "Prüfsumme von $QUELLE stimmt nicht ($IST)"; exit 1; }
fi
GEN=unity/Assets/Husum/Generiert

rm -rf "$GEN"; mkdir -p "$GEN"
case "$QUELLE" in
  *.tar.gz|*.tgz) tar -xzf "$QUELLE" -C "$GEN" --strip-components=1 ;;
  *) [ -f "$QUELLE/husum_lowfi.json" ] || { echo "Kein Welt-Export unter $QUELLE"; exit 1; }
     cp -R "$QUELLE"/. "$GEN"/ ;;
esac
echo "Welt-Export übernommen aus $QUELLE"
uv run --with pyyaml tools/texturen_einbinden.py "$GEN/husum_lowfi.json"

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

if [ -n "$TEST" ]; then
  AUS="unity/Build/selbsttest"
  rm -rf "$AUS"; mkdir -p "$AUS"
  BIN=$(ls unity/Build/HusumLowFi.app/Contents/MacOS/* | head -1)
  "$BIN" -batchmode -husum-selbsttest "$PWD/$AUS" -logFile "$PWD/$AUS/player.log" || true
  grep "HUSUM-SELBSTTEST" "$AUS/player.log" || true
  cat "$AUS/ergebnis.txt"
  grep -q '^OK' "$AUS/ergebnis.txt"
fi
