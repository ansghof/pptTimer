// PptTimer fuer macOS 1.3.1 - Copyright (C) 2026 Ansgar Hoffmann - Lizenz: MIT (siehe ../LICENSE)
import AppKit
import SwiftUI

final class AppDelegate: NSObject, NSApplicationDelegate, NSWindowDelegate {
    private let model = Model()
    private var overlay: Overlay!
    private let hotKeys = HotKeys()
    private var window: NSWindow!
    private var hosting: NSHostingView<ContentView>!
    private var statusItem: NSStatusItem!
    private var presentationScreen: NSScreen?
    private var presenting = false

    func applicationDidFinishLaunching(_ notification: Notification) {
        overlay = Overlay()
        buildMainMenu()
        buildStatusItem()

        hosting = NSHostingView(rootView: ContentView(model: model))
        window = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 400, height: 600),
                          styleMask: [.titled, .closable, .miniaturizable], backing: .buffered, defer: false)
        window.title = "PowerPoint-Timer 1.3.1"
        window.appearance = NSAppearance(named: .darkAqua)
        window.contentView = hosting
        window.isReleasedWhenClosed = false
        window.delegate = self
        window.level = model.s.onTop ? .floating : .normal
        window.setContentSize(hosting.fittingSize)
        window.center()
        showWindow()

        model.onDisplay = { [weak self] in self?.refresh() }
        model.onSettings = { [weak self] old in self?.settingsChanged(old) }
        hotKeys.action = { [weak self] id in self?.hotKey(id) }
        hotKeys.set(enabled: model.s.hotkeys)

        model.tick()
        refresh()
        every(0.1) { [weak self] in self?.model.tick() }
        every(0.5) { [weak self] in self?.pollPresentation() }

        NotificationCenter.default.addObserver(self, selector: #selector(heal),
            name: NSApplication.didChangeScreenParametersNotification, object: nil)
        NSWorkspace.shared.notificationCenter.addObserver(self, selector: #selector(heal),
            name: NSWorkspace.didWakeNotification, object: nil)
    }

    private func every(_ seconds: TimeInterval, _ block: @escaping () -> Void) {
        let timer = Timer(timeInterval: seconds, repeats: true) { _ in block() }
        RunLoop.main.add(timer, forMode: .common)      // laeuft auch bei offenem Menue
    }

    // ---------- Overlay ----------
    private var overlayScreen: NSScreen? {
        if let p = presentationScreen, model.s.follow { return p }
        let screens = NSScreen.screens
        if let chosen = screens.first(where: { $0.displayID == model.s.screenID }) { return chosen }
        return screens.count > 1 ? screens[1] : screens.first     // automatisch: externer Bildschirm
    }

    private func refresh() {
        statusItem.button?.title = "⏱ " + model.display.text
        if let screen = overlayScreen { overlay.update(display: model.display, settings: model.s, screen: screen) }
    }

    private func settingsChanged(_ old: Settings) {
        if old.hotkeys != model.s.hotkeys { hotKeys.set(enabled: model.s.hotkeys) }
        window.level = model.s.onTop ? .floating : .normal
        refresh()
        DispatchQueue.main.async { [weak self] in self?.fitWindow() }
    }

    // Fenstergroesse an den Inhalt anpassen (Kompaktansicht) und im sichtbaren Bereich halten
    private func fitWindow() {
        hosting.layoutSubtreeIfNeeded()
        let content = NSRect(origin: .zero, size: hosting.fittingSize)
        var frame = window.frameRect(forContentRect: content)
        frame.origin = NSPoint(x: window.frame.minX, y: window.frame.maxY - frame.height)
        if let visible = window.screen?.visibleFrame {
            frame.origin.x = max(visible.minX, min(frame.origin.x, visible.maxX - frame.width))
            frame.origin.y = max(visible.minY, min(frame.origin.y, visible.maxY - frame.height))
        }
        if frame != window.frame { window.setFrame(frame, display: true) }
    }

    // ---------- Praesentation ----------
    private func pollPresentation() {
        let screen = Presentation.screen()
        let active = screen != nil
        let moved = screen?.displayID != presentationScreen?.displayID
        presentationScreen = screen
        if active != presenting {
            presenting = active
            model.presenting = active
            // nur starten; beim Beenden der Praesentation laeuft der Timer weiter
            if active && model.s.autoStart { model.start() }
        }
        model.tick()
        if moved { refresh() }
    }

    @objc private func heal() {
        hotKeys.set(enabled: model.s.hotkeys)
        model.objectWillChange.send()       // Bildschirmliste neu aufbauen
        model.tick()
        refresh()
    }

    // ---------- Bedienung ----------
    private func hotKey(_ id: Int) {
        switch id {
        case 1: model.toggle()
        case 2: model.reset()
        case 3: model.s.showOverlay.toggle()
        case 4: model.adjust(minutes: 1)
        case 5: model.adjust(minutes: -1)
        default: break
        }
    }

    private func item(_ title: String, _ action: Selector, _ key: String = "") -> NSMenuItem {
        let menuItem = NSMenuItem(title: title, action: action, keyEquivalent: key)
        menuItem.target = self
        return menuItem
    }

    private func buildStatusItem() {
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        let menu = NSMenu()
        menu.addItem(item("Start / Stop", #selector(menuToggle)))
        menu.addItem(item("Reset", #selector(menuReset)))
        menu.addItem(item("Timer ein-/ausblenden", #selector(menuOverlay)))
        menu.addItem(.separator())
        menu.addItem(item("Fenster zeigen", #selector(showWindow)))
        menu.addItem(item("Erkennungs-Diagnose kopieren", #selector(copyReport)))
        menu.addItem(.separator())
        menu.addItem(item("Beenden", #selector(quit)))
        statusItem.menu = menu
    }

    // Unsichtbares Hauptmenue, damit Cmd+Q, Cmd+C, Cmd+V und Cmd+A funktionieren
    private func buildMainMenu() {
        let main = NSMenu()
        let appEntry = NSMenuItem()
        let appMenu = NSMenu()
        appMenu.addItem(NSMenuItem(title: "Beenden", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q"))
        appEntry.submenu = appMenu
        main.addItem(appEntry)

        let editEntry = NSMenuItem()
        let edit = NSMenu(title: "Bearbeiten")
        edit.addItem(NSMenuItem(title: "Ausschneiden", action: #selector(NSText.cut(_:)), keyEquivalent: "x"))
        edit.addItem(NSMenuItem(title: "Kopieren", action: #selector(NSText.copy(_:)), keyEquivalent: "c"))
        edit.addItem(NSMenuItem(title: "Einsetzen", action: #selector(NSText.paste(_:)), keyEquivalent: "v"))
        edit.addItem(NSMenuItem(title: "Alles auswählen", action: #selector(NSText.selectAll(_:)), keyEquivalent: "a"))
        editEntry.submenu = edit
        main.addItem(editEntry)
        NSApp.mainMenu = main
    }

    @objc private func menuToggle() { model.toggle() }
    @objc private func menuReset() { model.reset() }
    @objc private func menuOverlay() { model.s.showOverlay.toggle() }

    @objc private func showWindow() {
        window.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps: true)
    }

    @objc private func copyReport() {
        // 5 Sekunden Zeit, um die Praesentation zu starten
        DispatchQueue.main.asyncAfter(deadline: .now() + 5) {
            NSPasteboard.general.clearContents()
            NSPasteboard.general.setString(Presentation.report(), forType: .string)
            NSSound.beep()
        }
    }

    @objc private func quit() { NSApp.terminate(nil) }

    func windowWillClose(_ notification: Notification) { NSApp.terminate(nil) }
}
