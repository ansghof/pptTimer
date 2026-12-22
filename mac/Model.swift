// PptTimer fuer macOS 1.3.2 - Copyright (C) 2026 Ansgar Hoffmann - Lizenz: MIT (siehe ../LICENSE)
import AppKit
import Combine

struct Settings: Codable, Equatable {
    var mode = 0            // 0 Countdown, 1 Timer
    var kind = 0            // 0 Dauer, 1 Zielzeit (Uhrzeit)
    var minutes = 10
    var seconds = 0
    var hour = 12
    var minute = 0
    var second = 0
    var unit = 0            // Warnschwellen: 0 Minuten, 1 Prozent
    var warnMin = 5
    var critMin = 1
    var warnPct = 20
    var critPct = 5
    var position = 2        // 0 oben links, 1 oben Mitte, 2 oben rechts, 3 unten links, 4 unten Mitte, 5 unten rechts
    var fontSize = 56.0
    var opacity = 100.0
    var screenID = 0        // 0 = automatisch
    var showOverlay = true
    var onTop = false
    var autoStart = true
    var follow = true
    var hotkeys = true
    var compact = false
}

// Fehlende Werte (z. B. eine neue Einstellung nach einem Update) behalten ihren Standard,
// statt dass alle gespeicherten Einstellungen verworfen werden. In einer Extension, damit Settings() bleibt.
extension Settings {
    init(from decoder: Decoder) throws {
        self.init()
        let c = try decoder.container(keyedBy: CodingKeys.self)
        func read<T: Decodable>(_ key: CodingKeys, _ value: inout T) {
            if let saved = try? c.decodeIfPresent(T.self, forKey: key) { value = saved }
        }
        read(.mode, &mode)
        read(.kind, &kind)
        read(.minutes, &minutes)
        read(.seconds, &seconds)
        read(.hour, &hour)
        read(.minute, &minute)
        read(.second, &second)
        read(.unit, &unit)
        read(.warnMin, &warnMin)
        read(.critMin, &critMin)
        read(.warnPct, &warnPct)
        read(.critPct, &critPct)
        read(.position, &position)
        read(.fontSize, &fontSize)
        read(.opacity, &opacity)
        read(.screenID, &screenID)
        read(.showOverlay, &showOverlay)
        read(.onTop, &onTop)
        read(.autoStart, &autoStart)
        read(.follow, &follow)
        read(.hotkeys, &hotkeys)
        read(.compact, &compact)
    }
}

enum TimerColor { case normal, amber, red, darkRed }

struct Display: Equatable {
    var text = "00:00"
    var color = TimerColor.normal
    var running = false
    var status = "BEREIT"
    var goal = ""
    var progress: Double? = nil
    var presenting = false
}

final class Model: ObservableObject {
    private static let key = "settings"

    @Published var s: Settings {
        didSet {
            if s == oldValue { return }
            save()
            if s.mode != oldValue.mode || s.kind != oldValue.kind { reset() }
            tick()
            onSettings?(oldValue)
        }
    }
    @Published private(set) var display = Display()

    var onSettings: ((Settings) -> Void)?
    var onDisplay: (() -> Void)?

    // Zeitmessung ueber die Systemuhr: laeuft auch durch den Ruhezustand korrekt weiter
    private var accumulated: TimeInterval = 0
    private var startedAt: Date? = nil
    private var startWall = Date()
    private var hasRun = false
    var presenting = false

    init() {
        if let data = UserDefaults.standard.data(forKey: Model.key),
           let saved = try? JSONDecoder().decode(Settings.self, from: data) {
            s = saved
        } else {
            var fresh = Settings()
            fresh.hour = (Calendar.current.component(.hour, from: Date()) + 1) % 24
            s = fresh
        }
        autoRunIfClock()
    }

    private func save() {
        if let data = try? JSONEncoder().encode(s) { UserDefaults.standard.set(data, forKey: Model.key) }
    }

