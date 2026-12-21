#!/bin/sh
set -eu

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
BUILD="$ROOT/build"
CLASSES="$BUILD/mac-classes"
JAR="$BUILD/SoundBridgeReceiver.jar"
RUNTIME="$ROOT/packaging/macos/SoundBridge Receiver.app/Contents/Resources/runtime-macos-arm64.tar.gz"

if ! command -v javac >/dev/null 2>&1 || ! command -v jar >/dev/null 2>&1; then
    echo "JDK 21 is required (javac and jar were not found)." >&2
    exit 1
fi

/bin/mkdir -p "$CLASSES"
javac -encoding UTF-8 -d "$CLASSES" "$ROOT"/src/MacReceiver/src/*.java
/bin/cp "$ROOT/assets/logo-32.png" "$CLASSES/soundbridge-tray.png"
jar --create --file "$JAR" --main-class SoundBridgeReceiver -C "$CLASSES" .

python3 "$ROOT/scripts/fetch_temurin_jre.py" --output "$RUNTIME"
python3 "$ROOT/scripts/package_macos.py" --jar "$JAR" --runtime "$RUNTIME"
