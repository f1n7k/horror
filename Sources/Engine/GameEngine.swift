import Foundation
import SceneKit
import UIKit
import QuartzCore

final class GameEngine: NSObject, SCNSceneRendererDelegate {
    let scene = SCNScene()
    private weak var store: GameStore?
    private let cameraNode = SCNNode()
    var pointOfView: SCNNode { cameraNode }
    private let flashlightNode = SCNNode()
    private var interactables: [WorldInteractable] = []
    private var movement = CGPoint.zero
    private var sprinting = false
    private var lastReportedRoom = -1
    private var yaw: Float = -.pi / 2
    private var pitch: Float = 0
    private var lastFrameTime: TimeInterval = 0
    private var batteryTick: TimeInterval = 0
    private var saveTick: TimeInterval = 0
    private var footstepTick: TimeInterval = 0
    private var flashlightEnabled = true
    private var creature: SCNNode?
    private var creatureStun: TimeInterval = 0
    private var creatureAttackCooldown: TimeInterval = 0
    private var flashlightStunCooldown: TimeInterval = 0
    private var playtimeTick: TimeInterval = 0
    private var roomLights: [SCNNode] = []

    init(store: GameStore?) {
        self.store = store
        super.init()
        configureScene()
        if store != nil { rebuildWorld() }
    }

    func attach(store: GameStore) {
        self.store = store
        rebuildWorld()
    }

    private func configureScene() {
        scene.background.contents = UIColor(red: 0.012, green: 0.016, blue: 0.019, alpha: 1)
        scene.fogColor = UIColor(red: 0.018, green: 0.026, blue: 0.029, alpha: 1)
        scene.fogStartDistance = 11
        scene.fogEndDistance = 48
        scene.fogDensityExponent = 1.15
        scene.lightingEnvironment.intensity = 0.3

        let camera = SCNCamera()
        camera.fieldOfView = 72
        camera.zNear = 0.04
        camera.zFar = 90
        camera.wantsHDR = true
        camera.bloomIntensity = 0.16
        camera.bloomThreshold = 1.3
        cameraNode.camera = camera
        cameraNode.position = SCNVector3(2, 1.66, 0)
        cameraNode.eulerAngles = SCNVector3(0, yaw, 0)
        scene.rootNode.addChildNode(cameraNode)

        let spot = SCNLight()
        spot.type = .spot
        spot.color = UIColor(red: 0.77, green: 0.86, blue: 0.84, alpha: 1)
        spot.intensity = 1050
        spot.spotInnerAngle = 24
        spot.spotOuterAngle = 58
        spot.attenuationFalloffExponent = 1.35
        spot.attenuationStartDistance = 0.2
        spot.attenuationEndDistance = 24
        spot.castsShadow = true
        spot.shadowMode = .deferred
        spot.shadowRadius = 3.5
        spot.shadowMapSize = CGSize(width: 1024, height: 1024)
        flashlightNode.light = spot
        flashlightNode.position = SCNVector3(0, -0.07, -0.05)
        cameraNode.addChildNode(flashlightNode)

        let ambient = SCNNode()
        let ambientLight = SCNLight()
        ambientLight.type = .ambient
        ambientLight.color = UIColor(red: 0.13, green: 0.16, blue: 0.17, alpha: 1)
        ambientLight.intensity = 110
        ambient.name = "ambient_light"
        ambient.light = ambientLight
        scene.rootNode.addChildNode(ambient)
        scene.physicsWorld.gravity = SCNVector3(0, -9.8, 0)
    }

    func rebuildWorld() {
        // Clear only generated environment; camera and its flashlight remain attached.
        for node in scene.rootNode.childNodes where node !== cameraNode && node.name != "ambient_light" {
            node.removeFromParentNode()
        }
        roomLights.removeAll()
        interactables = ProceduralWorld.build(in: scene)
        if let store {
            for item in interactables {
                switch item.kind {
                case .fragment where store.foundFragments.contains(item.identifier):
                    item.node.removeFromParentNode()
                case .journal:
                    let archiveID = min(NarrativeArchive.entries.count - 1, item.identifier / 2)
                    if store.readEntries.contains(archiveID) { item.node.removeFromParentNode() }
                case .gate where store.unlockedActs.contains(item.identifier):
                    item.node.removeFromParentNode()
                default: break
                }
            }
        }
        roomLights = scene.rootNode.childNodes.filter { $0.name == "room_light" }
        let room = store?.currentRoom ?? 0
        cameraNode.position = SCNVector3(Float(room) * ProceduralWorld.roomStride + 2, 1.66, 0)
        yaw = -.pi / 2
        pitch = 0
        cameraNode.eulerAngles = SCNVector3(pitch, yaw, 0)
        movement = .zero
        creature?.removeFromParentNode()
        creature = nil
        creatureStun = 0
        flashlightStunCooldown = 0
        lastFrameTime = 0
        playtimeTick = 0
        flashlightEnabled = (store?.battery ?? 100) > 0
        flashlightNode.light?.intensity = flashlightEnabled ? 1050 : 0
        sprinting = false
        lastReportedRoom = -1
    }

