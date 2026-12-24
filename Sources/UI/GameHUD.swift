import SwiftUI

struct GameHUD: View {
    @EnvironmentObject private var store: GameStore
    @State private var previousDrag = CGSize.zero
    @State private var joystickOffset = CGSize.zero
    @State private var joystickAnchor = CGPoint.zero
    @State private var joystickActive = false

    var body: some View {
        GeometryReader { proxy in
            ZStack {
                SceneHostView(engine: store.engine)
                    .blur(radius: CGFloat(store.coldBlur))
                    .ignoresSafeArea()

                // Right half is reserved for camera look; left half is a floating movement stick.
                Color.clear
                    .contentShape(Rectangle())
                    .frame(width: proxy.size.width * 0.43, height: proxy.size.height)
                    .position(x: proxy.size.width * 0.715, y: proxy.size.height * 0.5)
                    .gesture(
                        DragGesture(minimumDistance: 0)
                            .onChanged { value in
                                store.engine.setLooking(true)
                                let delta = CGSize(width: value.translation.width - previousDrag.width,
                                                   height: value.translation.height - previousDrag.height)
                                previousDrag = value.translation
                                store.engine.look(delta: delta)
                            }
                            .onEnded { _ in
                                previousDrag = .zero
                                store.engine.setLooking(false)
                            }
                    )

                Color.clear
                    .contentShape(Rectangle())
                    .frame(width: proxy.size.width * 0.5, height: proxy.size.height)
                    .position(x: proxy.size.width * 0.25, y: proxy.size.height * 0.5)
                    .gesture(
                        DragGesture(minimumDistance: 0, coordinateSpace: .named("gameHUD"))
                            .onChanged { value in
                                if !joystickActive {
                                    let size = 124 * CGFloat(store.joystickSize)
                                    let margin = size * 0.52
                                    joystickAnchor = CGPoint(
                                        x: min(max(value.startLocation.x, margin), proxy.size.width * 0.5 - margin),
                                        y: min(max(value.startLocation.y, margin), proxy.size.height - margin)
                                    )
                                    joystickActive = true
                                }
                                let radius = 48 * CGFloat(store.joystickSize)
                                let dx = value.location.x - joystickAnchor.x
                                let dy = value.location.y - joystickAnchor.y
                                let length = hypot(dx, dy)
                                let scale = length > radius ? radius / length : 1
                                joystickOffset = CGSize(width: dx * scale, height: dy * scale)
                                store.engine.setMovement(CGPoint(
                                    x: joystickOffset.width / radius,
                                    y: -joystickOffset.height / radius
                                ))
                            }
                            .onEnded { _ in
                                joystickOffset = .zero
                                joystickActive = false
                                store.engine.setMovement(.zero)
                            }
                    )

                if joystickActive {
                    joystickVisual
                        .position(joystickAnchor)
                        .allowsHitTesting(false)
                }

                Circle()
                    .stroke(.white.opacity(0.48), lineWidth: 1)
                    .frame(width: 8, height: 8)
                    .position(x: proxy.size.width * 0.515, y: proxy.size.height * 0.5)
                    .allowsHitTesting(false)

                VStack(spacing: 0) {
                    HStack(alignment: .top) {
                        Button { store.pause() } label: {
                            Image(systemName: "pause.fill")
                                .font(.system(size: 17, weight: .semibold))
                                .foregroundStyle(.white)
                                .frame(width: 48, height: 48)
                                .background(.black.opacity(0.32), in: Circle())
                                .overlay(Circle().stroke(.white.opacity(0.32), lineWidth: 1))
                        }
                        .buttonStyle(.plain)

                        Spacer()
                        VStack(spacing: 6) {
                            Text(store.objective)
                                .font(.system(size: 11, weight: .bold, design: .monospaced))
                                .tracking(2.1)
                                .foregroundStyle(.white.opacity(0.91))
                            Rectangle().fill(.white.opacity(0.35)).frame(width: 210, height: 1)
                        }
                        .padding(.top, 4)
                        Spacer()
                        Text(store.formattedTime)
                            .font(.system(size: 12, weight: .semibold, design: .monospaced))
                            .foregroundStyle(.white.opacity(0.72))
                            .frame(width: 60, alignment: .trailing)
                    }
                    .padding(.horizontal, 23)
                    .padding(.top, 18)

                    Spacer()

                    HStack(alignment: .bottom) {
                        VStack(alignment: .leading, spacing: 8) {
                            statusMeter("СОСТОЯНИЕ", value: store.health, tint: Color(red: 0.82, green: 0.29, blue: 0.24))
                            statusMeter("АККУМУЛЯТОР", value: store.battery, tint: Color(red: 0.36, green: 0.78, blue: 0.83))
                            HStack(spacing: 8) {
                                Image(systemName: "thermometer.snowflake")
                                    .foregroundStyle(temperatureColor)
                                Text(String(format: "%.1f°C", store.bodyTemperature))
                                    .font(.system(size: 12, weight: .bold, design: .monospaced))
                                    .monospacedDigit()
                                    .foregroundStyle(temperatureColor)
                                Text(temperatureState)
                                    .font(.system(size: 8, weight: .semibold, design: .monospaced))
                                    .tracking(1.1)
                                    .foregroundStyle(.white.opacity(0.55))
                            }
                            .padding(.top, 2)
                        }
                        .frame(width: 158)
                        Spacer(minLength: 10)
                        Spacer(minLength: 8)
                        VStack(spacing: 10) {
                            actionButton(icon: "figure.run", label: "БЕГ", size: 54) { store.engine.toggleSprint() }
                            actionButton(icon: store.battery > 0 ? "flashlight.on.fill" : "flashlight.off.fill",
                                         label: "ФОНАРЬ", size: 60) { store.engine.toggleFlashlight() }
                            actionButton(icon: "hand.tap.fill", label: "ДЕЙСТВИЕ", size: 72) { store.engine.interact() }
                        }
                    }
                    .padding(.horizontal, 22)
                    .padding(.bottom, 20)
                }

                if store.isInteracting {
                    interactionPanel
                        .transition(.opacity.combined(with: .scale(scale: 0.96)))
                }

                if store.showMessage {
                    VStack {
                        Spacer().frame(height: 74)
                        Text(store.message)
                            .font(.system(size: 12, weight: .semibold, design: .rounded))
                            .foregroundStyle(.white)
                            .padding(.horizontal, 20)
                            .padding(.vertical, 12)
                            .background(.black.opacity(0.72), in: Capsule())
                            .overlay(Capsule().stroke(.white.opacity(0.15), lineWidth: 1))
                        Spacer()
                    }
                    .allowsHitTesting(false)
                    .transition(.opacity)
                }

                coldOverlay(size: proxy.size)
            }
            .coordinateSpace(name: "gameHUD")
            .animation(.easeInOut(duration: 0.22), value: store.isInteracting)
            .animation(.easeInOut(duration: 0.2), value: store.showMessage)
        }
        .ignoresSafeArea()
    }