    var isCountdown: Bool { s.mode == 0 }
    var isDuration: Bool { s.kind == 0 }
    var isRunning: Bool { startedAt != nil }
    var elapsed: TimeInterval { accumulated + max(0, startedAt.map { Date().timeIntervalSince($0) } ?? 0) }
    var startTitle: String { hasRun && !isRunning && isDuration ? "Weiter" : "Start" }

    func start() {
        if isRunning || !isDuration { return }
        if !hasRun { startWall = Date() }
        startedAt = Date()
        hasRun = true
        tick()
    }

    func stop() {
        if !isRunning || !isDuration { return }     // bei Zielzeit laeuft der Timer immer
        accumulated = elapsed
        startedAt = nil
        tick()
    }

    func toggle() { if isRunning { stop() } else { start() } }

    func reset() {
        accumulated = 0
        startedAt = nil
        hasRun = false
        autoRunIfClock()
        tick()
    }

    private func autoRunIfClock() {
        if isDuration { return }
        accumulated = 0
        startWall = Date()
        startedAt = startWall
        hasRun = true
    }

    func adjust(minutes delta: Int) {
        var n = s
        if isDuration {
            let total = max(0, n.minutes * 60 + n.seconds + delta * 60)
            n.minutes = min(999, total / 60)
            n.seconds = total % 60
        } else {
            let total = ((n.hour * 60 + n.minute + delta) % 1440 + 1440) % 1440
            n.hour = total / 60
            n.minute = total % 60
        }
        s = n
    }

    // Laenge vom Start bis zum Ziel in Sekunden
    private var goal: TimeInterval {
        if isDuration { return TimeInterval(s.minutes * 60 + s.seconds) }
        let from = hasRun ? startWall : Date()
        var target = Calendar.current.startOfDay(for: from)
            .addingTimeInterval(TimeInterval(s.hour * 3600 + s.minute * 60 + s.second))
        if target < from.addingTimeInterval(-12 * 3600) { target = target.addingTimeInterval(86400) }
        return target.timeIntervalSince(from)
    }

    private static func format(_ value: TimeInterval, up: Bool) -> String {
        let t = Int(up ? value.rounded(.up) : value.rounded(.down))
        if t >= 3600 { return String(format: "%d:%02d:%02d", t / 3600, (t / 60) % 60, t % 60) }
        return String(format: "%02d:%02d", t / 60, t % 60)
    }

    func tick() {
        let el = elapsed
        let g = goal
        var d = Display()
        var over = false

        if isCountdown {
            let remaining = g - el
            if remaining >= 0 {
                d.text = Model.format(remaining, up: true)
                let total = max(0, g)
                let warn = s.unit == 1 ? total * Double(s.warnPct) / 100 : Double(s.warnMin * 60)
                let crit = s.unit == 1 ? total * Double(s.critPct) / 100 : Double(s.critMin * 60)
                if crit > 0 && remaining <= crit { d.color = .red }
                else if warn > 0 && remaining <= warn { d.color = .amber }
            } else {
                d.text = "-" + Model.format(-remaining, up: false)
                d.color = Int(el * 2) % 2 == 0 ? .red : .darkRed
                over = true
            }
            if g > 0 { d.progress = min(1, max(0, remaining / g)) }
        } else {
            let hasTarget = !isDuration || g > 0
            if hasRun && hasTarget && el > g {
                d.text = "+" + Model.format(el - g, up: false)
                d.color = .red
                over = true
            } else {
                d.text = Model.format(el, up: false)
            }
            if hasTarget && g > 0 { d.progress = min(1, el / g) }
        }

        d.running = isRunning
        d.presenting = presenting
        d.status = over ? (isCountdown ? "ZEIT ABGELAUFEN" : "ÜBER DEM ZIEL")
            : isRunning ? "LÄUFT" : hasRun ? "GESTOPPT" : "BEREIT"
        if isDuration { d.goal = g > 0 ? "Ziel " + Model.format(g, up: true) : "" }
        else { d.goal = String(format: "Ziel %02d:%02d:%02d", s.hour, s.minute, s.second) }

        if d != display {
            display = d
            onDisplay?()
        }
    }
}