    func setMovement(_ input: CGPoint) {
        movement = CGPoint(x: max(-1, min(1, input.x)), y: max(-1, min(1, input.y)))
    }

    func look(delta: CGSize) {
        yaw -= Float(delta.width) * 0.0042
        pitch = max(-0.88, min(0.82, pitch - Float(delta.height) * 0.0038))
        cameraNode.eulerAngles = SCNVector3(pitch, yaw, 0)
    }

    func toggleSprint() {
        sprinting.toggle()
        AudioDirector.shared.playPickup()
    }

    func toggleFlashlight() {
        guard let store else { return }
        guard store.battery > 0 else {
            store.announce("Аккумулятор разряжен.")
            return
        }
        flashlightEnabled.toggle()
        flashlightNode.light?.intensity = flashlightEnabled ? 1050 : 0
        AudioDirector.shared.playPickup()
    }

    func interact() {
        guard let store, store.screen == .playing else { return }
        let player = cameraNode.position
        let candidates = interactables.filter { $0.node.parent != nil }
        let nearest = candidates
            .map { ($0, distance(player, $0.node.position)) }
            .filter { $0.1 < 3.6 }
            .min { $0.1 < $1.1 }
        guard let (item, _) = nearest else {
            store.announce("Здесь нечего использовать.")
            return
        }

        switch item.kind {
        case .fragment:
            store.collectFragment(item.identifier)
            item.node.removeFromParentNode()
        case .journal:
            let archiveID = min(NarrativeArchive.entries.count - 1, item.identifier / 2)
            item.node.removeFromParentNode()
            store.readEntry(archiveID)
        case .battery:
            store.restoreBattery(34)
            item.node.removeFromParentNode()
        case .medicine:
            store.restoreHealth(28)
            item.node.removeFromParentNode()
        case .gate:
            store.beginGatePuzzle(item.identifier)
        }
    }

    func openGate(_ act: Int) {
        if let gate = interactables.first(where: { $0.kind == .gate && $0.identifier == act }) {
            gate.node.removeFromParentNode()
        }
        if act < 3 {
            cameraNode.position.x = Float((act + 1) * ProceduralWorld.roomsPerAct) * ProceduralWorld.roomStride + 2
            cameraNode.position.z = 0
            movement = .zero
            creature?.removeFromParentNode()
            creature = nil
        }
    }

    func renderer(_ renderer: SCNSceneRenderer, updateAtTime time: TimeInterval) {
        guard let store, store.screen == .playing else {
            lastFrameTime = time
            return
        }
        let delta = min(0.05, max(0, time - (lastFrameTime == 0 ? time : lastFrameTime)))
        lastFrameTime = time
        guard delta > 0 else { return }
        playtimeTick += delta
        if playtimeTick >= 1 {
            let elapsed = playtimeTick
            playtimeTick = 0
            DispatchQueue.main.async { [weak store] in store?.addPlaytime(elapsed) }
        }
        updateMovement(delta: delta)
        updateRoomProgress()
        updateFlashlight(delta: delta)
        updateCreature(delta: delta)
        updateRoomFlicker(time: time)
        footstepTick += delta
        if hypot(movement.x, movement.y) > 0.2, footstepTick > 0.48 {
            footstepTick = 0
            AudioDirector.shared.playFootstep()
        }
        batteryTick += delta
        if batteryTick > 0.22 {
            batteryTick = 0
            if flashlightEnabled && store.battery > 0 {
                let drain = 0.004 * store.difficulty.batteryDrain
                DispatchQueue.main.async { [weak self, weak store] in
                    guard let store else { return }
                    store.drainBattery(drain)
                    if store.battery <= 0 {
                        self?.flashlightEnabled = false
                        self?.flashlightNode.light?.intensity = 0
                        store.announce("Фонарик погас.")
                    }
                }
            }
        }
        saveTick += delta
        if saveTick > 12 {
            saveTick = 0
            DispatchQueue.main.async { [weak store] in store?.save() }
        }
    }

