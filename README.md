# PptTimer

Kleiner Timer/Countdown für Windows und macOS, der als Overlay über einer PowerPoint-Vollbildpräsentation eingeblendet wird. Die Steuerung läuft in einem separaten Fenster auf dem eigenen Bildschirm.

![Der Timer oben rechts auf einer PowerPoint-Vollbildpräsentation](images/timer_auf_pr%C3%A4si.png)

## Screenshots

| Volle Ansicht | Kompaktansicht |
| :---: | :---: |
| <img src="images/vollansicht.png" alt="Steuerfenster mit allen Einstellungen" width="320"> | <img src="images/kompaktansicht.png" alt="Kompaktansicht mit Zeit und Start/Stop/Reset" width="320"> |

## Download und erster Start

1. `PptTimer.exe` von der [Release-Seite](https://github.com/ansghof/pptTimer/releases) herunterladen.
2. Die Datei doppelklicken. Eine Installation gibt es nicht.
3. Beim ersten Start erscheint meist die folgende Windows-Warnung.

<img src="images/windows_warnung.png" alt="Windows-Warnung: Der Computer wurde durch Windows geschützt" width="360">

### Warum erscheint die Warnung?

Die Meldung kommt von Microsoft Defender SmartScreen. Windows zeigt sie bei Programmen aus dem Internet, die es noch nicht kennt. Bei PptTimer treffen dafür zwei Dinge zusammen:

- **Die EXE ist nicht digital signiert.** Windows kann deshalb nicht prüfen, von wem sie stammt. Ein Code-Signing-Zertifikat kostet laufend Geld, was sich für dieses kleine, kostenlose Projekt nicht lohnt.
- **Die Datei ist neu und wenig verbreitet.** SmartScreen bewertet auch, wie oft eine Datei schon heruntergeladen wurde.

Die Warnung bedeutet nicht, dass etwas Schädliches gefunden wurde, sondern nur, dass Windows das Programm nicht kennt. Lade die EXE trotzdem nur von der oben verlinkten Release-Seite herunter. Wer sichergehen will, kann den Quellcode lesen und [selbst bauen](#bauen).

### So startest du das Programm trotzdem

1. In der Warnung auf **„Weitere Informationen"** klicken.
2. Dann auf **„Trotzdem ausführen"** klicken.

Für diese Datei fragt Windows danach in der Regel nicht mehr. Nach dem Download einer neuen Version kann die Warnung erneut erscheinen.

Alternativ kannst du die Datei schon vor dem ersten Start freigeben: Rechtsklick auf `PptTimer.exe` → **Eigenschaften** → unten **„Zulassen"** anhaken → **OK**. In PowerShell geht das im Ordner der Datei so:

```powershell
Unblock-File .\PptTimer.exe
```

Auf verwalteten Firmenrechnern kann „Trotzdem ausführen" gesperrt sein. Dann hilft nur die IT-Abteilung.

## macOS

1. `PptTimer-macOS.zip` von der [Release-Seite](https://github.com/ansghof/pptTimer/releases) herunterladen und entpacken.
2. `PptTimer.app` in den Ordner **Programme** ziehen (oder liegen lassen, wo sie ist).
3. Einmalig freigeben, siehe unten. Ohne diesen Schritt blockiert macOS den Start und bietet nur den Papierkorb an.

### App freigeben (einmalig)

Die App ist nicht notarisiert (dafür wäre ein kostenpflichtiges Apple-Entwicklerkonto nötig). macOS blockiert deshalb heruntergeladene Kopien. So hebst du die Sperre auf:

1. **Terminal** öffnen (`Cmd+Leertaste`, „Terminal“ tippen, Enter).
2. `xattr -cr ` eintippen oder von hier kopieren, **mit Leerzeichen am Ende**, noch nicht Enter drücken:

   ```bash
   xattr -cr 
   ```
3. `PptTimer.app` aus dem Finder in das Terminalfenster ziehen, dann Enter drücken. Es erscheint keine Meldung.
4. Die App wie gewohnt doppelklicken.

Der Befehl entfernt nur bei dieser App die Markierung „aus dem Internet geladen“. Führe ihn nur für Downloads von der oben verlinkten Release-Seite aus. Nach dem Download einer neuen Version ist er erneut nötig.

**Systemeinstellungen → Datenschutz & Sicherheit → „Dennoch öffnen“** kann ebenfalls funktionieren, tat es in unserem Test aber nicht.

Die Mac-Version ist auf Apple Silicon erprobt (selbst gebaut), auf Intel-Macs nicht getestet. Bauen, Tastenkürzel und Unterschiede zu Windows: [mac/README.md](mac/README.md).

## Funktionen

- Countdown (danach `−mm:ss`) oder Timer (ab dem Ziel `+mm:ss`)
- Dauer **oder** Zielzeit (Uhrzeit) einstellbar
- Overlay: weiße Schrift mit schwarzem Rand, sonst komplett durchsichtig und klick-durchlässig, immer im Vordergrund
- Position (6 Stellen), Schriftgröße, Deckkraft, beliebiger Bildschirm
- Warnfarben (gelb/rot ab einstellbarer Restzeit, wahlweise in Minuten oder in Prozent der Gesamtzeit)
- Start / Stop / Reset, globale Hotkeys (`Strg+Alt+S` / `R` / `O` / `Bild↑` / `Bild↓`), abschaltbar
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

- Version 1.3.2
- Autor: Ansgar Hoffmann
- Lizenz: [MIT](LICENSE). Version und Autor stehen auch in den Datei-Eigenschaften der EXE (Details) und in der Titelleiste.

## Hinweise

- Einstellungen: `%APPDATA%\PptTimer\settings.txt`
- Zur Windows-Warnung beim ersten Start siehe [Download und erster Start](#download-und-erster-start).
