// PptTimer fuer macOS 1.3.1 - Copyright (C) 2026 Ansgar Hoffmann - Lizenz: MIT (siehe ../LICENSE)
import AppKit

extension TimerColor {
    var nsColor: NSColor {
        switch self {
        case .normal: return .white
        case .amber: return NSColor(srgbRed: 1, green: 0.75, blue: 0.16, alpha: 1)
        case .red: return NSColor(srgbRed: 1, green: 0.34, blue: 0.34, alpha: 1)
        case .darkRed: return NSColor(srgbRed: 0.63, green: 0.16, blue: 0.16, alpha: 1)
        }
    }
}

// Zeit mit schwarzem Rand, Pausesymbol solange der Timer nicht laeuft, sonst durchsichtig
final class OverlayView: NSView {
    var text = "00:00"
    var color = NSColor.white
    var paused = false
    var position = 2
    var fontSize: CGFloat = 56

    private var font: NSFont { NSFont.monospacedDigitSystemFont(ofSize: fontSize, weight: .bold) }
    private var padding: CGFloat { fontSize * 0.15 }
    private var slot: CGFloat { fontSize * 0.65 }
    private var isLeft: Bool { position == 0 || position == 3 }
    private var isCenter: Bool { position == 1 || position == 4 }
    // links verankert: Symbol rechts, damit die Ziffern am Rand bleiben
    private var slotLeft: CGFloat { isLeft ? 0 : slot }
    private var slotRight: CGFloat { isLeft || isCenter ? slot : 0 }

    var preferredSize: NSSize {
        let sample = text.count > 6 ? "88:88:88" : "-88:88"
        let size = (sample as NSString).size(withAttributes: [.font: font])
        return NSSize(width: ceil(size.width) + 2 * padding + slotLeft + slotRight,
                      height: ceil(size.height) + padding)
    }

    override func draw(_ dirtyRect: NSRect) {
        let f = font
        let base: [NSAttributedString.Key: Any] = [.font: f]
        var outline = base
        outline[.strokeColor] = NSColor.black
        outline[.strokeWidth] = 18.0          // Prozent der Schriftgroesse
        var fill = base
        fill[.foregroundColor] = color

        let string = text as NSString
        let size = string.size(withAttributes: base)
        let x: CGFloat
        if isLeft { x = padding + slotLeft }
        else if isCenter { x = slotLeft + (bounds.width - slotLeft - slotRight - size.width) / 2 }
        else { x = bounds.width - padding - slotRight - size.width }
        let y = (bounds.height - size.height) / 2

        string.draw(at: NSPoint(x: x, y: y), withAttributes: outline)   // erst der Rand
        string.draw(at: NSPoint(x: x, y: y), withAttributes: fill)      // dann die Fuellung

        if paused {
            let barWidth = fontSize * 0.12, gap = fontSize * 0.10, barHeight = f.capHeight
            let iconWidth = 2 * barWidth + gap
            let distance = fontSize * 0.23
            let iconX = isLeft ? x + size.width + distance : x - distance - iconWidth
            let iconY = y - f.descender          // Grundlinie
            let path = NSBezierPath()
            for i in 0..<2 {
                let rect = NSRect(x: iconX + CGFloat(i) * (barWidth + gap), y: iconY,
                                  width: barWidth, height: barHeight)
                path.appendRoundedRect(rect, xRadius: barWidth * 0.3, yRadius: barWidth * 0.3)
            }
            path.lineWidth = fontSize * 0.18
            path.lineJoinStyle = .round
            NSColor.black.setStroke()
            path.stroke()
            color.setFill()
            path.fill()
        }
    }
}

// Rahmenloses, klick-durchlaessiges Fenster ueber der Praesentation
final class Overlay {
    private let view = OverlayView()
    private let panel: NSPanel

    init() {
        panel = NSPanel(contentRect: .zero, styleMask: [.borderless, .nonactivatingPanel],
                        backing: .buffered, defer: false)
        panel.isOpaque = false
        panel.backgroundColor = .clear
        panel.hasShadow = false
        panel.ignoresMouseEvents = true
        panel.hidesOnDeactivate = false
        panel.level = .screenSaver
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary]
        panel.contentView = view
    }

    func update(display: Display, settings: Settings, screen: NSScreen) {
        view.text = display.text
        view.color = display.color.nsColor
        view.paused = !display.running
        view.position = settings.position
        view.fontSize = CGFloat(settings.fontSize)
        panel.alphaValue = CGFloat(settings.opacity / 100)

        let size = view.preferredSize
        let area = screen.frame
        var topInset: CGFloat = 0
        if #available(macOS 12.0, *) { topInset = screen.safeAreaInsets.top }   // Notch
        let margin: CGFloat = 24
        let column = settings.position % 3
        let x = column == 0 ? area.minX + margin
            : column == 1 ? area.midX - size.width / 2
            : area.maxX - size.width - margin
        let y = settings.position < 3 ? area.maxY - size.height - margin - topInset : area.minY + margin
        panel.setFrame(NSRect(x: x, y: y, width: size.width, height: size.height), display: false)
        view.needsDisplay = true

        if settings.showOverlay { panel.orderFrontRegardless() } else { panel.orderOut(nil) }
    }
}
