#!/bin/bash
# Baut PptTimer.app (Apple Silicon und Intel). Braucht Xcode, kein Apple-Entwicklerkonto.
set -euo pipefail
cd "$(dirname "$0")"

APP=PptTimer.app
rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS"

for arch in arm64 x86_64; do
  xcrun swiftc -O -swift-version 5 -target "$arch-apple-macos11.0" PptTimerMac.swift -o "PptTimer-$arch"
done
lipo -create PptTimer-arm64 PptTimer-x86_64 -output "$APP/Contents/MacOS/PptTimer"
rm PptTimer-arm64 PptTimer-x86_64

cat > "$APP/Contents/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleExecutable</key><string>PptTimer</string>
  <key>CFBundleIdentifier</key><string>io.github.ansghof.ppttimer</string>
  <key>CFBundleName</key><string>PptTimer</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>0.1.0</string>
  <key>CFBundleVersion</key><string>1</string>
  <key>LSMinimumSystemVersion</key><string>11.0</string>
  <key>LSUIElement</key><true/>
  <key>NSHighResolutionCapable</key><true/>
  <key>NSHumanReadableCopyright</key><string>Copyright (C) 2026 Ansgar Hoffmann - MIT</string>
</dict>
</plist>
PLIST

# lokale ("ad hoc") Signatur, kostenlos
codesign --force --sign - "$APP"
echo "OK: $(pwd)/$APP"
