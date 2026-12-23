import SwiftUI

struct ContentView: View {
    @EnvironmentObject private var store: GameStore
    @State private var settingsReturn: AppScreen = .menu

    var body: some View {
        ZStack {
            switch store.screen {
            case .menu:
                MenuScreen()
            case .playing:
                gameLayer
            case .paused:
                gameLayer
                PausePanel(
                    onResume: { store.resume() },
                    onJournal: { store.openJournal() },
                    onSettings: { settingsReturn = .paused; store.screen = .settings },
                    onMenu: { store.returnToMenu() }
                )
            case .journal:
                gameLayer
                JournalPanel(onClose: { store.closeJournal() })
            case .puzzle:
                gameLayer
                SignalPuzzlePanel()
            case .settings:
                SettingsPanel(onBack: { store.screen = settingsReturn })
            case .gameOver:
                gameLayer
                EndPanel(
                    title: "СВЯЗЬ ПОТЕРЯНА",
                    subtitle: "Попробуйте ещё раз. Некоторые вещи не забываются.",
                    primaryTitle: "ПОВТОРИТЬ",
                    primaryAction: { store.startNewGame(store.difficulty) },
                    secondaryTitle: "В МЕНЮ",
                    secondaryAction: { store.returnToMenu() }
                )
            case .ending:
                gameLayer
                EndPanel(
                    title: "YŌHAKU",
                    subtitle: "Конец записи. Спасибо, что прошли этот путь.",
                    primaryTitle: "ВЕРНУТЬСЯ В МЕНЮ",
                    primaryAction: { store.returnToMenu() },
                    secondaryTitle: "ЗАКРЫТЬ",
                    secondaryAction: { store.screen = .menu }
                )
            }
        }
        .background(Color(red: 0.012, green: 0.016, blue: 0.019))
        .ignoresSafeArea()
        .animation(.easeInOut(duration: 0.25), value: store.screen)
    }

    private var gameLayer: some View {
        ZStack {
            SceneHostView(store: store)
                .ignoresSafeArea()
            if store.screen == .playing {
                GameHUD()
            }
        }
    }
}

private struct MenuScreen: View {
    @EnvironmentObject private var store: GameStore
    @State private var selectedDifficulty: Difficulty = .normal
    @State private var showDifficulty = false
    @State private var showSettings = false

