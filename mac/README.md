# PptTimer für macOS

Die Mac-Version hat den Funktionsumfang der Windows-Version 1.3.0. Sie ist auf Apple Silicon erprobt, auf Intel-Macs nicht getestet.

## Bauen und starten

Braucht Xcode, aber kein Apple-Entwicklerkonto.

```bash
bash build.sh
```

```bash
open PptTimer.app
```

Gebaut wird für den Prozessor des eigenen Macs. Eine App für Apple Silicon **und** Intel entsteht mit `ARCHS="arm64 x86_64" bash build.sh`; dafür muss Xcode Intel-Bibliotheken mitbringen, was nicht bei jeder Version der Fall ist.

## Unterschiede zu Windows

- Globale Hotkeys: `Ctrl+Option+S` / `R` / `O` / `+` / `−`
- Kompaktansicht: `Cmd+K`
- Zusätzlich steht die Zeit in der Menüleiste, es gibt kein Dock-Symbol.
- Die Präsentation wird an einem bildschirmfüllenden Fenster von PowerPoint oder Keynote erkannt. Ein Editorfenster im Vollbildmodus kann deshalb auch als Präsentation gelten.

Wird die Präsentation nicht erkannt: Menüleiste ⏱ → „Erkennungs-Diagnose kopieren“, innerhalb von 5 Sekunden die Präsentation starten, auf den Signalton warten und den Inhalt der Zwischenablage in ein Issue einfügen.

## Weitergeben

Die App ist nicht notarisiert. Auf anderen Macs blockiert macOS den ersten Start einer heruntergeladenen Kopie. Aufheben im Terminal (Pfad zur App anpassen):

```bash
xattr -cr ~/Downloads/PptTimer.app
```

Die ausführliche Anleitung steht in der [README](../README.md#app-freigeben-einmalig) und als `LIESMICH.txt` im ZIP. Selbst gebaute Apps brauchen den Schritt nicht.
