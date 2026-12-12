# PptTimer

Kleiner Timer/Countdown für Windows, der als Overlay über einer PowerPoint-Vollbildpräsentation eingeblendet wird. Die Steuerung läuft in einem separaten Fenster auf dem eigenen Bildschirm.

## Funktionen

- Countdown (danach `−mm:ss`) oder Timer (ab dem Ziel `+mm:ss`)
- Dauer **oder** Zielzeit (Uhrzeit) einstellbar
- Overlay: weiße Schrift mit schwarzem Rand, sonst komplett durchsichtig und klick-durchlässig, immer im Vordergrund
- Position (6 Stellen), Schriftgröße, Deckkraft, beliebiger Bildschirm
- Warnfarben (gelb/rot ab einstellbarer Restzeit)
- Start / Stop / Reset, globale Hotkeys (`Strg+Alt+S` / `R` / `O` / `+` / `-`), abschaltbar
- Start mit PowerPoint: Timer startet, sobald eine Präsentation beginnt (Vollbild und Fenstermodus, mehrsprachig); beim Beenden läuft er weiter
- Overlay folgt dem Monitor der Präsentation
- Robust gegen Standby, Monitorwechsel und Sperren
- Kompaktansicht (`Strg+M`): nur Zeit und Start/Stop/Reset

## Bauen

Kein SDK nötig, nur Windows 10/11 (nutzt den eingebauten .NET-Framework-Compiler):

```powershell
.\build.ps1
```

Ergebnis ist eine einzelne `PptTimer.exe` ohne weitere Dateien. Das Icon wird bei Bedarf mit `make-icon.ps1` erzeugt.

## Version, Autor, Lizenz

- Version 1.1.1
- Autor: Ansgar Hoffmann
- Lizenz: [MIT](LICENSE). Version und Autor stehen auch in den Datei-Eigenschaften der EXE (Details) und in der Titelleiste.

## Hinweise

- Einstellungen: `%APPDATA%\PptTimer\settings.txt`
- Die EXE ist nicht signiert, daher kann SmartScreen beim ersten Start warnen.