    private var joystickVisual: some View {
        let size: CGFloat = 124 * CGFloat(store.joystickSize)
        return ZStack {
            Circle().fill(.black.opacity(0.30)).frame(width: size, height: size)
            Circle().stroke(.white.opacity(0.48), lineWidth: 1).frame(width: size * 0.86, height: size * 0.86)
            Circle().stroke(.white.opacity(0.18), lineWidth: 1).frame(width: size * 0.55, height: size * 0.55)
            Circle().fill(.white.opacity(0.24)).frame(width: size * 0.38, height: size * 0.38)
                .overlay(Circle().stroke(.white.opacity(0.62), lineWidth: 1))
                .offset(joystickOffset)
        }
        .frame(width: size, height: size)
    }

    private func actionButton(icon: String, label: String, size: CGFloat, action: @escaping () -> Void) -> some View {
        Button(action: action) {
            VStack(spacing: 5) {
                Image(systemName: icon).font(.system(size: size > 65 ? 23 : 21, weight: .medium))
                Text(label)
                    .font(.system(size: 8, weight: .bold, design: .monospaced))
                    .tracking(1.0)
            }
            .foregroundStyle(.white.opacity(0.94))
            .frame(width: size, height: size)
            .background(.black.opacity(0.28), in: Circle())
            .overlay(Circle().stroke(.white.opacity(0.38), lineWidth: 1))
        }
        .buttonStyle(.plain)
    }

