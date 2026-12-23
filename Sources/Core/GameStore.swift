import Foundation
import SwiftUI
import Combine

enum GameScreen: Equatable {
    case menu, playing, paused, settings, gameOver, ending
}

enum Difficulty: String, CaseIterable, Identifiable, Codable {
    case story, normal, nightmare
    var id: String { rawValue }
    var title: String {
        switch self {
        case .story: return "ИСТОРИЯ"
        case .normal: return "ОБЫЧНАЯ"
        case .nightmare: return "КОШМАР"
        }
    }
    var subtitle: String {
        switch self {
        case .story: return "Больше времени на исследование"
        case .normal: return "Баланс холода и угрозы"
        case .nightmare: return "Мороз сильнее, существо агрессивнее"
        }
    }
    var coldMultiplier: Double {
        switch self { case .story: return 0.72; case .normal: return 1.0; case .nightmare: return 1.28 }
    }
    var enemySpeed: Float {
        switch self { case .story: return 0.78; case .normal: return 1.0; case .nightmare: return 1.3 }
    }
}

final class GameStore: ObservableObject {
    @Published var screen: GameScreen = .menu
    @Published var difficulty: Difficulty = .normal
    @Published var objective = "ДОБЕРИТЕСЬ ДО СТАНЦИИ"
    @Published var message = ""
    @Published var showMessage = false
    @Published var bodyTemperature = 36.8
    @Published var battery = 100.0
    @Published var health = 100.0
    @Published var fuses = 0
    @Published var generatorOnline = false
    @Published var heaterOn = false
    @Published var radioContacted = false
    @Published var isInteracting = false
    @Published var interactionTitle = ""
    @Published var interactionProgress = 0.0
    @Published var coldBlur = 0.0
    @Published var eyelidProgress = 0.0
    @Published var elapsedTime = 0.0
    @Published var hasSave = false
    @Published var sensitivity = 1.15
    @Published var joystickSize = 1.0
    @Published var invertLook = false
    @Published var soundEnabled = true
    @Published var settingsReturn: GameScreen = .menu

    let engine: GameEngine
    private var messageTask: Task<Void, Never>?
    private let saveKey = "yohaku.station.save.v2"

    init() {
        sensitivity = UserDefaults.standard.object(forKey: "yohaku.look.sensitivity") as? Double ?? 1.15
        joystickSize = UserDefaults.standard.object(forKey: "yohaku.joystick.size") as? Double ?? 1.0
        invertLook = UserDefaults.standard.bool(forKey: "yohaku.look.invert")
        soundEnabled = UserDefaults.standard.object(forKey: "yohaku.sound.enabled") as? Bool ?? true
        if let data = UserDefaults.standard.data(forKey: saveKey),
           let saved = try? JSONDecoder().decode(Save.self, from: data) {
            difficulty = saved.difficulty
            bodyTemperature = saved.temperature
            battery = saved.battery
            health = saved.health
            fuses = saved.fuses
            generatorOnline = saved.generatorOnline
            radioContacted = saved.radioContacted
            heaterOn = saved.heaterOn
            elapsedTime = saved.elapsedTime
            hasSave = true
        }
        engine = GameEngine(store: nil)
        engine.attach(store: self)
        refreshObjective()
    }

    var formattedTime: String {
        let seconds = Int(elapsedTime)
        return String(format: "%02d:%02d", seconds / 60, seconds % 60)
    }

    var coldSeverity: Double {
        min(1, max(0, (36.8 - bodyTemperature) / 5.2))
    }

    func startNewGame(_ selected: Difficulty) {
        difficulty = selected
        bodyTemperature = 36.8
        battery = 100
        health = 100
        fuses = 0
        generatorOnline = false
        heaterOn = false
        radioContacted = false
        elapsedTime = 0
        coldBlur = 0
        eyelidProgress = 0
        isInteracting = false
        engine.rebuildWorld()
        screen = .playing
        AudioDirector.shared.start()
        refreshObjective()
        save()
        announce("Ветер почти заглушает радиопередачу. Найдите вход.")
    }

    func continueGame() {
        engine.rebuildWorld()
        screen = .playing
        AudioDirector.shared.start()
        refreshObjective()
    }

    func pause() {
        guard screen == .playing else { return }
        screen = .paused
        isInteracting = false
        AudioDirector.shared.stop()
        save()
    }

