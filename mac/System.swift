// PptTimer fuer macOS 1.3.0 - Copyright (C) 2026 Ansgar Hoffmann - Lizenz: MIT (siehe ../LICENSE)
import AppKit
import Carbon.HIToolbox

extension NSScreen {
    var displayID: Int {
        (deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber)?.intValue ?? 0
    }
}

// Globale Tastenkuerzel Ctrl+Option+... (brauchen keine Berechtigung)
final class HotKeys {
    var action: ((Int) -> Void)?
    private var refs: [EventHotKeyRef] = []
    private var handler: EventHandlerRef?

    // Aktion -> Tastencodes (US- und deutsche Belegung fuer + und -)
    private let keys: [(Int, [Int])] = [(1, [1]), (2, [15]), (3, [31]), (4, [24, 30]), (5, [27, 44])]

    init() {
        var spec = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed))
        InstallEventHandler(GetApplicationEventTarget(), { _, event, userData -> OSStatus in
            var id = EventHotKeyID()
            GetEventParameter(event, EventParamName(kEventParamDirectObject), EventParamType(typeEventHotKeyID),
                              nil, MemoryLayout<EventHotKeyID>.size, nil, &id)
            let me = Unmanaged<HotKeys>.fromOpaque(userData!).takeUnretainedValue()
            me.action?(Int(id.id))
            return noErr
        }, 1, &spec, Unmanaged.passUnretained(self).toOpaque(), &handler)
    }

    func set(enabled: Bool) {
        for ref in refs { UnregisterEventHotKey(ref) }
        refs.removeAll()
        if !enabled { return }
        for (id, codes) in keys {
            for code in codes {
                var ref: EventHotKeyRef?
                let hotKeyID = EventHotKeyID(signature: 0x50505454, id: UInt32(id))
                RegisterEventHotKey(UInt32(code), UInt32(controlKey | optionKey), hotKeyID,
                                    GetApplicationEventTarget(), 0, &ref)
                if let r = ref { refs.append(r) }
            }
        }
    }
}

// Erkennt eine Vollbild-Praesentation von PowerPoint oder Keynote an ihren Fenstern.
// Fensterposition und Programmname sind ohne Berechtigung lesbar, der Fenstertitel nicht.
enum Presentation {
    static let apps = ["Microsoft PowerPoint", "Keynote"]

    private static func windows() -> [(owner: String, layer: Int, bounds: CGRect)] {
        guard let list = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements],
                                                    kCGNullWindowID) as? [[String: Any]] else { return [] }
        return list.compactMap { info -> (owner: String, layer: Int, bounds: CGRect)? in
            guard let owner = info[kCGWindowOwnerName as String] as? String, apps.contains(owner),
                  let dict = info[kCGWindowBounds as String] as? NSDictionary,
                  let bounds = CGRect(dictionaryRepresentation: dict as CFDictionary) else { return nil }
            let layer = info[kCGWindowLayer as String] as? Int ?? 0
            return (owner, layer, bounds)
        }
    }

    // Bildschirmrechteck im Koordinatensystem der Fensterliste (Ursprung oben links)
    private static func cgFrame(_ screen: NSScreen) -> CGRect {
        let primaryHeight = NSScreen.screens.first?.frame.height ?? 0
        let f = screen.frame
        return CGRect(x: f.minX, y: primaryHeight - f.maxY, width: f.width, height: f.height)
    }

    private static func covers(_ window: CGRect, _ screen: NSScreen) -> Bool {
        let frame = cgFrame(screen)
        var notch: CGFloat = 0
        if #available(macOS 12.0, *) { notch = screen.safeAreaInsets.top }
        return abs(window.minX - frame.minX) < 2 && abs(window.width - frame.width) < 2
            && abs(window.maxY - frame.maxY) < 2 && window.height >= frame.height - notch - 2
    }

    // Bildschirm, auf dem die Praesentation laeuft, oder nil
    static func screen() -> NSScreen? {
        var found: [(screen: NSScreen, layer: Int)] = []
        for w in windows() {
            for s in NSScreen.screens where covers(w.bounds, s) { found.append((s, w.layer)) }
        }
        // bevorzugt: Fenster oberhalb der normalen Ebene, dann ein externer Bildschirm
        if let raised = found.first(where: { $0.layer > 0 }) { return raised.screen }
        if let external = found.first(where: { $0.screen != NSScreen.screens.first }) { return external.screen }
        return found.first?.screen
    }

    // Fuer die Fehlersuche: was sieht die Erkennung gerade?
    static func report() -> String {
        var lines = NSScreen.screens.map { "Bildschirm \($0.localizedName): \(cgFrame($0))" }
        lines += windows().map { "\($0.owner) Ebene \($0.layer): \($0.bounds)" }
        lines.append("erkannt: \(screen()?.localizedName ?? "nein")")
        return lines.joined(separator: "\n")
    }
}