    private func statusMeter(_ title: String, value: Double, tint: Color) -> some View {
        VStack(spacing: 4) {
            HStack {
                Text(title)
                    .tracking(1.5)
                Spacer()
                Text("\(Int(value))")
                    .monospacedDigit()
            }
            .font(.system(size: 9, weight: .bold, design: .monospaced))
            .foregroundStyle(.white.opacity(0.68))
            GeometryReader { geo in
                ZStack(alignment: .leading) {
                    Capsule().fill(.white.opacity(0.16))
                    Capsule().fill(tint).frame(width: max(0, geo.size.width * CGFloat(value / 100)))
                }
            }
            .frame(height: 4)
        }
    }

    private var temperatureColor: Color {
        if store.bodyTemperature < 33.5 { return Color(red: 0.45, green: 0.76, blue: 1) }
        if store.bodyTemperature < 35.2 { return Color(red: 0.56, green: 0.84, blue: 0.93) }
        return Color(red: 0.8, green: 0.91, blue: 0.94)
    }

    private var temperatureState: String {
        switch store.bodyTemperature {
        case ..<32.8: "КРИТИЧЕСКИ"
        case ..<34.2: "ОПАСНО"
        case ..<35.3: "ХОЛОДНО"
        default: "НОРМА"
        }
    }

    private var interactionPanel: some View {
        VStack(spacing: 12) {
            Text("ВЗАИМОДЕЙСТВИЕ")
                .font(.system(size: 8, weight: .bold, design: .monospaced))
                .tracking(2.5)
                .foregroundStyle(.white.opacity(0.5))
            Text(store.interactionTitle)
                .font(.system(size: 13, weight: .bold, design: .monospaced))
                .tracking(1.5)
                .foregroundStyle(.white)
            GeometryReader { geo in
                ZStack(alignment: .leading) {
                    Capsule().fill(.white.opacity(0.12))
                    Capsule().fill(Color(red: 0.44, green: 0.84, blue: 0.9))
                        .frame(width: geo.size.width * store.interactionProgress)
                }
            }
            .frame(height: 4)
            Text("КАМЕРУ МОЖНО ПОВОРАЧИВАТЬ ВО ВРЕМЯ РАБОТЫ")
                .font(.system(size: 8, weight: .medium, design: .monospaced))
                .tracking(0.8)
                .foregroundStyle(.white.opacity(0.45))
            Button("ПРЕРВАТЬ") { store.cancelInteraction() }
                .font(.system(size: 9, weight: .bold, design: .monospaced))
                .tracking(1.4)
                .foregroundStyle(Color(red: 0.58, green: 0.86, blue: 0.9))
                .padding(.top, 2)
        }
        .padding(20)
        .frame(width: min(340, UIScreen.main.bounds.width * 0.48))
        .background(.ultraThinMaterial, in: RoundedRectangle(cornerRadius: 13))
        .overlay(RoundedRectangle(cornerRadius: 13).stroke(.white.opacity(0.18), lineWidth: 1))
        .position(x: UIScreen.main.bounds.width * 0.515, y: UIScreen.main.bounds.height * 0.35)
    }

    private func coldOverlay(size: CGSize) -> some View {
        ZStack {
            RadialGradient(colors: [.clear, .black.opacity(store.coldBlur > 1 ? 0.35 : 0)],
                           center: .center, startRadius: size.width * 0.25, endRadius: size.width * 0.72)
            VStack(spacing: 0) {
                LinearGradient(colors: [.black.opacity(store.eyelidProgress), .black.opacity(store.eyelidProgress * 0.4), .clear],
                               startPoint: .top, endPoint: .bottom)
                    .frame(height: size.height * 0.53 * CGFloat(store.eyelidProgress))
                Spacer(minLength: 0)
                LinearGradient(colors: [.clear, .black.opacity(store.eyelidProgress * 0.4), .black.opacity(store.eyelidProgress)],
                               startPoint: .top, endPoint: .bottom)
                    .frame(height: size.height * 0.53 * store.eyelidProgress)
            }
            if store.eyelidProgress > 0.78 {
                Text("…")
                    .font(.system(size: 32, weight: .ultraLight))
                    .foregroundStyle(.white.opacity((1 - store.eyelidProgress) * 0.25))
            }
        }
        .allowsHitTesting(false)
        .ignoresSafeArea()
    }
}
