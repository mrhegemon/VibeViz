import OSLog
import RealityKit
import SwiftUI

enum ChandelierEffect: String, CaseIterable {
    case phosphor = "Phosphor"
    case fractal = "Prism Fractal"

    var explanation: String {
        switch self {
        case .phosphor:
            return "Three ribbons trace the sound wave around the crystals. Bass pushes the loops outward, and the fainter lines show where the ribbons were a moment ago."
        case .fractal:
            return "A pyramid of light repeats in smaller copies at each corner. Bass expands all three layers, while treble gives the smallest shapes an extra stretch."
        }
    }
}

enum ChandelierSize: String, CaseIterable {
    case small = "Small"
    case medium = "Medium"
    case large = "Large"

    var meterScale: Float {
        switch self {
        case .small: 0.32
        case .medium: 0.50
        case .large: 0.68
        }
    }
}

@MainActor
@Observable
final class Placement {
    enum Space { case closed, opening, open }

    // At Large the animated trails reach 1.12 m from the fixture. Leave
    // clearance for the centered control window, even at full bass.
    static let preview = SIMD3<Float>(1.75, 1.47, -3.50)
    static let surfaceDepth: Float = -1.83

    var space: Space = .closed
    var point: SIMD3<Float>?
    var audioEnabled = true
    var effect = ChandelierEffect.phosphor
    var size = ChandelierSize.medium

    func place(at location: SIMD3<Float>) {
        point = [location.x, location.y, Self.surfaceDepth]
        Logger(subsystem: "com.mrhegemon.xrmusicviz.vision-prototype", category: "Placement")
            .notice("Placed Phosphor Chandelier at x=\(location.x, privacy: .public) y=\(location.y, privacy: .public)")
    }
}

@main
struct VibeVisionApp: App {
    @State private var placement = Placement()
    @State private var style: ImmersionStyle = .mixed

    var body: some SwiftUI.Scene {
        WindowGroup {
            ControlPanel(placement: placement)
        }
        .defaultSize(width: 500, height: 320)
        .windowResizability(.contentSize)

        ImmersiveSpace(id: "phosphor-room") {
            PhosphorRoom(placement: placement)
        }
        .immersionStyle(selection: $style, in: .mixed)
    }
}

struct ControlPanel: View {
    @Bindable var placement: Placement
    @State private var explaining = false
    private let log = Logger(subsystem: "com.mrhegemon.xrmusicviz.vision-prototype", category: "Room")
    @Environment(\.openImmersiveSpace) private var openSpace
    @Environment(\.dismissImmersiveSpace) private var dismissSpace

    private let amber = Color(red: 1, green: 0.78, blue: 0.42)
    private let ink = Color(red: 0.10, green: 0.08, blue: 0.04)
    @Environment(\.dynamicTypeSize) private var typeSize

