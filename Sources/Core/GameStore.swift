import Foundation
import SwiftUI
import Combine

enum AppScreen: Equatable {
    case menu, playing, paused, journal, puzzle, settings, gameOver, ending
}

enum Difficulty: String, CaseIterable, Identifiable, Codable {
    case story, normal, hard
    var id: String { rawValue }
    var title: String {
        switch self {
        case .story: return "История"
        case .normal: return "Обычная"
        case .hard: return "Тревожная"
        }
    }
    var subtitle: String {
        switch self {
        case .story: return "Меньше угроз, больше пространства для исследования"
        case .normal: return "Баланс исследования и выживания"
        case .hard: return "Опасность быстрее замечает тебя и не отступает"
        }
    }
    var enemySpeed: Float {
        switch self { case .story: return 1.05; case .normal: return 1.42; case .hard: return 1.9 }
    }
    var damage: Double {
        switch self { case .story: return 7; case .normal: return 12; case .hard: return 18 }
    }
    var batteryDrain: Double {
        switch self { case .story: return 0.6; case .normal: return 0.85; case .hard: return 1.15 }
    }
}

private struct SaveData: Codable {
    var difficulty: Difficulty
    var room: Int
    var health: Double
    var battery: Double
    var foundFragments: [Int]
    var readEntries: [Int]
    var unlockedActs: [Int]
    var elapsedSeconds: Double
}

final class GameStore: ObservableObject {
    @Published var screen: AppScreen = .menu
    @Published var difficulty: Difficulty = .normal
    @Published var currentRoom: Int = 0
    @Published var health: Double = 100
    @Published var battery: Double = 100
    @Published var foundFragments: Set<Int> = []
    @Published var readEntries: Set<Int> = []
    @Published var unlockedActs: Set<Int> = []
    @Published var message: String = ""
    @Published var objective: String = "Осмотритесь"
    @Published var showMessage: Bool = false
    @Published var playtime: Double = 0
    @Published var hasSave: Bool = false
    @Published var journalSelection: Int? = nil
    @Published var activePuzzleAct: Int? = nil
    private var journalReturnScreen: AppScreen = .playing

    let engine: GameEngine
    private var messageTask: Task<Void, Never>?
    private let saveKey = "yohaku.save.v1"

    init() {
        if let data = UserDefaults.standard.data(forKey: saveKey),
           let save = try? JSONDecoder().decode(SaveData.self, from: data) {
            difficulty = save.difficulty
            currentRoom = save.room
            health = save.health
            battery = save.battery
            foundFragments = Set(save.foundFragments)
            readEntries = Set(save.readEntries)
            unlockedActs = Set(save.unlockedActs)
            playtime = save.elapsedSeconds
            hasSave = true
        }
        engine = GameEngine(store: nil)
        engine.attach(store: self)
        refreshObjective()
    }

    var currentAct: Int { min(3, max(0, currentRoom / 8)) }
    var fragmentsInCurrentAct: Int {
        let lower = currentAct * 8
        return foundFragments.filter { $0 >= lower && $0 < lower + 8 }.count
    }
    var totalJournalEntries: Int { NarrativeArchive.entries.count }
    var formattedPlaytime: String {
        let minutes = Int(playtime / 60)
        return String(format: "%02d:%02d", minutes / 60, minutes % 60)
    }

    func startNewGame(_ selectedDifficulty: Difficulty) {
        difficulty = selectedDifficulty
        currentRoom = 0
        health = 100
        battery = 100
        foundFragments = []
        readEntries = []
        unlockedActs = []
        playtime = 0
        message = ""
        engine.rebuildWorld()
        AudioDirector.shared.start()
        screen = .playing
        refreshObjective()
        save()
        announce("Путь начинается.")
    }

    func continueGame() {
        if currentRoom >= 32 { screen = .ending; return }
        engine.rebuildWorld()
        AudioDirector.shared.start()
        screen = .playing
        refreshObjective()
    }

