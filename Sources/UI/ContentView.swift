import SwiftUI

struct ContentView: View {
    @EnvironmentObject private var store: GameStore

    var body: some View {
        ZStack {
            switch store.screen {
            case .menu:
                MenuScreen()
            case .playing:
                GameHUD()
            case .paused:
                GameHUD()
                PausePanel()
            case .settings:
                SettingsPanel()
            case .gameOver:
                GameHUD()
                ResultPanel(title: "ПОСЛЕДНЯЯ ЗАПИСЬ", subtitle: "Станция продолжает передавать сигнал. На этот раз никто не ответит.",
                            primary: "ПОВТОРИТЬ", action: { store.startNewGame(store.difficulty) })
            case .ending:
                ResultPanel(title: "YŌHAKU", subtitle: "Сигнал ушёл в метель. Ответ пришёл не с той стороны.",
                            primary: "В ГЛАВНОЕ МЕНЮ", action: { store.returnToMenu() })
            }
        }
        .background(Color.black)
        .ignoresSafeArea()
        .preferredColorScheme(.dark)
        .statusBarHidden(store.screen == .playing || store.screen == .paused || store.screen == .gameOver)
        .animation(.easeInOut(duration: 0.28), value: store.screen)
    }
}

private struct MenuScreen: View {
    @EnvironmentObject private var store: GameStore
    @State private var difficulty: Difficulty = .normal
    @State private var choosing = false

    var body: some View {
        GeometryReader { proxy in
            ZStack {
                Image("StationArtwork")
                    .resizable()
                    .scaledToFill()
                    .frame(width: proxy.size.width, height: proxy.size.height)
                    .clipped()
                LinearGradient(colors: [.black.opacity(0.15), .black.opacity(0.45), .black.opacity(0.94)],
                               startPoint: .top, endPoint: .bottom)
                LinearGradient(colors: [.clear, Color(red: 0.02, green: 0.07, blue: 0.10).opacity(0.62)],
                               startPoint: .leading, endPoint: .trailing)

                VStack(alignment: .leading, spacing: 0) {
                    HStack {
                        Text("POLAR RESEARCH FACILITY  /  SECTOR 09")
                            .font(.system(size: 9, weight: .medium, design: .monospaced))
                            .tracking(2.1)
                            .foregroundStyle(.white.opacity(0.62))
                        Spacer()
                        Text("−34°C  ·  02:17")
                            .font(.system(size: 9, weight: .medium, design: .monospaced))
                            .foregroundStyle(.white.opacity(0.52))
                    }
                    .padding(.top, 30)

                    Spacer(minLength: 12)

                    HStack(alignment: .bottom, spacing: 14) {
                        Rectangle()
                            .fill(Color(red: 0.38, green: 0.82, blue: 0.91))
                            .frame(width: 2, height: 83)
                        VStack(alignment: .leading, spacing: 3) {
                            Text("YŌHAKU")
                                .font(.system(size: min(68, proxy.size.width * 0.105), weight: .ultraLight, design: .rounded))
                                .tracking(9)
                                .foregroundStyle(.white)
                            Text("余白   /   THE WHITE SILENCE")
                                .font(.system(size: 9, weight: .medium, design: .monospaced))
                                .tracking(3.0)
                                .foregroundStyle(Color(red: 0.51, green: 0.82, blue: 0.88))
                        }
                    }

                    Text("THE STATION WENT QUIET. SOMETHING DIDN'T.")
                        .font(.system(size: 9, weight: .medium, design: .monospaced))
                        .tracking(2.1)
                        .foregroundStyle(.white.opacity(0.58))
                        .padding(.leading, 17)
                        .padding(.top, 15)

                    Spacer(minLength: 22)

                    HStack(alignment: .bottom, spacing: 22) {
                        VStack(alignment: .leading, spacing: 11) {
                            if store.hasSave {
                                menuAction("ПРОДОЛЖИТЬ", note: store.formattedTime, accent: true) {
                                    store.continueGame()
                                }
                            }
                            menuAction("НОВАЯ ИГРА", note: "Войти на станцию", accent: !store.hasSave) {
                                choosing.toggle()
                            }
                            if choosing {
                                VStack(alignment: .leading, spacing: 9) {
                                    Text("УРОВЕНЬ СЛОЖНОСТИ")
                                        .font(.system(size: 8, weight: .bold, design: .monospaced))
                                        .tracking(2)
                                        .foregroundStyle(.white.opacity(0.52))
                                    HStack(spacing: 7) {
                                        ForEach(Difficulty.allCases) { mode in
                                            Button { difficulty = mode } label: {
                                                Text(mode.title)
                                                    .font(.system(size: 8, weight: .bold, design: .monospaced))
                                                    .tracking(0.7)
                                                    .foregroundStyle(difficulty == mode ? .black : .white.opacity(0.78))
                                                    .padding(.horizontal, 12)
                                                    .padding(.vertical, 9)
                                                    .background(difficulty == mode ? Color(red: 0.54, green: 0.86, blue: 0.91) : .white.opacity(0.08),
                                                                in: Capsule())
                                            }
                                            .buttonStyle(.plain)
                                        }
                                    }
                                    Text(difficulty.subtitle)
                                        .font(.system(size: 10))
                                        .foregroundStyle(.white.opacity(0.62))
                                    Button {
                                        store.startNewGame(difficulty)
                                    } label: {
                                        HStack(spacing: 10) {
                                            Text("ВОЙТИ НА СТАНЦИЮ")
                                            Image(systemName: "arrow.right")
                                        }
                                        .font(.system(size: 10, weight: .bold, design: .monospaced))
                                        .tracking(1.5)
                                        .foregroundStyle(.black)
                                        .padding(.horizontal, 17)
                                        .padding(.vertical, 11)
                                        .background(Color(red: 0.54, green: 0.86, blue: 0.91), in: Capsule())
                                    }
                                    .buttonStyle(.plain)
                                }
                                .padding(.leading, 13)
                                .transition(.opacity.combined(with: .move(edge: .top)))
                            }
                            menuAction("НАСТРОЙКИ", note: "Управление и звук", accent: false) {
                                store.showSettings(from: .menu)
                            }
                        }
                        .frame(maxWidth: 330, alignment: .leading)
                        Spacer(minLength: 0)
                        VStack(alignment: .trailing, spacing: 7) {
                            Text("NO RESCUE\nNO WITNESSES\nNO SECOND CHANCE")
                                .font(.system(size: 8, weight: .medium, design: .monospaced))
                                .tracking(1.4)
                                .lineSpacing(5)
                                .multilineTextAlignment(.trailing)
                                .foregroundStyle(.white.opacity(0.42))
                            Rectangle().fill(.white.opacity(0.3)).frame(width: 68, height: 1)
                        }
                        .padding(.bottom, 8)
                    }

                    Spacer(minLength: 20)
                    HStack {
                        Text("YŌHAKU  /  BUILD 02")
                        Spacer()
                        Text("A FIRST-PERSON SURVIVAL HORROR")
                    }
                    .font(.system(size: 8, weight: .medium, design: .monospaced))
                    .tracking(1.7)
                    .foregroundStyle(.white.opacity(0.36))
                    .padding(.bottom, 22)
                }
                .padding(.horizontal, max(28, proxy.size.width * 0.075))
            }
            .frame(width: proxy.size.width, height: proxy.size.height)
        }
    }

