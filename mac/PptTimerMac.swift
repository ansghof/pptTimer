// PptTimer fuer macOS (Prototyp) - Copyright (C) 2026 Ansgar Hoffmann - Lizenz: MIT (siehe ../LICENSE)
// Prueft, ob ein durchsichtiges, klick-durchlaessiges Overlay ueber einer Vollbildpraesentation liegt.
import AppKit

// Zeit mit schwarzem Rand, sonst durchsichtig
final class OutlineView: NSView {
    var text = "10:00" { didSet { needsDisplay = true } }
    var color = NSColor.white { didSet { needsDisplay = true } }
    var alignment = NSTextAlignment.right { didSet { needsDisplay = true } }
    static let fontSize: CGFloat = 72
    static var font: NSFont { NSFont.monospacedDigitSystemFont(ofSize: fontSize, weight: .bold) }
    static var padding: CGFloat { fontSize * 0.15 }

    override func draw(_ dirtyRect: NSRect) {
        let style = NSMutableParagraphStyle()
        style.alignment = alignment
        let base: [NSAttributedString.Key: Any] = [.font: OutlineView.font, .paragraphStyle: style]

        var outline = base
        outline[.strokeColor] = NSColor.black
        outline[.strokeWidth] = 18.0          // Prozent der Schriftgroesse
        var fill = base
        fill[.foregroundColor] = color

        let string = text as NSString
        let height = string.size(withAttributes: base).height
        let rect = NSRect(x: OutlineView.padding, y: (bounds.height - height) / 2,
                          width: bounds.width - 2 * OutlineView.padding, height: height)
        string.draw(in: rect, withAttributes: outline)   // erst der Rand
        string.draw(in: rect, withAttributes: fill)      // dann die Fuellung darueber
    }
}

final class AppDelegate: NSObject, NSApplicationDelegate {
    private var panel: NSPanel!
    private let view = OutlineView()
    private var statusItem: NSStatusItem!
    private var timer: Timer?

    private let total: TimeInterval = 10 * 60
    private var accumulated: TimeInterval = 0
    private var startedAt: Date? = Date()          // laeuft sofort

    private var screenIndex = max(0, NSScreen.screens.count - 1)
    private var position = 1                       // 0 oben links, 1 oben rechts, 2 unten links, 3 unten rechts
    private let positionNames = ["Oben links", "Oben rechts", "Unten links", "Unten rechts"]

    func applicationDidFinishLaunching(_ notification: Notification) {
        panel = NSPanel(contentRect: .zero, styleMask: [.borderless, .nonactivatingPanel],
                        backing: .buffered, defer: false)
        panel.isOpaque = false
        panel.backgroundColor = .clear
        panel.hasShadow = false
        panel.ignoresMouseEvents = true            // Klicks gehen an die Praesentation
        panel.hidesOnDeactivate = false            // bleibt sichtbar, wenn PowerPoint aktiv ist
        panel.level = .screenSaver                 // ueber der Bildschirmpraesentation
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary]
        panel.contentView = view

        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        buildMenu()
        place()
        tick()
        panel.orderFrontRegardless()

        let t = Timer(timeInterval: 0.2, repeats: true) { [weak self] _ in self?.tick() }
        RunLoop.main.add(t, forMode: .common)      // laeuft auch bei offenem Menue
        timer = t

        NotificationCenter.default.addObserver(self, selector: #selector(screensChanged),
            name: NSApplication.didChangeScreenParametersNotification, object: nil)
    }

    private func tick() {
        let elapsed = accumulated + (startedAt.map { Date().timeIntervalSince($0) } ?? 0)
        let remaining = total - elapsed
        let seconds = Int(remaining >= 0 ? remaining.rounded(.up) : (-remaining).rounded(.down))
        let time = String(format: "%02d:%02d", seconds / 60, seconds % 60)
        view.text = remaining >= 0 ? time : "-" + time
        view.color = remaining >= 0 ? .white : .systemRed
        statusItem.button?.title = "⏱ " + view.text
        panel.orderFrontRegardless()
    }

    private func place() {
        let screens = NSScreen.screens
        guard !screens.isEmpty else { return }
        screenIndex = min(screenIndex, screens.count - 1)
        let frame = screens[screenIndex].frame

        let sample = ("-88:88" as NSString).size(withAttributes: [.font: OutlineView.font])
        let width = ceil(sample.width) + 2 * OutlineView.padding
        let height = ceil(sample.height) + OutlineView.padding
        let margin: CGFloat = 24
        let left = position == 0 || position == 2
        let top = position == 0 || position == 1
        let x = left ? frame.minX + margin : frame.maxX - width - margin
        let y = top ? frame.maxY - height - margin : frame.minY + margin   // Ursprung ist unten links

        view.alignment = left ? .left : .right
        panel.setFrame(NSRect(x: x, y: y, width: width, height: height), display: true)
    }

    private func item(_ title: String, _ action: Selector, key: String = "") -> NSMenuItem {
        let menuItem = NSMenuItem(title: title, action: action, keyEquivalent: key)
        menuItem.target = self
        return menuItem
    }

    private func buildMenu() {
        let menu = NSMenu()
        menu.addItem(item("Start / Pause", #selector(toggle)))
        menu.addItem(item("Reset", #selector(reset)))
        menu.addItem(.separator())
        for (i, screen) in NSScreen.screens.enumerated() {
            let entry = item("Bildschirm \(i + 1): \(screen.localizedName)", #selector(selectScreen(_:)))
            entry.tag = i
            entry.state = i == screenIndex ? .on : .off
            menu.addItem(entry)
        }
        menu.addItem(.separator())
        for (i, name) in positionNames.enumerated() {
            let entry = item(name, #selector(selectPosition(_:)))
            entry.tag = i
            entry.state = i == position ? .on : .off
            menu.addItem(entry)
        }
        menu.addItem(.separator())
        menu.addItem(item("Beenden", #selector(quit), key: "q"))
        statusItem.menu = menu
    }

    @objc private func toggle() {
        if let start = startedAt {
            accumulated += Date().timeIntervalSince(start)
            startedAt = nil
        } else {
            startedAt = Date()
        }
        tick()
    }

    @objc private func reset() {
        accumulated = 0
        startedAt = nil
        tick()
    }

    @objc private func selectScreen(_ sender: NSMenuItem) {
        screenIndex = sender.tag
        place()
        buildMenu()
    }

    @objc private func selectPosition(_ sender: NSMenuItem) {
        position = sender.tag
        place()
        buildMenu()
    }

    @objc private func screensChanged() {
        place()
        buildMenu()
    }

    @objc private func quit() {
        NSApp.terminate(nil)
    }
}

let app = NSApplication.shared
let delegate = AppDelegate()
app.delegate = delegate
app.setActivationPolicy(.accessory)     // kein Dock-Symbol; noetig, um ueber Vollbild-Apps zu liegen
app.run()
