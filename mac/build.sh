#!/bin/bash
# Baut PptTimer.app fuer den Prozessor dieses Macs. Braucht Xcode, kein Apple-Entwicklerkonto.
# Universell (Apple Silicon und Intel): ARCHS="arm64 x86_64" bash build.sh
set -euo pipefail
cd "$(dirname "$0")"

VERSION=1.2.0
APP=PptTimer.app
rm -rf "$APP" build
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources" build/icon.iconset

if [ -z "${ARCHS:-}" ]; then
  if [ "$(sysctl -n hw.optional.arm64 2>/dev/null)" = "1" ]; then ARCHS=arm64; else ARCHS=x86_64; fi
fi
echo "Baue fuer: $ARCHS"

for arch in $ARCHS; do
  xcrun swiftc -O -swift-version 5 -target "$arch-apple-macos11.0" *.swift -o "build/PptTimer-$arch"
done
lipo -create build/PptTimer-* -output "$APP/Contents/MacOS/PptTimer"

# App-Icon
for size in 16 32 128 256 512; do
  sips -z $size $size icon.png --out "build/icon.iconset/icon_${size}x${size}.png" >/dev/null
  sips -z $((size * 2)) $((size * 2)) icon.png --out "build/icon.iconset/icon_${size}x${size}@2x.png" >/dev/null
done
iconutil -c icns build/icon.iconset -o "$APP/Contents/Resources/PptTimer.icns"

cat > "$APP/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleExecutable</key><string>PptTimer</string>
  <key>CFBundleIdentifier</key><string>io.github.ansghof.ppttimer</string>
  <key>CFBundleName</key><string>PptTimer</string>
  <key>CFBundleIconFile</key><string>PptTimer</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>$VERSION</string>
  <key>CFBundleVersion</key><string>$VERSION</string>
  <key>LSMinimumSystemVersion</key><string>11.0</string>
  <key>LSUIElement</key><true/>
  <key>NSHighResolutionCapable</key><true/>
  <key>NSHumanReadableCopyright</key><string>Copyright (C) 2026 Ansgar Hoffmann - MIT</string>
</dict>
</plist>
PLIST

rm -rf build
# lokale ("ad hoc") Signatur, kostenlos
codesign --force --sign - "$APP"
echo "OK: $(pwd)/$APP"