    private func menuAction(_ title: String, note: String, accent: Bool, action: @escaping () -> Void) -> some View {
        Button(action: action) {
            HStack(spacing: 13) {
                Rectangle()
                    .fill(accent ? Color(red: 0.47, green: 0.85, blue: 0.91) : .white.opacity(0.26))
                    .frame(width: 2, height: 33)
                VStack(alignment: .leading, spacing: 4) {
                    Text(title)
                        .font(.system(size: 11, weight: .semibold, design: .monospaced))
                        .tracking(2.0)
                        .foregroundStyle(.white)
                    Text(note)
                        .font(.system(size: 9))
                        .foregroundStyle(.white.opacity(0.45))
                }
                Spacer()
                Image(systemName: "arrow.up.right")
                    .font(.system(size: 10, weight: .light))
                    .foregroundStyle(.white.opacity(0.48))
            }
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
    }
}

private struct PausePanel: View {
    @EnvironmentObject private var store: GameStore

    var body: some View {
        OverlayCard {
            VStack(alignment: .leading, spacing: 17) {
                Text("ПАУЗА")
                    .font(.system(size: 26, weight: .ultraLight, design: .rounded))
                    .tracking(5)
                Text("Запись приостановлена")
                    .font(.system(size: 10, design: .monospaced))
                    .foregroundStyle(.white.opacity(0.45))
                panelButton("ПРОДОЛЖИТЬ", icon: "play.fill") { store.resume() }
                panelButton("НАСТРОЙКИ", icon: "slider.horizontal.3") { store.showSettings(from: .paused) }
                panelButton("СОХРАНИТЬ И В МЕНЮ", icon: "house") { store.returnToMenu() }
            }
            .frame(maxWidth: 285, alignment: .leading)
        }
    }
}

private struct SettingsPanel: View {
    @EnvironmentObject private var store: GameStore