    func pause() {
        guard screen == .playing else { return }
        screen = .paused
        AudioDirector.shared.stop()
        save()
    }

    func resume() { screen = .playing; AudioDirector.shared.start() }

    func returnToMenu() {
        save()
        AudioDirector.shared.stop()
        screen = .menu
    }

    func refreshObjective() {
        if currentRoom >= 32 {
            objective = "Больше нечего искать."
        } else if unlockedActs.contains(currentAct) {
            objective = "Продолжайте путь."
        } else {
            objective = "Найдите следы: \(fragmentsInCurrentAct)/3"
        }
    }

    func collectFragment(_ id: Int) {
        guard !foundFragments.contains(id) else { return }
        foundFragments.insert(id)
        refreshObjective()
        announce("Найден фрагмент. \(fragmentsInCurrentAct)/3")
        AudioDirector.shared.playPickup()
        save()
    }

    func readEntry(_ id: Int) {
        guard NarrativeArchive.entries.indices.contains(id) else { return }
        readEntries.insert(id)
        journalSelection = id
        journalReturnScreen = screen
        screen = .journal
        save()
    }

    func openJournal() {
        journalReturnScreen = screen
        journalSelection = nil
        screen = .journal
    }

    func closeJournal() {
        journalSelection = nil
        screen = journalReturnScreen
    }

    func beginGatePuzzle(_ act: Int) {
        guard act == currentAct else { return }
        guard fragmentsInCurrentAct >= 3 else {
            announce("Не хватает найденных следов.")
            AudioDirector.shared.playFailure()
            return
        }
        activePuzzleAct = act
        screen = .puzzle
    }

    func completeGatePuzzle() {
        guard let act = activePuzzleAct, unlockAct(act) else { return }
        activePuzzleAct = nil
        engine.openGate(act)
    }

    private func unlockAct(_ act: Int) -> Bool {
        guard act == currentAct, fragmentsInCurrentAct >= 3 else { return false }
        unlockedActs.insert(act)
        if act == 3 {
            currentRoom = 32
            screen = .ending
            announce("Запись завершена.")
        } else {
            currentRoom = (act + 1) * 8
            screen = .playing
            announce("Проход открыт.")
            refreshObjective()
        }
        save()
        AudioDirector.shared.playUnlock()
        return true
    }

    func updateRoom(_ room: Int) {
        let clamped = min(31, max(0, room))
        guard clamped > currentRoom else { return }
        currentRoom = clamped
        refreshObjective()
        save()
    }

    func restoreBattery(_ amount: Double) {
        battery = min(100, battery + amount)
        announce("Заряд фонаря восстановлен.")
        save()
    }

    func restoreHealth(_ amount: Double) {
        health = min(100, health + amount)
        announce("Самочувствие улучшилось.")
        save()
    }

    func applyDamage(_ amount: Double) {
        health = max(0, health - amount)
        AudioDirector.shared.playHit()
        if health <= 0 {
            screen = .gameOver
            save()
        }
    }

    func drainBattery(_ amount: Double) {
        battery = max(0, battery - amount)
    }

    func addPlaytime(_ seconds: Double) {
        guard screen == .playing else { return }
        playtime += seconds
    }

    func announce(_ text: String) {
        messageTask?.cancel()
        message = text
        showMessage = true
        messageTask = Task { @MainActor [weak self] in
            try? await Task.sleep(nanoseconds: 2_500_000_000)
            guard !Task.isCancelled else { return }
            self?.showMessage = false
        }
    }

    func save() {
        let data = SaveData(
            difficulty: difficulty,
            room: currentRoom,
            health: health,
            battery: battery,
            foundFragments: foundFragments.sorted(),
            readEntries: readEntries.sorted(),
            unlockedActs: unlockedActs.sorted(),
            elapsedSeconds: playtime
        )
        if let encoded = try? JSONEncoder().encode(data) {
            UserDefaults.standard.set(encoded, forKey: saveKey)
            hasSave = true
        }
    }
}