    var body: some View {
        GeometryReader { proxy in
            ZStack {
                MenuAtmosphere()
                VStack(alignment: .leading, spacing: 0) {
                    HStack {
                        Text("AN INDEPENDENT INTERACTIVE EXPERIENCE")
                            .font(.system(size: 8, weight: .medium, design: .monospaced))
                            .tracking(2.5)
                            .foregroundStyle(.white.opacity(0.42))
                        Spacer()
                        Text("01 / 04")
                            .font(.system(size: 9, weight: .regular, design: .monospaced))
                            .foregroundStyle(.white.opacity(0.28))
                    }
                    .padding(.top, 28)

                    Spacer(minLength: 18)

                    HStack(alignment: .center, spacing: 12) {
                        Rectangle().fill(Color(red: 0.36, green: 0.72, blue: 0.66)).frame(width: 2, height: 74)
                        VStack(alignment: .leading, spacing: 4) {
                            Text("YŌHAKU")
                                .font(.system(size: min(62, proxy.size.width * 0.105), weight: .ultraLight, design: .rounded))
                                .tracking(9)
                                .foregroundStyle(.white.opacity(0.94))
                            Text("余白")
                                .font(.system(size: 14, weight: .light, design: .serif))
                                .tracking(8)
                                .foregroundStyle(Color(red: 0.47, green: 0.75, blue: 0.69).opacity(0.86))
                        }
                    }

                    Text("SOME PLACES REMEMBER YOU.")
                        .font(.system(size: 9, weight: .medium, design: .monospaced))
                        .tracking(3.2)
                        .foregroundStyle(.white.opacity(0.42))
                        .padding(.leading, 14)
                        .padding(.top, 17)

                    Spacer(minLength: 30)

                    HStack(alignment: .bottom, spacing: 42) {
                        VStack(alignment: .leading, spacing: 13) {
                            if store.hasSave {
                                menuButton("ПРОДОЛЖИТЬ", detail: store.formattedPlaytime, primary: true) {
                                    store.continueGame()
                                }
                            }
                            menuButton("НОВАЯ ИГРА", detail: "Начать с чистого листа", primary: !store.hasSave) {
                                showDifficulty.toggle()
                            }
                            if showDifficulty {
                                VStack(alignment: .leading, spacing: 8) {
                                    Text("ВЫБЕРИТЕ РЕЖИМ")
                                        .font(.system(size: 8, weight: .semibold, design: .monospaced))
                                        .tracking(2.1)
                                        .foregroundStyle(.white.opacity(0.48))
                                    HStack(spacing: 7) {
                                        ForEach(Difficulty.allCases) { mode in
                                            Button { selectedDifficulty = mode } label: {
                                                Text(mode.title.uppercased())
                                                    .font(.system(size: 8, weight: .semibold, design: .monospaced))
                                                    .tracking(0.7)
                                                    .foregroundStyle(selectedDifficulty == mode ? Color.black : Color.white.opacity(0.72))
                                                    .padding(.horizontal, 10)
                                                    .padding(.vertical, 9)
                                                    .background(selectedDifficulty == mode ? Color(red: 0.55, green: 0.81, blue: 0.74) : Color.white.opacity(0.06), in: Capsule())
                                                    .overlay(Capsule().stroke(.white.opacity(selectedDifficulty == mode ? 0 : 0.18), lineWidth: 1))
                                            }
                                            .buttonStyle(.plain)
                                        }
                                    }
                                    Text(selectedDifficulty.subtitle)
                                        .font(.system(size: 10, weight: .regular))
                                        .foregroundStyle(.white.opacity(0.46))
                                        .fixedSize(horizontal: false, vertical: true)
                                    Button {
                                        store.startNewGame(selectedDifficulty)
                                    } label: {
                                        HStack(spacing: 10) {
                                            Text("ВОЙТИ")
                                            Image(systemName: "arrow.right")
                                        }
                                        .font(.system(size: 10, weight: .bold, design: .monospaced))
                                        .tracking(2)
                                        .foregroundStyle(Color(red: 0.03, green: 0.07, blue: 0.07))
                                        .padding(.horizontal, 20)
                                        .padding(.vertical, 12)
                                        .background(Color(red: 0.55, green: 0.81, blue: 0.74), in: Capsule())
                                    }
                                    .buttonStyle(.plain)
                                    .padding(.top, 3)
                                }
                                .padding(.leading, 12)
                                .transition(.move(edge: .top).combined(with: .opacity))
                            }
                            menuButton("НАСТРОЙКИ", detail: "Управление и параметры", primary: false) {
                                store.screen = .settings
                            }
                        }
                        .frame(maxWidth: 310, alignment: .leading)

                        Spacer(minLength: 0)

                        VStack(alignment: .trailing, spacing: 8) {
                            Text("NO MAP.\nNO PROMISES.\nNO WAY BACK.")
                                .font(.system(size: 9, weight: .regular, design: .monospaced))
                                .tracking(1.6)
                                .lineSpacing(5)
                                .multilineTextAlignment(.trailing)
                                .foregroundStyle(.white.opacity(0.28))
                            Rectangle().fill(.white.opacity(0.18)).frame(width: 72, height: 1)
                        }
                    }

                    Spacer(minLength: 26)
                    HStack {
                        Text("YŌHAKU  /  v1.0")
                        Spacer()
                        Text("DESIGNED FOR iPHONE")
                    }
                    .font(.system(size: 8, weight: .medium, design: .monospaced))
                    .tracking(1.8)
                    .foregroundStyle(.white.opacity(0.27))
                    .padding(.bottom, 24)
                }
                .padding(.horizontal, max(28, proxy.size.width * 0.075))
            }
        }
    }

