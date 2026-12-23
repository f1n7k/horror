import SwiftUI

struct GameHUD: View {
    @EnvironmentObject private var store: GameStore
    @State private var lookTranslation: CGSize = .zero
    @State private var joystickOffset: CGSize = .zero
    private let joystickRadius: CGFloat = 56

    var body: some View {
        GeometryReader { geometry in
            ZStack {
                // Right-side look pad: delta-based so sensitivity does not depend on total drag length.
                Rectangle()
                    .fill(Color.white.opacity(0.001))
                    .frame(width: geometry.size.width * 0.53, height: geometry.size.height * 0.78)
                    .position(x: geometry.size.width * 0.72, y: geometry.size.height * 0.52)
                    .gesture(
                        DragGesture(minimumDistance: 0)
                            .onChanged { value in
                                let delta = CGSize(width: value.translation.width - lookTranslation.width,
                                                   height: value.translation.height - lookTranslation.height)
                                lookTranslation = value.translation
                                store.engine.look(delta: delta)
                            }
                            .onEnded { _ in lookTranslation = .zero }
                    )

                VStack {
                    HStack(alignment: .top) {
                        Button { store.pause() } label: {
                            hudIcon("pause.fill", size: 15)
                        }
                        .buttonStyle(.plain)
                        Spacer()
                        VStack(spacing: 5) {
                            Text(store.objective.uppercased())
                                .font(.system(size: 10, weight: .semibold, design: .monospaced))
                                .tracking(2.2)
                                .foregroundStyle(Color.white.opacity(0.82))
                            Rectangle().fill(Color.white.opacity(0.22)).frame(width: 126, height: 1)
                        }
                        Spacer()
                        Text(store.formattedPlaytime)
                            .font(.system(size: 11, weight: .medium, design: .monospaced))
                            .foregroundStyle(Color.white.opacity(0.52))
                            .frame(width: 42, alignment: .trailing)
                    }
                    .padding(.horizontal, 22)
                    .padding(.top, 18)

                    Spacer()

                    HStack(alignment: .bottom) {
                        VStack(alignment: .leading, spacing: 10) {
                            statusMeter(title: "СОСТОЯНИЕ", value: store.health, tint: Color(red: 0.74, green: 0.38, blue: 0.34))
                            statusMeter(title: "ЗАРЯД", value: store.battery, tint: Color(red: 0.42, green: 0.76, blue: 0.68))
                        }
                        .frame(width: 130)
                        Spacer(minLength: 12)
                        HStack(alignment: .bottom, spacing: 18) {
                            joystick
                            Spacer(minLength: 6)
                            VStack(spacing: 10) {
                                roundButton(icon: "figure.run", label: "БЕГ", action: store.engine.toggleSprint)
                                    .frame(width: 54, height: 54)
                                roundButton(icon: "flashlight.on.fill", label: "СВЕТ", action: store.engine.toggleFlashlight)
                                    .frame(width: 60, height: 60)
                                roundButton(icon: "hand.tap.fill", label: "ВЗЯТЬ", action: store.engine.interact)
                                    .frame(width: 74, height: 74)
                            }
                        }
                    }
                    .padding(.horizontal, 22)
                    .padding(.bottom, 20)
                }

                if store.showMessage {
                    VStack {
                        Spacer().frame(height: 76)
                        Text(store.message)
                            .font(.system(size: 12, weight: .medium, design: .rounded))
                            .tracking(0.6)
                            .foregroundStyle(.white.opacity(0.94))
                            .padding(.horizontal, 18)
                            .padding(.vertical, 11)
                            .background(.black.opacity(0.58), in: Capsule())
                            .overlay(Capsule().stroke(.white.opacity(0.12), lineWidth: 1))
                        Spacer()
                    }
                    .transition(.opacity)
                    .allowsHitTesting(false)
                }
            }
            .animation(.easeInOut(duration: 0.18), value: store.showMessage)
        }
        .ignoresSafeArea()
    }

    private var joystick: some View {
        ZStack {
            Circle().fill(.black.opacity(0.2)).frame(width: 132, height: 132)
            Circle().stroke(.white.opacity(0.32), lineWidth: 1).frame(width: 112, height: 112)
            Circle().stroke(.white.opacity(0.09), lineWidth: 1).frame(width: 72, height: 72)
            Circle().fill(.white.opacity(0.18)).frame(width: 48, height: 48)
                .overlay(Circle().stroke(.white.opacity(0.42), lineWidth: 1))
                .offset(joystickOffset)
        }
        .frame(width: 132, height: 132)
        .contentShape(Circle())
        .gesture(
            DragGesture(minimumDistance: 0)
                .onChanged { value in
                    let vector = CGPoint(x: value.translation.width, y: value.translation.height)
                    let length = hypot(vector.x, vector.y)
                    let scale = length > joystickRadius ? joystickRadius / length : 1
                    let clipped = CGPoint(x: vector.x * scale, y: vector.y * scale)
                    joystickOffset = CGSize(width: clipped.x, height: clipped.y)
                    store.engine.setMovement(CGPoint(x: clipped.x / joystickRadius,
                                                     y: -clipped.y / joystickRadius))
                }
                .onEnded { _ in
                    joystickOffset = .zero
                    store.engine.setMovement(.zero)
                }
        )
    }

    private func statusMeter(title: String, value: Double, tint: Color) -> some View {
        VStack(alignment: .leading, spacing: 4) {
            HStack {
                Text(title).tracking(1.3)
                Spacer()
                Text("\(Int(value))")
                    .monospacedDigit()
            }
            .font(.system(size: 8, weight: .semibold, design: .monospaced))
            .foregroundStyle(.white.opacity(0.62))
            GeometryReader { proxy in
                ZStack(alignment: .leading) {
                    Capsule().fill(.white.opacity(0.13))
                    Capsule().fill(tint).frame(width: proxy.size.width * max(0, min(1, value / 100)))
                }
            }
            .frame(height: 3)
        }
    }

    private func roundButton(icon: String, label: String, action: @escaping () -> Void) -> some View {
        Button(action: action) {
            VStack(spacing: 6) {
                Image(systemName: icon).font(.system(size: 19, weight: .light))
                Text(label).font(.system(size: 8, weight: .semibold, design: .monospaced)).tracking(1.1)
            }
            .foregroundStyle(.white.opacity(0.9))
            .frame(maxWidth: .infinity, maxHeight: .infinity)
            .background(.black.opacity(0.28), in: Circle())
            .overlay(Circle().stroke(.white.opacity(0.32), lineWidth: 1))
        }
        .buttonStyle(.plain)
    }

    private func hudIcon(_ name: String, size: CGFloat) -> some View {
        Image(systemName: name)
            .font(.system(size: size, weight: .medium))
            .foregroundStyle(.white.opacity(0.86))
            .frame(width: 42, height: 42)
            .background(.black.opacity(0.24), in: Circle())
            .overlay(Circle().stroke(.white.opacity(0.25), lineWidth: 1))
    }
}