    private func updateMovement(delta: TimeInterval) {
        let forwardX = -sin(yaw)
        let forwardZ = -cos(yaw)
        let rightX = cos(yaw)
        let rightZ = -sin(yaw)
        let length = Float(max(1, hypot(movement.x, movement.y)))
        let inputX = Float(movement.x) / length
        let inputY = Float(movement.y) / length
        let speed: Float = sprinting ? 4.8 : 3.05
        let distance = speed * Float(delta)
        let dx = (forwardX * inputY + rightX * inputX) * distance
        let dz = (forwardZ * inputY + rightZ * inputX) * distance
        let current = cameraNode.position
        var next = current
        let proposedX = current.x + dx
        let proposedZ = current.z + dz
        if canOccupy(x: proposedX, z: current.z) { next.x = proposedX }
        if canOccupy(x: next.x, z: proposedZ) { next.z = proposedZ }
        cameraNode.position = next
    }

    private func canOccupy(x: Float, z: Float) -> Bool {
        guard x >= 0.5, x < Float(ProceduralWorld.roomCount) * ProceduralWorld.roomStride else { return false }
        let slot = Int(floor(x / ProceduralWorld.roomStride))
        let local = x - Float(slot) * ProceduralWorld.roomStride
        let allowedZ: Float = local < 22 ? 6.0 : 1.45
        guard abs(z) < allowedZ else { return false }
        if local < 22 {
            let firstOpening: Float = slot % 2 == 0 ? 3.15 : -3.15
            let secondOpening = -firstOpening
            for (partitionX, opening) in [(7.0 as Float, firstOpening), (15.0 as Float, secondOpening)] {
                if abs(local - partitionX) < 0.34 && abs(z - opening) > 1.16 { return false }
            }
        }

        if let store {
            for act in 0..<4 where !store.unlockedActs.contains(act) {
                let barrierX = Float((act + 1) * ProceduralWorld.roomsPerAct) * ProceduralWorld.roomStride - 3
                if x > barrierX { return false }
            }
        }
        if slot % 4 == 0 {
            let baseX = Float(slot) * ProceduralWorld.roomStride
            for obstacleX in [baseX + 3.8, baseX + 18.2] {
                for obstacleZ in [-4.6 as Float, 4.6 as Float] {
                    if hypot(x - obstacleX, z - obstacleZ) < 0.62 { return false }
                }
            }
        }
        return true
    }

    private func updateRoomProgress() {
        guard let store else { return }
        let room = min(31, max(0, Int(cameraNode.position.x / ProceduralWorld.roomStride)))
        if room != lastReportedRoom {
            lastReportedRoom = room
            DispatchQueue.main.async { [weak store] in store?.updateRoom(room) }
        }
        if room % ProceduralWorld.roomsPerAct >= 2 && room % ProceduralWorld.roomsPerAct <= 6 {
            ensureCreature(nearRoom: room)
        }
    }

    private func updateFlashlight(delta: TimeInterval) {
        guard flashlightEnabled, let creature else { return }
        let toCreature = SCNVector3(creature.position.x - cameraNode.position.x,
                                    creature.position.y + 1.1 - cameraNode.position.y,
                                    creature.position.z - cameraNode.position.z)
        let length = max(0.001, sqrt(toCreature.x * toCreature.x + toCreature.y * toCreature.y + toCreature.z * toCreature.z))
        let direction = SCNVector3(toCreature.x / length, toCreature.y / length, toCreature.z / length)
        let forward = SCNVector3(-sin(yaw), 0, -cos(yaw))
        let dot = direction.x * forward.x + direction.z * forward.z
        flashlightStunCooldown = max(0, flashlightStunCooldown - delta)
        if length < 15, dot > 0.90, flashlightStunCooldown <= 0 {
            creatureStun = max(creatureStun, 1.0)
            flashlightStunCooldown = 2.2
            creature.opacity = 0.36
        }
    }