    var body: some View {
        OverlayCard {
            VStack(alignment: .leading, spacing: 17) {
                HStack {
                    Text("НАСТРОЙКИ")
                        .font(.system(size: 25, weight: .ultraLight, design: .rounded))
                        .tracking(5)
                    Spacer()
                    Text("YŌHAKU")
                        .font(.system(size: 9, design: .monospaced))
                        .foregroundStyle(.white.opacity(0.35))
                }
                Rectangle().fill(Color(red: 0.39, green: 0.82, blue: 0.9)).frame(width: 54, height: 1)
                VStack(alignment: .leading, spacing: 8) {
                    HStack {
                        Text("ЧУВСТВИТЕЛЬНОСТЬ ОБЗОРА")
                        Spacer()
                        Text(String(format: "%.2f×", store.sensitivity))
                            .monospacedDigit()
                            .foregroundStyle(Color(red: 0.5, green: 0.86, blue: 0.91))
                    }
                    .font(.system(size: 9, weight: .semibold, design: .monospaced))
                    Slider(value: $store.sensitivity, in: 0.45...2.4, step: 0.05)
                        .tint(Color(red: 0.48, green: 0.84, blue: 0.9))
                }
                VStack(alignment: .leading, spacing: 8) {
                    HStack {
                        Text("РАЗМЕР ДЖОЙСТИКА")
                        Spacer()
                        Text("\(Int(store.joystickSize * 100))%")
                            .monospacedDigit()
                    }
                    .font(.system(size: 9, weight: .semibold, design: .monospaced))
                    Slider(value: $store.joystickSize, in: 0.75...1.35, step: 0.05)
                        .tint(Color(red: 0.48, green: 0.84, blue: 0.9))
                }
                Toggle("ИНВЕРТИРОВАТЬ ВЕРТИКАЛЬНЫЙ ОБЗОР", isOn: $store.invertLook)
                    .font(.system(size: 9, weight: .semibold, design: .monospaced))
                    .tint(Color(red: 0.48, green: 0.84, blue: 0.9))
                Toggle("ЗВУК И АТМОСФЕРА", isOn: $store.soundEnabled)
                    .font(.system(size: 9, weight: .semibold, design: .monospaced))
                    .tint(Color(red: 0.48, green: 0.84, blue: 0.9))
                    .onChange(of: store.soundEnabled) { _, value in AudioDirector.shared.setMuted(!value) }
                HStack(spacing: 10) {
                    panelButton("НАЗАД", icon: "arrow.left") {
                        store.save()
                        store.closeSettings()
                    }
                    panelButton("В ГЛАВНОЕ МЕНЮ", icon: "house") {
                        store.returnToMenu()
                    }
                }
                Text("Настройки сохраняются автоматически. Материалы: Poly Haven (CC0).")
                    .font(.system(size: 9))
                    .foregroundStyle(.white.opacity(0.35))
            }
            .frame(maxWidth: 420, alignment: .leading)
        }
    }
}

private struct ResultPanel: View {
    @EnvironmentObject private var store: GameStore
    let title: String
    let subtitle: String
    let primary: String
    let action: () -> Void

    var body: some View {
        OverlayCard {
            VStack(alignment: .leading, spacing: 15) {
                Text(title)
                    .font(.system(size: 25, weight: .ultraLight, design: .rounded))
                    .tracking(4)
                Text(subtitle)
                    .font(.system(size: 12))
                    .foregroundStyle(.white.opacity(0.65))
                    .fixedSize(horizontal: false, vertical: true)
                panelButton(primary, icon: "arrow.clockwise", action: action)
                if store.screen == .gameOver {
                    panelButton("В ГЛАВНОЕ МЕНЮ", icon: "house") { store.returnToMenu() }
                }
            }
            .frame(maxWidth: 330, alignment: .leading)
        }
    }
}

private struct OverlayCard<Content: View>: View {
    @ViewBuilder let content: Content
    var body: some View {
        ZStack {
            Color.black.opacity(0.48).ignoresSafeArea()
            content
                .padding(26)
                .background(.ultraThinMaterial, in: RoundedRectangle(cornerRadius: 16))
                .overlay(RoundedRectangle(cornerRadius: 16).stroke(.white.opacity(0.13), lineWidth: 1))
        }
    }
}

private func panelButton(_ title: String, icon: String, action: @escaping () -> Void) -> some View {
    Button(action: action) {
        HStack(spacing: 10) {
            Image(systemName: icon).frame(width: 16)
            Text(title).tracking(1.5)
            Spacer()
            Image(systemName: "chevron.right").font(.system(size: 8))
        }
        .font(.system(size: 10, weight: .semibold, design: .monospaced))
        .foregroundStyle(.white.opacity(0.88))
        .padding(.vertical, 10)
        .contentShape(Rectangle())
    }
    .buttonStyle(.plain)
}