    private var instructions: String {
        switch placement.space {
        case .closed: "Choose a light pattern and sound before you enter."
        case .opening: "Opening the preview…"
        case .open: placement.point == nil
            ? "Pinch near the guide or choose Place here to keep the preview."
            : "Chandelier placed."
        }
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 20) {
            HStack(spacing: 12) {
                VStack(alignment: .leading, spacing: 4) {
                    Text("VIBE VISION")
                        .font(.caption.weight(.bold))
                        .tracking(1.5)
                        .foregroundStyle(amber)
                    Text("Phosphor Chandelier")
                        .font(.title2.weight(.semibold))
                        .fixedSize(horizontal: false, vertical: true)
                }
                Spacer(minLength: 0)
                Button {
                    explaining.toggle()
                } label: {
                    Image(systemName: explaining ? "questionmark.circle.fill" : "questionmark.circle")
                        .font(.title2)
                        .foregroundStyle(explaining ? amber : .primary)
                }
                .buttonBorderShape(.circle)
                .accessibilityLabel(explaining ? "Hide explanation" : "Explain \(placement.effect.rawValue)")
                .accessibilityIdentifier("explainEffect")
            }

            VStack(alignment: .leading, spacing: 12) {
                setting("Effect") {
                    Picker("Effect", selection: $placement.effect) {
                        ForEach(ChandelierEffect.allCases, id: \.self) { effect in
                            Text(effect.rawValue).tag(effect)
                        }
                    }
                }
                if explaining {
                    Text(placement.effect.explanation)
                        .font(.callout)
                        .fixedSize(horizontal: false, vertical: true)
                        .accessibilityIdentifier("effectExplanation")
                        .padding(.vertical, 4)
                }
                if placement.space == .open {
                    setting("Size") {
                        Picker("Size", selection: $placement.size) {
                            ForEach(ChandelierSize.allCases, id: \.self) { size in
                                Text(size.rawValue).tag(size)
                            }
                        }
                    }
                }
            }

            VStack(alignment: .leading, spacing: 12) {
                Text(instructions)
                    .foregroundStyle(.secondary)
                    .accessibilityIdentifier("placementStatus")
                    .fixedSize(horizontal: false, vertical: true)
                let layout = typeSize.isAccessibilitySize
                    ? AnyLayout(VStackLayout(spacing: 12))
                    : AnyLayout(HStackLayout(spacing: 12))
                layout {
                    Button {
                        placement.audioEnabled.toggle()
                    } label: {
                        Image(systemName: placement.audioEnabled ? "speaker.wave.2.fill" : "speaker.slash.fill")
                    }
                    .buttonBorderShape(.circle)
                    .accessibilityLabel(placement.audioEnabled ? "Mute demo music" : "Unmute demo music")

                    if placement.space == .open {
                        Button("Close room") { Task { await toggleRoom() } }
                            .accessibilityIdentifier("toggleRoom")

                        let isPlaced = placement.point != nil
                        Button {
                            placement.point = isPlaced ? nil : Placement.preview
                        } label: {
                            Text(isPlaced ? "Move" : "Place here")
                                .frame(maxWidth: .infinity)
                        }
                        .buttonStyle(.borderedProminent)
                        .tint(amber)
                        .foregroundStyle(ink)
                        .accessibilityIdentifier(isPlaced ? "moveChandelier" : "placeChandelier")
                    } else {
                        Button {
                            Task { await toggleRoom() }
                        } label: {
                            Text(placement.space == .opening ? "Opening room…" : "Open room")
                                .frame(maxWidth: .infinity)
                        }
                        .buttonStyle(.borderedProminent)
                        .tint(amber)
                        .foregroundStyle(ink)
                        .disabled(placement.space == .opening)
                        .accessibilityIdentifier("toggleRoom")
                    }
                }
            }
        }
        .padding(28)
        .frame(minWidth: 470, idealWidth: 500, maxWidth: 620, alignment: .leading)
        .fixedSize(horizontal: false, vertical: true)
        #if DEBUG && targetEnvironment(simulator)
        .task {
            if ProcessInfo.processInfo.arguments.contains("--open-room"), placement.space == .closed {
                if ProcessInfo.processInfo.arguments.contains("--fractal") { placement.effect = .fractal }
                await toggleRoom()
            }
        }
        #endif
    }

    private func setting<Content: View>(_ label: LocalizedStringKey, @ViewBuilder controls: () -> Content) -> some View {
        let layout = typeSize.isAccessibilitySize
            ? AnyLayout(VStackLayout(alignment: .leading, spacing: 8))
            : AnyLayout(HStackLayout(spacing: 16))
        return layout {
            Text(label)
                .font(.subheadline.weight(.medium))
                .foregroundStyle(.secondary)
                .frame(minWidth: 58, alignment: .leading)
            controls()
                .labelsHidden()
                .pickerStyle(.segmented)
        }
    }

    private func toggleRoom() async {
        switch placement.space {
        case .closed:
            log.notice("Opening mixed immersive space")
            placement.space = .opening
            switch await openSpace(id: "phosphor-room") {
            case .opened:
                placement.space = .open
                log.notice("Mixed immersive space opened")
            case .userCancelled, .error:
                placement.space = .closed
                log.warning("Mixed immersive space did not open")
            @unknown default:
                placement.space = .closed
            }
        case .open:
            await dismissSpace()
            placement.space = .closed
        case .opening:
            break
        }
    }
}

struct PhosphorRoom: View {
    let placement: Placement
    @State private var stage: PhosphorStage?
    @State private var updates: EventSubscription?

    var body: some View {
        // Read control state while SwiftUI tracks the body, even when the
        // asynchronous RealityView has not created its stage yet.
        let point = placement.point
        let audible = placement.audioEnabled
        let effect = placement.effect
        let size = placement.size
        return RealityView { content in
            do {
                let scene = try await PhosphorStage(audible: placement.audioEnabled)
                stage = scene
                content.add(scene.root)
                updates = content.subscribe(to: SceneEvents.Update.self) { event in
                    let delta = Float(event.deltaTime)
                    Task { @MainActor in scene.tick(delta) }
                }
                scene.setPlacement(placement.point)
                scene.setAudioEnabled(placement.audioEnabled)
                scene.setAppearance(effect: placement.effect, size: placement.size)
            } catch is CancellationError {
                return
            } catch {
                Logger(subsystem: "com.mrhegemon.xrmusicviz.vision-prototype", category: "Rendering")
                    .error("Could not build Phosphor Chandelier: \(error.localizedDescription, privacy: .public)")
            }
        } update: { _ in
            stage?.setPlacement(point)
            stage?.setAudioEnabled(audible)
            stage?.setAppearance(effect: effect, size: size)
        }
        .gesture(SpatialTapGesture().targetedToAnyEntity().onEnded { value in
            guard value.entity.name == PhosphorStage.placementTarget, placement.point == nil else { return }
            placement.place(at: value.convert(value.location3D, from: .local, to: .scene))
        })
        .onDisappear {
            updates?.cancel()
            updates = nil
            stage?.stop()
            stage = nil
            placement.point = nil
            placement.space = .closed
        }
    }
}