    private func updateCreature(delta: TimeInterval) {
        guard let store, let creature else { return }
        creatureAttackCooldown = max(0, creatureAttackCooldown - delta)
        creatureStun = max(0, creatureStun - delta)
        let player = cameraNode.position
        let dx = player.x - creature.position.x
        let dz = player.z - creature.position.z
        let distance = hypot(dx, dz)
        guard distance < 22 else {
            if distance > 37 { creature.removeFromParentNode(); self.creature = nil }
            return
        }
        if creatureStun > 0 {
            creature.opacity = 0.34
            return
        }
        creature.opacity = 0.9
        if distance > 1.5 {
            let speed = store.difficulty.enemySpeed * (distance < 9 ? 1.32 : 0.82)
            let step = Float(delta) * speed
            let x = creature.position.x + dx / max(distance, 0.001) * step
            let z = creature.position.z + dz / max(distance, 0.001) * step
            if canOccupy(x: x, z: z) {
                creature.position.x = x
                creature.position.z = z
            }
            creature.eulerAngles.y = atan2(dx, dz)
        } else if creatureAttackCooldown <= 0 {
            creatureAttackCooldown = 1.25
            DispatchQueue.main.async { [weak store] in
                store?.applyDamage(store?.difficulty.damage ?? 12)
                store?.announce("Оно слишком близко.")
            }
        }
    }

    private func ensureCreature(nearRoom room: Int) {
        guard creature == nil, let store, store.difficulty != .story || room % 8 >= 4 else { return }
        let roomBase = Float(room) * ProceduralWorld.roomStride
        let node = makeCreature()
        node.position = SCNVector3(roomBase + 17, 0, 0.7)
        scene.rootNode.addChildNode(node)
        creature = node
    }

    private func makeCreature() -> SCNNode {
        let root = SCNNode()
        root.name = "procedural_creature"
        let skin = SCNMaterial()
        skin.diffuse.contents = UIColor(red: 0.012, green: 0.018, blue: 0.019, alpha: 1)
        skin.roughness.contents = 0.98
        skin.emission.contents = UIColor(red: 0.015, green: 0.035, blue: 0.035, alpha: 1)

        let torso = SCNNode(geometry: SCNCapsule(capRadius: 0.28, height: 1.6))
        torso.geometry?.materials = [skin]
        torso.position = SCNVector3(0, 1.15, 0)
        root.addChildNode(torso)
        let head = SCNNode(geometry: SCNSphere(radius: 0.23))
        head.geometry?.materials = [skin]
        head.scale = SCNVector3(0.82, 1.35, 0.7)
        head.position = SCNVector3(0.02, 2.2, -0.04)
        root.addChildNode(head)
        for side in [-1.0, 1.0] {
            let arm = SCNNode(geometry: SCNCapsule(capRadius: 0.09, height: 1.72))
            arm.geometry?.materials = [skin]
            arm.position = SCNVector3(Float(side) * 0.43, 1.1, 0)
            arm.eulerAngles.z = Float(side) * 0.18
            root.addChildNode(arm)
            let leg = SCNNode(geometry: SCNCapsule(capRadius: 0.12, height: 1.2))
            leg.geometry?.materials = [skin]
            leg.position = SCNVector3(Float(side) * 0.17, 0.43, 0.02)
            root.addChildNode(leg)
        }
        let eyeMaterial = SCNMaterial()
        eyeMaterial.diffuse.contents = UIColor(red: 0.35, green: 0.72, blue: 0.65, alpha: 1)
        eyeMaterial.emission.contents = UIColor(red: 0.16, green: 0.55, blue: 0.48, alpha: 1)
        for side in [-1.0, 1.0] {
            let eye = SCNNode(geometry: SCNSphere(radius: 0.035))
            eye.geometry?.materials = [eyeMaterial]
            eye.position = SCNVector3(Float(side) * 0.075, 2.22, -0.21)
            root.addChildNode(eye)
        }
        return root
    }

    private func updateRoomFlicker(time: TimeInterval) {
        // A slow, deterministic electrical flutter. The scene remains legible; darkness is never random frame-to-frame.
        let phase = sin(time * 1.7) * 0.04 + sin(time * 0.31) * 0.035
        for light in roomLights {
            let x = light.position.x
            let distance = abs(x - cameraNode.position.x)
            if distance < 16, let lamp = light.light {
                lamp.intensity = 110 + CGFloat(phase * 100)
            }
        }
    }

    private func distance(_ a: SCNVector3, _ b: SCNVector3) -> Float {
        let dx = a.x - b.x, dy = a.y - b.y, dz = a.z - b.z
        return sqrt(dx * dx + dy * dy + dz * dz)
    }
}
