// PptTimer fuer macOS 1.2.0 - Copyright (C) 2026 Ansgar Hoffmann - Lizenz: MIT (siehe ../LICENSE)
import AppKit
import SwiftUI

struct ContentView: View {
    @ObservedObject var model: Model

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            TimeCard(display: model.display)
            ControlButtons(model: model)
            if !model.s.compact {
                TimeSettings(model: model)
                DisplaySettings(model: model)
                Switches(model: model)
            }
            Button(action: { model.s.compact.toggle() }) {
                Text(model.s.compact ? "Erweitern" : "Kompaktansicht").frame(maxWidth: .infinity)
            }
            .keyboardShortcut("k", modifiers: .command)
        }
        .padding(16)
        .frame(width: 400)
        .fixedSize(horizontal: false, vertical: true)
    }
}

struct TimeCard: View {
    let display: Display

    private var color: Color { display.color == .normal ? .primary : Color(display.color.nsColor) }

    var body: some View {
        VStack(spacing: 4) {
            HStack {
                Text((display.running ? "● " : "❚❚ ") + display.status)
                Spacer()
                Text((display.presenting ? "Präsentation aktiv · " : "") + display.goal)
            }
            .font(.caption)
            .foregroundColor(.secondary)
            Text(display.text)
                .font(Font.system(size: 56, weight: .semibold).monospacedDigit())
                .foregroundColor(color)
            ProgressView(value: display.progress ?? 0)
                .opacity(display.progress == nil ? 0 : 1)
        }
        .padding(12)
        .background(RoundedRectangle(cornerRadius: 14).fill(Color.primary.opacity(0.07)))
    }
}

struct ControlButtons: View {
    @ObservedObject var model: Model

    var body: some View {
        HStack {
            Button(action: { model.start() }) { Text(model.startTitle).frame(maxWidth: .infinity) }
                .disabled(!model.isDuration || model.display.running)
            Button(action: { model.stop() }) { Text("Stop").frame(maxWidth: .infinity) }
                .disabled(!model.isDuration || !model.display.running)
            Button(action: { model.reset() }) { Text("Reset").frame(maxWidth: .infinity) }
        }
    }
}

// Zahlenfeld mit Plus/Minus
struct NumberField: View {
    @Binding var value: Int
    let range: ClosedRange<Int>

    private var clamped: Binding<Int> {
        Binding(get: { value }, set: { value = min(range.upperBound, max(range.lowerBound, $0)) })
    }

    var body: some View {
        HStack(spacing: 2) {
            TextField("", value: clamped, formatter: NumberFormatter())
                .multilineTextAlignment(.trailing)
                .frame(width: 44)
            Stepper("", value: clamped, in: range).labelsHidden()
        }
    }
}

struct TimeSettings: View {
    @ObservedObject var model: Model

    private var hint: String {
        if model.isDuration {
            return model.isCountdown ? "Zählt rückwärts bis 0, danach als −mm:ss in Rot weiter."
                : "Zählt aufwärts; ab dem Ziel als +mm:ss in Rot weiter."
        }
        return model.isCountdown ? "Läuft automatisch bis zur Uhrzeit, danach als −mm:ss weiter."
            : "Läuft automatisch aufwärts; ab der Zielzeit als +mm:ss weiter."
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            Picker("", selection: $model.s.mode) {
                Text("Countdown").tag(0)
                Text("Timer").tag(1)
            }
            .pickerStyle(SegmentedPickerStyle()).labelsHidden()

            Picker("", selection: $model.s.kind) {
                Text("Dauer").tag(0)
                Text("Zielzeit (Uhrzeit)").tag(1)
            }
            .pickerStyle(SegmentedPickerStyle()).labelsHidden()

            if model.isDuration {
                HStack {
                    NumberField(value: $model.s.minutes, range: 0...999)
                    Text("Min")
                    NumberField(value: $model.s.seconds, range: 0...59)
                    Text("Sek")
                }
            } else {
                HStack {
                    NumberField(value: $model.s.hour, range: 0...23)
                    Text(":")
                    NumberField(value: $model.s.minute, range: 0...59)
                    Text(":")
                    NumberField(value: $model.s.second, range: 0...59)
                    Text("Uhr")
                }
            }
            Text(hint).font(.caption).foregroundColor(.secondary)

            if model.isCountdown { Warnings(model: model) }
        }
    }
}

struct Warnings: View {
    @ObservedObject var model: Model

    var body: some View {
        HStack(spacing: 6) {
            Text("Gelb ab")
            if model.s.unit == 0 { NumberField(value: $model.s.warnMin, range: 0...999) }
            else { NumberField(value: $model.s.warnPct, range: 0...100) }
            Text("Rot ab")
            if model.s.unit == 0 { NumberField(value: $model.s.critMin, range: 0...999) }
            else { NumberField(value: $model.s.critPct, range: 0...100) }
            Picker("", selection: $model.s.unit) {
                Text("Min").tag(0)
                Text("%").tag(1)
            }
            .pickerStyle(SegmentedPickerStyle()).labelsHidden().frame(width: 80)
        }
    }
}

struct DisplaySettings: View {
    @ObservedObject var model: Model

    private let names = ["Oben links", "Oben Mitte", "Oben rechts", "Unten links", "Unten Mitte", "Unten rechts"]

    private func positionButton(_ i: Int) -> some View {
        Button(action: { model.s.position = i }) {
            Text((model.s.position == i ? "● " : "") + names[i]).frame(maxWidth: .infinity)
        }
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            Picker("Bildschirm", selection: $model.s.screenID) {
                Text("Automatisch").tag(0)
                ForEach(NSScreen.screens, id: \.displayID) { screen in
                    Text(screen.localizedName).tag(screen.displayID)
                }
            }
            HStack { positionButton(0); positionButton(1); positionButton(2) }
            HStack { positionButton(3); positionButton(4); positionButton(5) }
            HStack {
                Text("Schriftgröße").frame(width: 90, alignment: .leading)
                Slider(value: $model.s.fontSize, in: 20...200)
                Text("\(Int(model.s.fontSize)) pt").frame(width: 52, alignment: .trailing)
            }
            HStack {
                Text("Deckkraft").frame(width: 90, alignment: .leading)
                Slider(value: $model.s.opacity, in: 20...100)
                Text("\(Int(model.s.opacity)) %").frame(width: 52, alignment: .trailing)
            }
        }
    }
}

struct Switches: View {
    @ObservedObject var model: Model

    private func toggle(_ title: String, _ value: Binding<Bool>) -> some View {
        Toggle(title, isOn: value)
            .toggleStyle(SwitchToggleStyle())
            .frame(maxWidth: .infinity, alignment: .leading)
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            HStack {
                toggle("Timer einblenden", $model.s.showOverlay)
                toggle("Fenster immer oben", $model.s.onTop)
            }
            HStack {
                toggle("Mit Präsentation starten", $model.s.autoStart)
                toggle("Präsentationsmonitor", $model.s.follow)
            }
            toggle("Globale Hotkeys", $model.s.hotkeys)
            Text("Ctrl+Option+…  S Start/Stop · R Reset · O Ein/Aus · + / − = ±1 Minute")
                .font(.caption)
                .foregroundColor(.secondary)
        }
    }
}
