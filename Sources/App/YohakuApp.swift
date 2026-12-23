import SwiftUI

@main
struct YohakuApp: App {
    @StateObject private var store = GameStore()

    var body: some Scene {
        WindowGroup {
            ContentView()
                .environmentObject(store)
                .preferredColorScheme(.dark)
                .statusBarHidden(store.screen == .playing || store.screen == .paused)
        }
    }
}
