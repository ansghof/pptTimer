PptTimer für macOS - bitte vor dem ersten Start lesen
=====================================================

macOS blockiert die App beim ersten Start und bietet nur den Papierkorb an.
Das liegt daran, dass sie nicht von Apple notarisiert ist. So gibst du sie
einmalig frei:

1. Öffne das Programm "Terminal"
   (Cmd+Leertaste drücken, "Terminal" tippen, Enter).

2. Kopiere die folgende Zeile ins Terminal. Am Ende steht ein Leerzeichen.
   Drücke noch NICHT Enter.

xattr -cr 

3. Ziehe PptTimer.app mit der Maus in das Terminalfenster.

4. Drücke Enter. Es erscheint keine Meldung, das ist richtig.

5. Starte PptTimer.app mit einem Doppelklick.
   Die Zeit erscheint oben in der Menüleiste.

Der Befehl gilt nur für diese App. Verwende ihn nur, wenn du die Datei von
https://github.com/ansghof/pptTimer/releases heruntergeladen hast.

---

English: macOS blocks this app because it is not notarized. Open Terminal,
type "xattr -cr " (with a trailing space), drag PptTimer.app into the window
and press Enter. Then open the app. Only do this for downloads from the
release page above.