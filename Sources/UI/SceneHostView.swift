import SwiftUI
import SceneKit

struct SceneHostView: UIViewRepresentable {
    let engine: GameEngine

    func makeUIView(context: Context) -> SCNView {
        let view = SCNView()
        view.scene = engine.scene
        view.pointOfView = engine.pointOfView
        view.delegate = engine
        view.isPlaying = true
        view.allowsCameraControl = false
        view.backgroundColor = UIColor(red: 0.008, green: 0.015, blue: 0.022, alpha: 1)
        view.antialiasingMode = .multisampling4X
        view.preferredFramesPerSecond = 60
        view.rendersContinuously = true
        view.isJitteringEnabled = true
        view.contentMode = .scaleToFill
        return view
    }

    func updateUIView(_ uiView: SCNView, context: Context) {
        if uiView.scene !== engine.scene {
            uiView.scene = engine.scene
            uiView.pointOfView = engine.pointOfView
        }
    }
}