    private func menuButton(_ title: String, detail: String, primary: Bool, action: @escaping () -> Void) -> some View {
        Button(action: action) {
            HStack(spacing: 14) {
                Rectangle().fill(primary ? Color(red: 0.42, green: 0.79, blue: 0.71) : .white.opacity(0.2)).frame(width: 2, height: 32)
                VStack(alignment: .leading, spacing: 4) {
                    Text(title)
                        .font(.system(size: 11, weight: .semibold, design: .monospaced))
                        .tracking(2.2)
                        .foregroundStyle(primary ? .white : .white.opacity(0.78))
                    Text(detail)
                        .font(.system(size: 9, weight: .regular))
                        .foregroundStyle(.white.opacity(0.36))
                }
                Spacer(minLength: 10)
                Image(systemName: "arrow.up.right")
                    .font(.system(size: 10, weight: .light))
                    .foregroundStyle(.white.opacity(primary ? 0.75 : 0.28))
            }
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
    }
}

private struct MenuAtmosphere: View {
    var body: some View {
        GeometryReader { proxy in
            ZStack {
                LinearGradient(colors: [Color(red: 0.035, green: 0.055, blue: 0.06), Color(red: 0.012, green: 0.016, blue: 0.019), Color(red: 0.018, green: 0.032, blue: 0.034)], startPoint: .topLeading, endPoint: .bottomTrailing)
                RadialGradient(colors: [Color(red: 0.12, green: 0.28, blue: 0.26).opacity(0.24), .clear], center: .init(x: 0.78, y: 0.48), startRadius: 4, endRadius: proxy.size.width * 0.66)
                Canvas { context, size in
                    for index in 0..<18 {
                        let x = CGFloat(index) * size.width / 17
                        var path = Path()
                        path.move(to: CGPoint(x: x, y: 0))
                        path.addLine(to: CGPoint(x: x, y: size.height))
                        context.stroke(path, with: .color(.white.opacity(index % 3 == 0 ? 0.035 : 0.014)), lineWidth: 1)
                    }
                    for index in 0..<10 {
                        let y = CGFloat(index) * size.height / 9
                        var path = Path()
                        path.move(to: CGPoint(x: 0, y: y))
                        path.addLine(to: CGPoint(x: size.width, y: y))
                        context.stroke(path, with: .color(.white.opacity(0.018)), lineWidth: 1)
                    }
                    let rect = CGRect(x: size.width * 0.68, y: size.height * 0.18, width: size.width * 0.19, height: size.height * 0.64)
                    context.stroke(Path(rect), with: .color(Color(red: 0.45, green: 0.8, blue: 0.73).opacity(0.08)), lineWidth: 1)
                }
                LinearGradient(colors: [.black.opacity(0.1), .clear, .black.opacity(0.38)], startPoint: .top, endPoint: .bottom)
            }
            .ignoresSafeArea()
        }
    }
}

private struct PausePanel: View {
    let onResume: () -> Void
    let onJournal: () -> Void
    let onSettings: () -> Void
    let onMenu: () -> Void

    var body: some View {
        OverlayPanel {
            VStack(alignment: .leading, spacing: 18) {
                Text("ПАУЗА")
                    .font(.system(size: 27, weight: .ultraLight, design: .rounded))
                    .tracking(6)
                    .foregroundStyle(.white)
                Rectangle().fill(Color(red: 0.4, green: 0.75, blue: 0.68)).frame(width: 55, height: 1)
                panelButton("ПРОДОЛЖИТЬ", icon: "play.fill", action: onResume)
                panelButton("ЗАПИСИ", icon: "doc.text", action: onJournal)
                panelButton("НАСТРОЙКИ", icon: "slider.horizontal.3", action: onSettings)
                panelButton("В ГЛАВНОЕ МЕНЮ", icon: "house", action: onMenu)
            }
            .frame(maxWidth: 290, alignment: .leading)
        }
    }
}

private struct JournalPanel: View {
    @EnvironmentObject private var store: GameStore
    let onClose: () -> Void

