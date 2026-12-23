import AVFoundation
import Foundation

final class AudioDirector {
    static let shared = AudioDirector()
    private let engine = AVAudioEngine()
    private let tones = AVAudioPlayerNode()
    private let format = AVAudioFormat(standardFormatWithSampleRate: 44_100, channels: 1)!
    private var windNode: AVAudioSourceNode?
    private var phase = 0.0
    private var configured = false
    private var muted = false

    private init() { configure() }

    private func configure() {
        guard !configured else { return }
        configured = true
        engine.attach(tones)
        engine.connect(tones, to: engine.mainMixerNode, format: format)
        let wind = AVAudioSourceNode(format: format) { [weak self] _, _, count, list -> OSStatus in
            guard let self else { return noErr }
            let buffers = UnsafeMutableAudioBufferListPointer(list)
            guard let samples = buffers.first?.mData?.assumingMemoryBound(to: Float.self) else { return noErr }
            for i in 0..<Int(count) {
                let t = self.phase
                let low = sin(t) * 0.018 + sin(t * 0.47 + 1.2) * 0.013 + sin(t * 1.71) * 0.004
                let pulse = sin(t * 0.11) * 0.5 + 0.5
                let grit = sin(t * 15.7) * sin(t * 0.37) * 0.002
                samples[i] = Float((low * (0.75 + pulse * 0.25) + grit) * (self.muted ? 0 : 1))
                self.phase += 2 * .pi * 39 / 44_100
                if self.phase > 2 * .pi { self.phase -= 2 * .pi }
            }
            return noErr
        }
        windNode = wind
        engine.attach(wind)
        engine.connect(wind, to: engine.mainMixerNode, format: format)
        engine.mainMixerNode.outputVolume = 0.78
    }

    func setMuted(_ value: Bool) { muted = value; engine.mainMixerNode.outputVolume = value ? 0 : 0.78 }

    func start() {
        guard !engine.isRunning else { return }
        do {
            try AVAudioSession.sharedInstance().setCategory(.ambient, mode: .moviePlayback, options: [.mixWithOthers])
            try AVAudioSession.sharedInstance().setActive(true)
            try engine.start()
        } catch { }
    }

    func stop() { if engine.isRunning { engine.pause() } }

    func playPickup() { tone([880, 1174, 1760], duration: 0.18, volume: 0.13) }
    func playHit() { tone([58, 44, 37], duration: 0.42, volume: 0.28, noise: true) }
    func playFootstep() { tone([74, 92], duration: 0.09, volume: 0.045, noise: true) }
    func playPowerOn() { tone([42, 48, 61, 93], duration: 1.2, volume: 0.20, noise: true) }
    func playRadioBurst() { tone([270, 310, 420, 680, 230], duration: 1.5, volume: 0.18, noise: true) }
    func playScare() { tone([34, 41, 54, 72], duration: 0.85, volume: 0.34, noise: true) }

    private func tone(_ frequencies: [Double], duration: Double, volume: Double, noise: Bool = false) {
        guard !muted else { return }
        start()
        let frames = AVAudioFrameCount(max(1, Int(format.sampleRate * duration)))
        guard let buffer = AVAudioPCMBuffer(pcmFormat: format, frameCapacity: frames),
              let samples = buffer.floatChannelData?[0] else { return }
        buffer.frameLength = frames
        for i in 0..<Int(frames) {
            let time = Double(i) / format.sampleRate
            let fadeIn = min(1, time / 0.025)
            let fadeOut = min(1, (duration - time) / 0.18)
            let envelope = max(0, min(fadeIn, fadeOut))
            var value = 0.0
            for (index, frequency) in frequencies.enumerated() {
                value += sin(2 * .pi * frequency * time + Double(index) * 0.6) / Double(frequencies.count)
                value += sin(2 * .pi * frequency * 0.503 * time + Double(index)) * 0.12
            }
            if noise {
                let grit = sin(Double(i * 7919) * 0.017) * sin(Double(i) * 0.071)
                value = value * 0.78 + grit * 0.22
            }
            samples[i] = Float(value * volume * envelope)
        }
        tones.scheduleBuffer(buffer, at: nil, options: [])
        if !tones.isPlaying { tones.play() }
    }
}
