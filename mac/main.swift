// PptTimer fuer macOS 1.3.2 - Copyright (C) 2026 Ansgar Hoffmann - Lizenz: MIT (siehe ../LICENSE)
import AppKit

let app = NSApplication.shared
let delegate = AppDelegate()
app.delegate = delegate
app.setActivationPolicy(.accessory)     // noetig, damit das Overlay ueber Vollbild-Apps liegen kann
app.run()