    var body: some View {
        OverlayPanel {
            VStack(alignment: .leading, spacing: 14) {
                HStack {
                    Text("АРХИВ")
                        .font(.system(size: 23, weight: .ultraLight, design: .rounded))
                        .tracking(5)
                    Spacer()
                    Button(action: onClose) { Image(systemName: "xmark").font(.system(size: 13, weight: .medium)).foregroundStyle(.white.opacity(0.7)).padding(10) }
                }
                Rectangle().fill(Color(red: 0.4, green: 0.75, blue: 0.68)).frame(width: 55, height: 1)
                if let id = store.journalSelection, NarrativeArchive.entries.indices.contains(id) {
                    let entry = NarrativeArchive.entries[id]
                    Text(entry.title)
                        .font(.system(size: 10, weight: .semibold, design: .monospaced))
                        .tracking(2.2)
                        .foregroundStyle(Color(red: 0.48, green: 0.78, blue: 0.71))
                    Text(entry.body)
                        .font(.system(size: 14, weight: .regular, design: .serif))
                        .lineSpacing(6)
                        .foregroundStyle(.white.opacity(0.82))
                        .fixedSize(horizontal: false, vertical: true)
                    Spacer(minLength: 6)
                    Button("К СПИСКУ") { store.journalSelection = nil }
                        .font(.system(size: 9, weight: .semibold, design: .monospaced))
                        .tracking(1.8)
                        .foregroundStyle(Color(red: 0.53, green: 0.82, blue: 0.75))
                } else {
                    Text("СОХРАНЁННЫЕ ЗАПИСИ")
                        .font(.system(size: 9, weight: .semibold, design: .monospaced))
                        .tracking(1.8)
                        .foregroundStyle(.white.opacity(0.44))
                    ScrollView {
                        VStack(spacing: 7) {
                            ForEach(NarrativeArchive.entries.filter { store.readEntries.contains($0.id) }) { entry in
                                Button { store.journalSelection = entry.id } label: {
                                    HStack {
                                        Text(entry.title).font(.system(size: 10, weight: .medium, design: .monospaced)).tracking(1)
                                        Spacer()
                                        Image(systemName: "chevron.right").font(.system(size: 9))
                                    }
                                    .foregroundStyle(.white.opacity(0.75))
                                    .padding(12)
                                    .background(.white.opacity(0.045), in: RoundedRectangle(cornerRadius: 8))
                                }
                                .buttonStyle(.plain)
                            }
                        }
                    }
                    .frame(maxHeight: 230)
                    if store.readEntries.isEmpty {
                        Text("Пока нет сохранённых записей.")
                            .font(.system(size: 12))
                            .foregroundStyle(.white.opacity(0.42))
                    }
                }
            }
            .frame(maxWidth: 420, alignment: .leading)
        }
    }
}

private struct SettingsPanel: View {
    @EnvironmentObject private var store: GameStore
    let onBack: () -> Void

    var body: some View {
        ZStack {
            MenuAtmosphere()
            VStack(alignment: .leading, spacing: 22) {
                Button(action: onBack) {
                    Label("НАЗАД", systemImage: "chevron.left")
                        .font(.system(size: 9, weight: .semibold, design: .monospaced))
                        .tracking(1.8)
                        .foregroundStyle(.white.opacity(0.58))
                }
                Text("НАСТРОЙКИ")
                    .font(.system(size: 29, weight: .ultraLight, design: .rounded))
                    .tracking(5)
                    .foregroundStyle(.white)
                VStack(alignment: .leading, spacing: 12) {
                    Text("УРОВЕНЬ СЛОЖНОСТИ")
                        .font(.system(size: 9, weight: .semibold, design: .monospaced))
                        .tracking(2)
                        .foregroundStyle(.white.opacity(0.52))
                    ForEach(Difficulty.allCases) { mode in
                        Button { store.difficulty = mode; store.save() } label: {
                            HStack(alignment: .center) {
                                VStack(alignment: .leading, spacing: 4) {
                                    Text(mode.title.uppercased()).font(.system(size: 10, weight: .semibold, design: .monospaced)).tracking(1.2)
                                    Text(mode.subtitle).font(.system(size: 10)).foregroundStyle(.white.opacity(0.42))
                                }
                                Spacer()
                                Image(systemName: store.difficulty == mode ? "largecircle.fill.circle" : "circle")
                                    .foregroundStyle(store.difficulty == mode ? Color(red: 0.46, green: 0.8, blue: 0.72) : .white.opacity(0.3))
                            }
                            .padding(13)
                            .background(.white.opacity(store.difficulty == mode ? 0.09 : 0.035), in: RoundedRectangle(cornerRadius: 9))
                            .overlay(RoundedRectangle(cornerRadius: 9).stroke(.white.opacity(store.difficulty == mode ? 0.2 : 0.07), lineWidth: 1))
                        }
                        .buttonStyle(.plain)
                    }
                }
                VStack(alignment: .leading, spacing: 7) {
                    Text("УПРАВЛЕНИЕ")
                        .font(.system(size: 9, weight: .semibold, design: .monospaced)).tracking(2).foregroundStyle(.white.opacity(0.52))
                    Text("Левый стик — движение. Правая часть экрана — обзор. Кнопки фонаря и взаимодействия расположены справа внизу.")
                        .font(.system(size: 11)).lineSpacing(4).foregroundStyle(.white.opacity(0.56))
                }
                Spacer()
                Text("YŌHAKU  /  v1.0  /  PROCEDURAL BUILD")
                    .font(.system(size: 8, weight: .medium, design: .monospaced)).tracking(1.4).foregroundStyle(.white.opacity(0.25))
            }
            .padding(.horizontal, 32)
            .padding(.vertical, 36)
            .frame(maxWidth: 520, alignment: .leading)
        }
    }
}

private struct EndPanel: View {
    let title: String
    let subtitle: String
    let primaryTitle: String
    let primaryAction: () -> Void
    let secondaryTitle: String
    let secondaryAction: () -> Void