    func resume() {
        screen = .playing
        AudioDirector.shared.start()
    }

    func showSettings(from origin: GameScreen) {
        settingsReturn = origin
        screen = .settings
    }

    func closeSettings() {
        screen = settingsReturn
    }

    func returnToMenu() {
        save()
        isInteracting = false
        AudioDirector.shared.stop()
        screen = .menu
    }

    func refreshObjective() {
        if radioContacted {
            objective = "ДОЖДИТЕСЬ ЭВАКУАЦИИ"
        } else if generatorOnline {
            objective = "ВЫЙДИТЕ НА СВЯЗЬ С ДИСПЕТЧЕРОМ"
        } else if fuses >= 2 {
            objective = "ЗАПУСТИТЕ РЕЗЕРВНЫЙ ГЕНЕРАТОР"
        } else {
            objective = "НАЙДИТЕ ПРЕДОХРАНИТЕЛИ: \(fuses)/2"
        }
    }

    func collectFuse() {
        guard fuses < 2 else { return }
        fuses += 1
        refreshObjective()
        announce("Предохранитель найден. \(fuses)/2")
        AudioDirector.shared.playPickup()
        save()
    }

    func beginInteraction(_ title: String) {
        isInteracting = true
        interactionTitle = title
        interactionProgress = 0
    }

    func updateInteraction(_ progress: Double) {
        interactionProgress = min(1, max(0, progress))
    }

    func finishInteraction(kind: InteractableKind) {
        isInteracting = false
        interactionProgress = 1
        switch kind {
        case .generator:
            generatorOnline = true
            battery = min(100, battery + 8)
            announce("Генератор запущен. Внутренние системы оживают.")
            AudioDirector.shared.playPowerOn()
        case .radio:
            radioContacted = true
            announce("Сигнал принят. Ответа пока нет.")
            AudioDirector.shared.playRadioBurst()
        case .heater:
            heaterOn = true
            announce("Нагреватель работает. Оставайтесь рядом, чтобы согреться.")
            AudioDirector.shared.playPowerOn()
        case .fuse:
            break
        }
        refreshObjective()
        save()
    }

    func cancelInteraction() {
        isInteracting = false
        interactionProgress = 0
        engine.cancelInteraction()
    }

    func updateSurvival(temperature: Double, battery: Double, health: Double,
                        blur: Double, eyelids: Double, elapsed: Double) {
        bodyTemperature = temperature
        self.battery = battery
        self.health = health
        coldBlur = blur
        eyelidProgress = eyelids
        elapsedTime += elapsed
        if Int(elapsedTime) % 8 == 0 { save() }
    }

    func announce(_ text: String) {
        messageTask?.cancel()
        message = text
        showMessage = true
        messageTask = Task { @MainActor [weak self] in
            try? await Task.sleep(nanoseconds: 2_700_000_000)
            guard !Task.isCancelled else { return }
            self?.showMessage = false
        }
    }

    func applyDamage(_ amount: Double) {
        health = max(0, health - amount)
        AudioDirector.shared.playHit()
        if health <= 0 {
            screen = .gameOver
            save()
        }
    }

    func coldCollapseFinished() {
        screen = .gameOver
        save()
    }

    func completeEnding() {
        screen = .ending
        save()
    }

    func save() {
        let state = Save(difficulty: difficulty, temperature: bodyTemperature, battery: battery,
                         health: health, fuses: fuses, generatorOnline: generatorOnline,
                         radioContacted: radioContacted, heaterOn: heaterOn, elapsedTime: elapsedTime)
        if let data = try? JSONEncoder().encode(state) {
            UserDefaults.standard.set(data, forKey: saveKey)
            hasSave = true
        }
        UserDefaults.standard.set(sensitivity, forKey: "yohaku.look.sensitivity")
        UserDefaults.standard.set(joystickSize, forKey: "yohaku.joystick.size")
        UserDefaults.standard.set(invertLook, forKey: "yohaku.look.invert")
        UserDefaults.standard.set(soundEnabled, forKey: "yohaku.sound.enabled")
    }

    private struct Save: Codable {
        var difficulty: Difficulty
        var temperature: Double
        var battery: Double
        var health: Double
        var fuses: Int
        var generatorOnline: Bool
        var radioContacted: Bool
        var heaterOn: Bool
        var elapsedTime: Double
    }
}
