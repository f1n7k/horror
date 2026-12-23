import AVFoundation
import Foundation

final class AudioDirector {
    static let shared = AudioDirector()

    private let audioEngine = AVAudioEngine()
    private let tonePlayer = AVAudioPlayerNode()
    private let format = AVAudioFormat(standardFormatWithSampleRate: 44_100, channels: 1)!
    private var ambientNode: AVAudioSourceNode?
    private var phase: Double = 0
    private var isConfigured = false

    private init() {
        configure()
    }

    private func configure() {
        guard !isConfigured else { return }
        isConfigured = true
        audioEngine.attach(tonePlayer)
        audioEngine.connect(tonePlayer, to: audioEngine.mainMixerNode, format: format)

        let ambient = AVAudioSourceNode(format: format) { [weak self] _, _, frameCount, audioBufferList -> OSStatus in
            guard let self else { return noErr }
            let buffers = UnsafeMutableAudioBufferListPointer(audioBufferList)
            guard let data = buffers.first?.mData?.assumingMemoryBound(to: Float.self) else { return noErr }
            for index in 0..<Int(frameCount) {
                let a = sin(self.phase) * 0.012
                let b = sin(self.phase * 0.493 + 0.8) * 0.008
                let c = sin(self.phase * 1.731 + 2.1) * 0.003
                data[index] = Float(a + b + c)
                self.phase += 2 * .pi * 42 / 44_100
                if self.phase > 2 * .pi { self.phase -= 2 * .pi }
            }
            return noErr
        }
        ambientNode = ambient
        audioEngine.attach(ambient)
        audioEngine.connect(ambient, to: audioEngine.mainMixerNode, format: format)
        audioEngine.mainMixerNode.outputVolume = 0.72
    }

    func start() {
        guard !audioEngine.isRunning else { return }
        do {
            try AVAudioSession.sharedInstance().setCategory(.playback, mode: .default, options: [.mixWithOthers])
            try AVAudioSession.sharedInstance().setActive(true)
            try audioEngine.start()
        } catch {
            // The game remains playable when audio is unavailable or muted by the system.
        }
    }

    func stop() {
        guard audioEngine.isRunning else { return }
        audioEngine.pause()
    }

    func playPickup() { playTone([660, 880], duration: 0.24, amplitude: 0.15) }
    func playUnlock() { playTone([330, 440, 554], duration: 0.55, amplitude: 0.18) }
    func playFailure() { playTone([150, 112], duration: 0.32, amplitude: 0.16) }
    func playHit() { playTone([74, 58], duration: 0.22, amplitude: 0.2) }
    func playFootstep() { playTone([62, 92], duration: 0.075, amplitude: 0.035) }

    private func playTone(_ frequencies: [Double], duration: Double, amplitude: Double) {
        start()
        let frames = AVAudioFrameCount(max(1, Int(format.sampleRate * duration)))
        guard let buffer = AVAudioPCMBuffer(pcmFormat: format, frameCapacity: frames),
              let samples = buffer.floatChannelData?[0] else { return }
        buffer.frameLength = frames
        let sampleRate = format.sampleRate
        for frame in 0..<Int(frames) {
            let t = Double(frame) / sampleRate
            let fadeIn = min(1, t / 0.018)
            let fadeOut = min(1, (duration - t) / 0.055)
            let envelope = max(0, min(fadeIn, fadeOut))
            var value = 0.0
            for (index, frequency) in frequencies.enumerated() {
                value += sin(2 * .pi * frequency * t) / Double(max(1, frequencies.count))
                value += sin(2 * .pi * frequency * 0.503 * t + Double(index)) * 0.12
            }
            samples[frame] = Float(value * amplitude * envelope)
        }
        tonePlayer.scheduleBuffer(buffer, at: nil, options: [])
        if !tonePlayer.isPlaying { tonePlayer.play() }
    }
}