    var body: some View {
        OverlayPanel {
            VStack(alignment: .leading, spacing: 16) {
                Text(title)
                    .font(.system(size: 26, weight: .ultraLight, design: .rounded))
                    .tracking(4)
                    .foregroundStyle(.white)
                Text(subtitle)
                    .font(.system(size: 12, weight: .regular))
                    .lineSpacing(4)
                    .foregroundStyle(.white.opacity(0.5))
                panelButton(primaryTitle, icon: "arrow.right", action: primaryAction)
                panelButton(secondaryTitle, icon: "house", action: secondaryAction)
            }
            .frame(maxWidth: 330, alignment: .leading)
        }
    }
}

private struct OverlayPanel<Content: View>: View {
    @ViewBuilder let content: Content
    var body: some View {
        ZStack {
            Color.black.opacity(0.76).ignoresSafeArea()
            VStack { content }
                .padding(27)
                .background(Color(red: 0.035, green: 0.055, blue: 0.057).opacity(0.97), in: RoundedRectangle(cornerRadius: 15))
                .overlay(RoundedRectangle(cornerRadius: 15).stroke(.white.opacity(0.13), lineWidth: 1))
                .shadow(color: .black.opacity(0.45), radius: 32, y: 16)
        }
    }
}

private func panelButton(_ title: String, icon: String, action: @escaping () -> Void) -> some View {
    Button(action: action) {
        HStack(spacing: 12) {
            Image(systemName: icon).font(.system(size: 11, weight: .medium)).foregroundStyle(Color(red: 0.48, green: 0.78, blue: 0.71)).frame(width: 18)
            Text(title).font(.system(size: 10, weight: .semibold, design: .monospaced)).tracking(1.7)
            Spacer()
            Image(systemName: "arrow.up.right").font(.system(size: 9)).foregroundStyle(.white.opacity(0.28))
        }
        .foregroundStyle(.white.opacity(0.82))
        .padding(.vertical, 8)
        .contentShape(Rectangle())
    }
    .buttonStyle(.plain)
}

private struct SignalPuzzlePanel: View {
    @EnvironmentObject private var store: GameStore
    @State private var litPad = -1
    @State private var entered: [Int] = []
    @State private var isRevealing = true
    @State private var status = "ЗАПОМНИТЕ ПОСЛЕДОВАТЕЛЬНОСТЬ"
    @State private var solved = false

    private let symbols = ["circle.fill", "triangle.fill", "square.fill", "diamond.fill"]
    private let labels = ["I", "II", "III", "IV"]
    private let accents: [Color] = [
        Color(red: 0.41, green: 0.77, blue: 0.69),
        Color(red: 0.66, green: 0.69, blue: 0.78),
        Color(red: 0.73, green: 0.57, blue: 0.46),
        Color(red: 0.55, green: 0.69, blue: 0.72)
    ]

    private var sequence: [Int] { PuzzleCatalog.sequence(for: store.activePuzzleAct ?? 0) }

