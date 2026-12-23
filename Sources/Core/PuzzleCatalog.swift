import Foundation

enum PuzzleCatalog {
    // Four authored signal patterns; the player observes the pulse, then reproduces it.
    static let patterns: [[Int]] = [
        [0, 2, 1, 3],
        [2, 0, 3, 1, 2],
        [1, 3, 0, 2, 1],
        [3, 1, 2, 0, 3, 2]
    ]

    static func sequence(for act: Int) -> [Int] {
        patterns[min(patterns.count - 1, max(0, act))]
    }
}
