import SwiftUI
import SceneKit
import UIKit

struct SceneHostView: UIViewRepresentable {
    @ObservedObject var store: GameStore

    func makeUIView(context: Context) -> SCNView {
        let view = SCNView(frame: .zero)
        view.scene = store.engine.scene
        view.pointOfView = store.engine.pointOfView
        view.delegate = store.engine
        view.backgroundColor = UIColor.black
        view.isPlaying = true
        view.rendersContinuously = true
        view.preferredFramesPerSecond = 60
        view.antialiasingMode = .multisampling2X
        view.autoenablesDefaultLighting = false
        view.allowsCameraControl = false
        view.isJitteringEnabled = true
        view.contentMode = .scaleAspectFill
        return view
    }

    func updateUIView(_ uiView: SCNView, context: Context) {
        if uiView.scene !== store.engine.scene {
            uiView.scene = store.engine.scene
            uiView.pointOfView = store.engine.pointOfView
        }
        uiView.isPlaying = true
    }
}