    var body: some View {
        OverlayPanel {
            VStack(spacing: 17) {
                HStack {
                    Text("СИНХРОНИЗАЦИЯ")
                        .font(.system(size: 18, weight: .ultraLight, design: .rounded))
                        .tracking(3.2)
                    Spacer()
                    Text("\(entered.count)/\(sequence.count)")
                        .font(.system(size: 10, weight: .medium, design: .monospaced))
                        .foregroundStyle(.white.opacity(0.45))
                }
                Text(status)
                    .font(.system(size: 9, weight: .semibold, design: .monospaced))
                    .tracking(1.7)
                    .foregroundStyle(Color(red: 0.5, green: 0.8, blue: 0.73))
                    .frame(maxWidth: .infinity, alignment: .leading)
                HStack(spacing: 10) {
                    ForEach(0..<4, id: \.self) { index in
                        Button { tap(index) } label: {
                            VStack(spacing: 10) {
                                Image(systemName: symbols[index])
                                    .font(.system(size: 25, weight: .ultraLight))
                                    .foregroundStyle(litPad == index ? Color.black : accents[index].opacity(0.9))
                                Text(labels[index])
                                    .font(.system(size: 8, weight: .medium, design: .monospaced))
                                    .tracking(1.2)
                                    .foregroundStyle(litPad == index ? Color.black.opacity(0.7) : .white.opacity(0.42))
                            }
                            .frame(maxWidth: .infinity)
                            .frame(height: 86)
                            .background(litPad == index ? accents[index] : Color.white.opacity(0.045), in: RoundedRectangle(cornerRadius: 10))
                            .overlay(RoundedRectangle(cornerRadius: 10).stroke(litPad == index ? accents[index] : .white.opacity(0.12), lineWidth: 1))
                        }
                        .buttonStyle(.plain)
                        .disabled(isRevealing || solved)
                    }
                }
                HStack(spacing: 10) {
                    ForEach(0..<sequence.count, id: \.self) { index in
                        Capsule()
                            .fill(index < entered.count ? Color(red: 0.48, green: 0.79, blue: 0.71) : .white.opacity(0.12))
                            .frame(height: 3)
                    }
                }
                if solved {
                    Button {
                        store.completeGatePuzzle()
                    } label: {
                        HStack(spacing: 10) {
                            Text("ПОДТВЕРДИТЬ")
                            Image(systemName: "arrow.right")
                        }
                        .font(.system(size: 10, weight: .bold, design: .monospaced))
                        .tracking(1.8)
                        .foregroundStyle(.black)
                        .padding(.horizontal, 22)
                        .padding(.vertical, 12)
                        .background(Color(red: 0.53, green: 0.81, blue: 0.74), in: Capsule())
                    }
                    .buttonStyle(.plain)
                } else if !isRevealing && !entered.isEmpty && entered.count < sequence.count {
                    Text("СИГНАЛ ПРИНЯТ ЧАСТИЧНО")
                        .font(.system(size: 8, weight: .medium, design: .monospaced))
                        .foregroundStyle(.white.opacity(0.34))
                }
                HStack(spacing: 22) {
                    Button {
                        entered = []
                        solved = false
                        Task { await revealSequence() }
                    } label: {
                        Text("ПОВТОРИТЬ СИГНАЛ")
                            .font(.system(size: 8, weight: .medium, design: .monospaced))
                            .tracking(1.4)
                            .foregroundStyle(.white.opacity(0.43))
                    }
                    .buttonStyle(.plain)
                    .disabled(isRevealing || solved)
                    Button {
                        store.activePuzzleAct = nil
                        store.screen = .playing
                    } label: {
                        Text("ЗАКРЫТЬ")
                            .font(.system(size: 8, weight: .medium, design: .monospaced))
                            .tracking(1.4)
                            .foregroundStyle(.white.opacity(0.43))
                    }
                    .buttonStyle(.plain)
                    .disabled(isRevealing || solved)
                }
            }
            .frame(maxWidth: 430)
            .onAppear { Task { await revealSequence() } }
        }
    }

    private func tap(_ index: Int) {
        guard !isRevealing, !solved else { return }
        AudioDirector.shared.playPickup()
        let expected = sequence[entered.count]
        if index != expected {
            entered = []
            status = "ОШИБКА. ПОВТОРИТЕ ПОСЛЕДОВАТЕЛЬНОСТЬ"
            return
        }
        entered.append(index)
        if entered.count == sequence.count {
            solved = true
            status = "СИГНАЛ СИНХРОНИЗИРОВАН"
            AudioDirector.shared.playUnlock()
        } else {
            status = "ПРОДОЛЖАЙТЕ"
        }
    }

    @MainActor
    private func revealSequence() async {
        isRevealing = true
        status = "ЗАПОМНИТЕ ПОСЛЕДОВАТЕЛЬНОСТЬ"
        for item in sequence {
            litPad = item
            try? await Task.sleep(nanoseconds: 520_000_000)
            litPad = -1
            try? await Task.sleep(nanoseconds: 230_000_000)
        }
        isRevealing = false
        status = "ПОВТОРИТЕ ИМПУЛЬСЫ"
    }
}
