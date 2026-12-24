import Foundation
import SceneKit
import UIKit
import QuartzCore

final class GameEngine: NSObject, SCNSceneRendererDelegate {
    let scene = SCNScene()
    private weak var store: GameStore?
    private let camera = SCNNode()
    private let flashlight = SCNNode()
    private var interactables: [WorldInteractable] = []
    private var collisions: [CollisionBlock] = []
    private var movement = CGPoint.zero
    private var yaw: Float = 0
    private var pitch: Float = 0
    private var lastFrame: TimeInterval = 0
    private var elapsed: TimeInterval = 0
    private var survivalTick: TimeInterval = 0
    private var batteryTick: TimeInterval = 0
    private var footstepTick: TimeInterval = 0
    private var saveTick: TimeInterval = 0
    private var scareTimer: TimeInterval = 58
    private var creatureAttackCooldown: TimeInterval = 0
    private var flashlightOn = true
    private var airlockDoorOpen = false
    private var heaterOn = false
    private var activeInteraction: WorldInteractable?
    private var interactionElapsed: TimeInterval = 0
    private var interactionDuration: TimeInterval = 0
    private var interactionBaseYaw: Float = 0
    private var interactionOffset: Float = 0
    private var interactionTargetOffset: Float?
    private var lastInteractionOffset: Float = 0
    private var looking = false
    private var generatorGlow: SCNNode?
    private var creature: SCNNode?
    private var creatureHunting = false
    private var scareNode: SCNNode?
    private var isCollapsing = false
    private var collapseElapsed: TimeInterval = 0
    private var collapseRevealTriggered = false
    private var closeCreature: SCNNode?
    private var lastStorePublish: TimeInterval = 0
    private var radioWaitTimer: TimeInterval = 0

    var pointOfView: SCNNode { camera }

    init(store: GameStore?) {
        self.store = store
        super.init()
        configureScene()
    }

    func attach(store: GameStore) {
        self.store = store
        rebuildWorld()
    }

    private func configureScene() {
        scene.background.contents = UIColor(red: 0.008, green: 0.015, blue: 0.022, alpha: 1)
        scene.fogColor = UIColor(red: 0.025, green: 0.045, blue: 0.060, alpha: 1)
        scene.fogStartDistance = 24
        scene.fogEndDistance = 105
        scene.fogDensityExponent = 1.35
        scene.lightingEnvironment.intensity = 0.62

        let cam = SCNCamera()
        cam.fieldOfView = 88
        cam.zNear = 0.035
        cam.zFar = 180
        cam.wantsHDR = true
        cam.bloomIntensity = 0.22
        cam.bloomThreshold = 0.92
        cam.vignettingIntensity = 0.42
        cam.vignettingPower = 1.15
        cam.motionBlurIntensity = 0.08
        camera.camera = cam
        camera.name = "player_camera"
        camera.position = SCNVector3(0, 1.66, 18)
        camera.eulerAngles = SCNVector3(0, 0, 0)
        scene.rootNode.addChildNode(camera)

        let spot = SCNLight()
        spot.type = .spot
        spot.color = UIColor(red: 0.78, green: 0.9, blue: 0.96, alpha: 1)
        spot.intensity = 2350
        spot.spotInnerAngle = 82
        spot.spotOuterAngle = 118
        spot.attenuationFalloffExponent = 1.15
        spot.attenuationStartDistance = 0.08
        spot.attenuationEndDistance = 46
        spot.castsShadow = true
        spot.shadowMode = .deferred
        spot.shadowRadius = 2.2
        spot.shadowMapSize = CGSize(width: 1536, height: 1536)
        flashlight.light = spot
        flashlight.position = SCNVector3(0.04, -0.035, -0.08)
        camera.addChildNode(flashlight)

        // A low-power camera-mounted fill removes the hard circular "peephole" edge.
        let fill = SCNNode()
        fill.name = "flashlight_soft_fill"
        let fillLight = SCNLight()
        fillLight.type = .omni
        fillLight.color = UIColor(red: 0.48, green: 0.68, blue: 0.78, alpha: 1)
        fillLight.intensity = 115
        fillLight.attenuationStartDistance = 0.2
        fillLight.attenuationEndDistance = 9
        fill.light = fillLight
        fill.position = SCNVector3(0, -0.02, -0.12)
        camera.addChildNode(fill)

        let ambient = SCNNode()
        ambient.name = "permanent_ambient"
        let ambientLight = SCNLight()
        ambientLight.type = .ambient
        ambientLight.color = UIColor(red: 0.19, green: 0.24, blue: 0.29, alpha: 1)
        ambientLight.intensity = 115
        ambient.light = ambientLight
        scene.rootNode.addChildNode(ambient)

        let moon = SCNNode()
        moon.name = "permanent_moon"
        let directional = SCNLight()
        directional.type = .directional
        directional.color = UIColor(red: 0.46, green: 0.62, blue: 0.76, alpha: 1)
        directional.intensity = 260
        directional.castsShadow = true
        directional.shadowMode = .deferred
        directional.shadowRadius = 5
        moon.light = directional
        moon.eulerAngles = SCNVector3(-0.74, 0.45, 0)
        scene.rootNode.addChildNode(moon)
        scene.physicsWorld.gravity = SCNVector3(0, -9.8, 0)
    }

    func rebuildWorld() {
        for node in scene.rootNode.childNodes where node !== camera && node.name != "permanent_ambient" && node.name != "permanent_moon" {
            node.removeFromParentNode()
        }
        let result = StationWorld.build(in: scene)
        interactables = result.interactables
        collisions = result.collisions
        if let store {
            var removedFuses = 0
            for item in interactables {
                if case .fuse = item.kind, removedFuses < store.fuses {
                    item.node.removeFromParentNode()
                    removedFuses += 1
                }
            }
        }
        currentTemperature = store?.bodyTemperature ?? 36.8
        currentBattery = store?.battery ?? 100
        currentHealth = store?.health ?? 100
        camera.position = SCNVector3(0, 1.66, 18)
        yaw = 0; pitch = 0
        camera.eulerAngles = SCNVector3(0, 0, 0)
        movement = .zero
        flashlightOn = true
        airlockDoorOpen = false
        flashlight.light?.intensity = 1700
        elapsed = 0; survivalTick = 0; batteryTick = 0; footstepTick = 0; saveTick = 0
        scareTimer = 58; creatureAttackCooldown = 0
        activeInteraction = nil; interactionTargetOffset = nil
        heaterOn = store?.heaterOn ?? false; creatureHunting = store?.generatorOnline ?? false
        radioWaitTimer = 0
        creature?.removeFromParentNode(); creature = nil
        closeCreature?.removeFromParentNode(); closeCreature = nil
        isCollapsing = false; collapseElapsed = 0
        attachSnow()
        store?.announce("Сигнал станции пропал 19 часов назад. Вход перед вами.")
    }

    private func attachSnow() {
        let snow = SCNParticleSystem()
        snow.birthRate = 210
        snow.particleLifeSpan = 8.5
        snow.particleLifeSpanVariation = 2.2
        snow.particleSize = 0.035
        snow.particleSizeVariation = 0.035
        snow.particleVelocity = 3.2
        snow.particleVelocityVariation = 1.8
        snow.particleColor = UIColor(red: 0.82, green: 0.91, blue: 1, alpha: 0.8)
        snow.particleColorVariation = SCNVector4(0.08, 0.08, 0.1, 0.15)
        snow.isAffectedByGravity = true
        snow.acceleration = SCNVector3(1.7, -1.6, 0.15)
        snow.emitterShape = SCNBox(width: 66, height: 0.15, length: 68, chamferRadius: 0)
        snow.blendMode = .alpha
        let emitter = SCNNode()
        emitter.name = "snowfall"
        emitter.position = SCNVector3(0, 15, 5)
        emitter.addParticleSystem(snow)
        scene.rootNode.addChildNode(emitter)
    }

    func setMovement(_ value: CGPoint) {
        movement = CGPoint(x: max(-1, min(1, value.x)), y: max(-1, min(1, value.y)))
    }

    func setLooking(_ value: Bool) {
        looking = value
        if !value { endLookGesture() }
    }

    func look(delta: CGSize) {
        guard store?.screen == .playing, !isCollapsing else { return }
        let sensitivity = Float(store?.sensitivity ?? 1.15)
        let dx = Float(delta.width) * 0.0048 * sensitivity
        let dy = Float(delta.height) * 0.0041 * sensitivity * ((store?.invertLook ?? false) ? -1 : 1)
        pitch = max(-0.9, min(0.82, pitch - dy))
        if activeInteraction != nil {
            interactionOffset = max(-1.91986, min(1.91986, interactionOffset - dx))
            lastInteractionOffset = interactionOffset
            interactionTargetOffset = nil
            yaw = interactionBaseYaw + interactionOffset
        } else {
            yaw -= dx
        }
        camera.eulerAngles = SCNVector3(pitch, yaw, 0)
    }

    func endLookGesture() {
        guard activeInteraction != nil else { return }
        let angle = lastInteractionOffset * 180 / .pi
        let degrees: Float
        if angle < 0 {
            degrees = -min(15, abs(angle) * (15.0 / 110.0))
        } else {
            let value = abs(angle)
            degrees = value <= 67 ? value * (8.0 / 67.0) : 8.0 + (value - 67.0) * (7.0 / 43.0)
        }
        interactionTargetOffset = degrees * .pi / 180
    }

    func toggleSprint() {
        guard !isCollapsing else { return }
        sprinting.toggle()
    }
    private var sprinting = false

    func toggleFlashlight() {
        guard let store else { return }
        guard store.battery > 0 else { store.announce("Аккумулятор разряжен."); return }
        flashlightOn.toggle()
        flashlight.light?.intensity = flashlightOn ? 1700 : 0
        AudioDirector.shared.playPickup()
    }

    func interact() {
        guard let store, store.screen == .playing, !isCollapsing else { return }
        if activeInteraction != nil { return }
        let player = camera.position
        let candidate = interactables
            .filter { $0.node.parent != nil }
            .map { ($0, distance(player, $0.node.worldPosition)) }
            .filter { $0.1 < 3.35 }
            .min { $0.1 < $1.1 }
        guard let (item, _) = candidate else {
            store.announce("Подойдите ближе к оборудованию.")
            return
        }
        switch item.kind {
        case .fuse:
            store.collectFuse()
            item.node.removeFromParentNode()
        case .heater:
            begin(item, duration: 2.8)
        case .generator:
            guard store.fuses >= 2 else {
                store.announce("Не хватает предохранителей: \(store.fuses)/2.")
                AudioDirector.shared.playRadioBurst()
                return
            }
            guard !store.generatorOnline else { store.announce("Генератор уже работает."); return }
            begin(item, duration: 6.2)
        case .radio:
            guard store.generatorOnline else {
                store.announce("Нет питания. Сначала запустите генератор.")
                return
            }
            guard !store.radioContacted else { store.announce("Сигнал уже отправлен."); return }
            begin(item, duration: 5.4)
        }
    }

    private func begin(_ item: WorldInteractable, duration: TimeInterval) {
        guard let store else { return }
        activeInteraction = item
        interactionElapsed = 0
        interactionDuration = duration
        let target = item.node.worldPosition
        let targetDX = target.x - camera.position.x
        let targetDZ = target.z - camera.position.z
        if hypot(targetDX, targetDZ) > 0.1 {
            yaw = atan2(-targetDX, -targetDZ)
            camera.eulerAngles = SCNVector3(pitch, yaw, 0)
        }
        interactionBaseYaw = yaw
        interactionOffset = 0
        lastInteractionOffset = 0
        interactionTargetOffset = nil
        store.beginInteraction(item.title)
        movement = .zero
        sprinting = false
        animateEquipment(for: item.kind)
    }

    func cancelInteraction() {
        if let item = activeInteraction {
            switch item.kind {
            case .generator:
                scene.rootNode.childNode(withName: "generator_rotor", recursively: true)?.removeAllActions()
                scene.rootNode.childNode(withName: "generator_lever", recursively: true)?.removeAllActions()
            case .radio:
                let screen = scene.rootNode.childNode(withName: "radio_screen", recursively: true)
                screen?.removeAllActions()
                screen?.opacity = 1
                scene.rootNode.childNode(withName: "radio_knob", recursively: true)?.removeAllActions()
            case .heater:
                scene.rootNode.childNode(withName: "heater_switch", recursively: true)?.removeAllActions()
            case .fuse:
                break
            }
        }
        yaw = interactionBaseYaw + interactionOffset
        activeInteraction = nil
        interactionTargetOffset = nil
        interactionBaseYaw = yaw
        interactionOffset = 0
        lastInteractionOffset = 0
        camera.eulerAngles = SCNVector3(pitch, yaw, 0)
    }

    private func animateEquipment(for kind: InteractableKind) {
        switch kind {
        case .generator:
            scene.rootNode.childNode(withName: "generator_rotor", recursively: true)?
                .runAction(.repeatForever(.rotateBy(x: 0, y: 0, z: .pi * 2, duration: 1.25)))
            scene.rootNode.childNode(withName: "generator_lever", recursively: true)?
                .runAction(.sequence([.rotateBy(x: -0.16, y: 0, z: 0.4, duration: 0.55), .wait(duration: 1.4), .rotateBy(x: 0.16, y: 0, z: -0.4, duration: 0.55)]))
        case .radio:
            for index in 0..<4 {
                scene.rootNode.childNode(withName: "radio_knob", recursively: true)?
                    .runAction(.rotateBy(x: 0, y: 0, z: .pi * 1.1, duration: 0.75))
                if index == 0 { AudioDirector.shared.playRadioBurst() }
            }
            scene.rootNode.childNode(withName: "radio_screen", recursively: true)?
                .runAction(.repeatForever(.sequence([.fadeOpacity(to: 0.35, duration: 0.28), .fadeOpacity(to: 1, duration: 0.28)])))
        case .heater:
            scene.rootNode.childNode(withName: "heater_switch", recursively: true)?
                .runAction(.rotateBy(x: 0, y: 0, z: 0.45, duration: 0.4))
        case .fuse: break
        }
    }

    func renderer(_ renderer: SCNSceneRenderer, updateAtTime time: TimeInterval) {
        guard let store, store.screen == .playing else {
            lastFrame = time
            return
        }
        let dt = min(0.05, max(0, time - (lastFrame == 0 ? time : lastFrame)))
        lastFrame = time
        guard dt > 0 else { return }
        elapsed += dt
        if !isCollapsing {
            updateMovement(dt)
            updateInteraction(dt)
            updateCreature(dt)
            updateScares(dt)
            if store.radioContacted {
                radioWaitTimer += dt
                if radioWaitTimer > 16 { DispatchQueue.main.async { [weak store] in store?.completeEnding() } }
            }
        } else {
            updateCollapse(dt)
        }
        updateThermal(dt)
        updateBattery(dt)
        updateFootsteps(dt)
        if elapsed - lastStorePublish > 0.35 {
            lastStorePublish = elapsed
            let blur = max(coldBlur(), isCollapsing ? min(9.0, collapseElapsed * 1.6) : 0)
            let lids = isCollapsing ? min(1, max(0, (collapseElapsed - 2.8) / 4.5)) : 0
            let temp = currentTemperature
            let charge = currentBattery
            let hp = currentHealth
            DispatchQueue.main.async { [weak store] in
                store?.updateSurvival(temperature: temp, battery: charge, health: hp,
                                      blur: blur, eyelids: lids, elapsed: 0.35)
            }
        }
        saveTick += dt
        if saveTick > 12 {
            saveTick = 0
            DispatchQueue.main.async { [weak store] in store?.save() }
        }
    }

    private var currentTemperature = 36.8
    private var currentBattery = 100.0
    private var currentHealth = 100.0

    private func updateMovement(_ dt: TimeInterval) {
        guard activeInteraction == nil else {
            if let target = interactionTargetOffset, !looking {
                interactionOffset += (target - interactionOffset) * min(1, Float(dt) * 3.8)
                if abs(target - interactionOffset) < 0.004 {
                    interactionOffset = target
                    interactionTargetOffset = nil
                }
                yaw = interactionBaseYaw + interactionOffset
                camera.eulerAngles = SCNVector3(pitch, yaw, 0)
            }
            return
        }
        let magnitude = Float(max(1, hypot(movement.x, movement.y)))
        let ix = Float(movement.x) / magnitude
        let iy = Float(movement.y) / magnitude
        let severity = Float(max(0, min(1, (36.8 - currentTemperature) / 5.2)))
        let baseSpeed: Float = sprinting ? 5.2 : 3.35
        let speed = baseSpeed * (1 - severity * (sprinting ? 0.56 : 0.42))
        let fx = -sin(yaw), fz = -cos(yaw)
        let rx = cos(yaw), rz = -sin(yaw)
        let deltaTime = Float(dt)
        let forwardDistance = iy * speed * deltaTime
        let strafeDistance = ix * speed * deltaTime
        let dx = fx * forwardDistance + rx * strafeDistance
        let dz = fz * forwardDistance + rz * strafeDistance
        let p = camera.position
        let nextX = p.x + dx
        let nextZ = p.z + dz
        if !airlockDoorOpen && p.z >= -4.96 && nextZ < -4.96 && abs(nextX) < 2.05 {
            openAirlockDoor()
        }
        if canOccupy(x: nextX, z: p.z) { camera.position.x = nextX }
        if canOccupy(x: camera.position.x, z: nextZ) { camera.position.z = nextZ }
        if severity > 0.35 {
            let tremor = sin(Float(elapsed) * (7 + severity * 5)) * severity * 0.009
            camera.eulerAngles.z = tremor
        } else {
            camera.eulerAngles.z *= 0.88
        }
    }

    private func openAirlockDoor() {
        guard !airlockDoorOpen else { return }
        airlockDoorOpen = true
        scene.rootNode.childNode(withName: "frosted_airlock_door", recursively: true)?
            .runAction(.sequence([
                .moveBy(x: 4.9, y: 0, z: 0, duration: 0.82),
                .fadeOut(duration: 0.12)
            ]))
        DispatchQueue.main.async { [weak store] in
            AudioDirector.shared.playPowerOn()
            store?.announce("Шлюз разблокирован. Внутренний контур станции открыт.")
        }
    }

    private func canOccupy(x: Float, z: Float) -> Bool {
        guard abs(x) < 29.5, z > -55.0, z < 40 else { return false }
        let radius: Float = 0.37
        if z > -6.45 {
            // The exterior is open. The only hard boundary is the station facade around the airlock.
            for block in collisions where block.z > -6.5 && block.z < -5.0 {
                if airlockDoorOpen && abs(block.x) < 0.01 { continue }
                if abs(x - block.x) < block.halfWidth + radius && abs(z - block.z) < block.halfDepth + radius { return false }
            }
            return true
        }
        if z > -29.3 {
            guard abs(x) < 10.0 else { return false }
        } else if z > -55.0 {
            let inWestRoom = x > -15.7 && x < -3.55 && z < -29.3 && z > -48.4
            let inEastRoom = x > 3.55 && x < 15.7 && z < -29.3 && z > -48.5
            let inCorridor = abs(x) < 3.62
            guard inWestRoom || inEastRoom || inCorridor else { return false }
        }
        for block in collisions {
            if abs(x - block.x) < block.halfWidth + radius &&
               abs(z - block.z) < block.halfDepth + radius { return false }
        }
        return true
    }

    private func updateInteraction(_ dt: TimeInterval) {
        guard let item = activeInteraction, let store else { return }
        interactionElapsed += dt
        let progress = min(1, interactionElapsed / interactionDuration)
        DispatchQueue.main.async { [weak store] in store?.updateInteraction(progress) }
        if interactionElapsed >= interactionDuration {
            if case .heater = item.kind { heaterOn = true }
            if case .generator = item.kind {
                creatureHunting = true
                spawnCreature(at: SCNVector3(0, 0, -53.0))
                scene.rootNode.childNode(withName: "generator_status", recursively: true)?.geometry?.firstMaterial?.emission.contents = UIColor.green
                scene.fogEndDistance = 120
            }
            DispatchQueue.main.async { [weak store] in
                store?.finishInteraction(kind: item.kind)
            }
            if case .radio = item.kind { radioWaitTimer = 0 }
            yaw = interactionBaseYaw + interactionOffset
            activeInteraction = nil
            interactionTargetOffset = nil
            interactionBaseYaw = yaw
            interactionOffset = 0
            lastInteractionOffset = 0
            camera.eulerAngles = SCNVector3(pitch, yaw, 0)
        }
    }

    private func updateThermal(_ dt: TimeInterval) {
        guard let store else { return }
        let outside = camera.position.z > -6.4
        let heaterZone = heaterOn && distance(camera.position, SCNVector3(3.4, 0, -17.0)) < 7.5
        let generatorHeatZone = store.generatorOnline && distance(camera.position, SCNVector3(-10.2, 0, -39.5)) < 8.0
        if heaterZone || generatorHeatZone {
            currentTemperature = min(36.8, currentTemperature + 0.012 * dt)
        } else {
            let ambient = outside ? -34.0 : -7.0
            let heatLossRate = outside ? 0.00023 : 0.00010
            let difference = max(0, currentTemperature - ambient)
            let sprintFactor = sprinting ? 1.24 : 1.0
            currentTemperature = max(24, currentTemperature - difference * heatLossRate * dt * store.difficulty.coldMultiplier * sprintFactor)
        }
        if currentTemperature <= 32.2 && !isCollapsing { beginHypothermiaCollapse() }
    }

    private func coldBlur() -> Double {
        if currentTemperature > 34.8 { return 0 }
        return min(4.5, pow((34.8 - currentTemperature) / 2.4, 1.45) * 2.25)
    }

    private func updateBattery(_ dt: TimeInterval) {
        guard flashlightOn else { return }
        let drain = (sprinting ? 0.034 : 0.024) * dt
        currentBattery = max(0, currentBattery - drain)
        if currentBattery <= 0 {
            flashlightOn = false
            flashlight.light?.intensity = 0
            store?.announce("Фонарь погас. Найдите запасной аккумулятор.")
        }
    }

    private func updateFootsteps(_ dt: TimeInterval) {
        if hypot(movement.x, movement.y) > 0.18 {
            footstepTick += dt
            if footstepTick > (sprinting ? 0.31 : 0.54) {
                footstepTick = 0
                AudioDirector.shared.playFootstep()
            }
        } else { footstepTick = 0 }
    }

    private func updateScares(_ dt: TimeInterval) {
        guard !creatureHunting else { return }
        scareTimer -= dt
        if scareTimer <= 0 {
            scareTimer = Double.random(in: 82...128)
            let forward = SCNVector3(-sin(yaw), 0, -cos(yaw))
            let position = SCNVector3(camera.position.x + forward.x * 5.8, 0, camera.position.z + forward.z * 5.8)
            spawnPeek(at: position)
        }
    }

    private func spawnPeek(at position: SCNVector3) {
        guard scareNode == nil else { return }
        let peek = makeCreature()
        peek.position = position
        let dx = camera.position.x - position.x
        let dz = camera.position.z - position.z
        peek.eulerAngles.y = atan2(-dx, -dz)
        peek.scale = SCNVector3(0.92, 0.92, 0.92)
        peek.opacity = 0
        scene.rootNode.addChildNode(peek)
        scareNode = peek
        AudioDirector.shared.playScare()
        peek.runAction(.sequence([
            .fadeOpacity(to: 0.96, duration: 0.16),
            .wait(duration: 0.72),
            .fadeOpacity(to: 0, duration: 0.26),
            .removeFromParentNode()
        ])) { [weak self] in self?.scareNode = nil }
    }

    private func spawnCreature(at position: SCNVector3) {
        creature?.removeFromParentNode()
        let node = makeCreature()
        node.name = "the_listener"
        node.position = position
        let dx = camera.position.x - position.x
        let dz = camera.position.z - position.z
        node.eulerAngles.y = atan2(-dx, -dz)
        node.opacity = 0.98
        scene.rootNode.addChildNode(node)
        creature = node
        node.runAction(.sequence([.scale(to: 1.06, duration: 0.45), .scale(to: 1, duration: 0.45)]))
    }

    private func updateCreature(_ dt: TimeInterval) {
        guard creatureHunting, let monster = creature, creatureAttackCooldown <= 0 else {
            creatureAttackCooldown = max(0, creatureAttackCooldown - dt)
            return
        }
        let player = camera.position
        let dx = player.x - monster.position.x
        let dz = player.z - monster.position.z
        let d = sqrt(dx * dx + dz * dz)
        if d < 17 && d > 1.6 {
            let speed: Float = (store?.difficulty.enemySpeed ?? 1) * (sprinting ? 2.0 : 1.35)
            monster.position.x += dx / d * speed * Float(dt)
            monster.position.z += dz / d * speed * Float(dt)
            monster.eulerAngles.y = atan2(-dx, -dz)
            monster.position.y = sin(Float(elapsed) * 5) * 0.025
        } else if d <= 1.6 {
            creatureAttackCooldown = 11
            currentHealth = max(0, currentHealth - 26)
            AudioDirector.shared.playScare()
            DispatchQueue.main.async { [weak store] in
                store?.applyDamage(26)
                store?.announce("Оно ударило вас. Не стойте на месте.")
            }
            monster.runAction(.sequence([
                .move(to: SCNVector3(monster.position.x + (dx > 0 ? -1 : 1) * 5, 0, monster.position.z + 7), duration: 0.75),
                .wait(duration: 2.2)
            ]))
        }
    }

    private func beginHypothermiaCollapse() {
        isCollapsing = true
        sprinting = false
        movement = .zero
        collapseElapsed = 0
        collapseRevealTriggered = false
        activeInteraction = nil
        let monster = makeCreature()
        monster.position = SCNVector3(0, -1.95, -1.65)
        monster.eulerAngles.y = 0
        monster.scale = SCNVector3(0.78, 0.78, 0.78)
        camera.addChildNode(monster)
        closeCreature = monster
        AudioDirector.shared.playScare()
        camera.runAction(.group([
            .move(to: SCNVector3(camera.position.x, 0.45, camera.position.z), duration: 2.0),
            .rotateTo(x: -0.48, y: CGFloat(yaw), z: 0, duration: 2.0, usesShortestUnitArc: true)
        ]))
        DispatchQueue.main.async { [weak store] in
            store?.announce("Пальцы перестают слушаться. Нужно согреться…")
        }
    }

    private func updateCollapse(_ dt: TimeInterval) {
        collapseElapsed += dt
        camera.camera?.fieldOfView = CGFloat(88 - min(22, collapseElapsed * 2.8))
        if collapseElapsed > 5.0 && !collapseRevealTriggered {
            collapseRevealTriggered = true
            AudioDirector.shared.playScare()
        }
        if let monster = closeCreature, collapseElapsed > 5.0 {
            let reveal = min(1, (collapseElapsed - 5.0) / 1.45)
            monster.opacity = CGFloat(reveal)
            monster.position.z = -1.65 + Float(reveal) * 0.22
        }
        if collapseElapsed > 8.4 {
            closeCreature?.runAction(.fadeOut(duration: 0.4))
            DispatchQueue.main.async { [weak store] in store?.coldCollapseFinished() }
            isCollapsing = false
        }
    }

    private func makeCreature() -> SCNNode {
        let root = SCNNode()
        root.name = "creature_root"
        let skin = SCNMaterial()
        skin.lightingModel = .physicallyBased
        skin.diffuse.contents = UIColor(red: 0.018, green: 0.027, blue: 0.032, alpha: 1)
        skin.roughness.contents = 0.94
        skin.metalness.contents = 0.08
        skin.normal.contents = UIImage(named: "creature_normal")
        let wet = SCNMaterial()
        wet.lightingModel = .physicallyBased
        wet.diffuse.contents = UIColor(red: 0.055, green: 0.075, blue: 0.079, alpha: 1)
        wet.roughness.contents = 0.48
        wet.metalness.contents = 0.18

        func capsule(_ name: String, _ radius: CGFloat, _ height: CGFloat, _ pos: SCNVector3, _ material: SCNMaterial, _ roll: Float = 0) -> SCNNode {
            let n = SCNNode(geometry: SCNCapsule(capRadius: radius, height: height))
            n.name = name
            n.position = pos
            n.eulerAngles.z = roll
            n.geometry?.materials = [material]
            root.addChildNode(n)
            return n
        }
        func sphere(_ name: String, _ radius: CGFloat, _ pos: SCNVector3, _ scale: SCNVector3, _ material: SCNMaterial) {
            let n = SCNNode(geometry: SCNSphere(radius: radius))
            n.name = name
            n.position = pos
            n.scale = scale
            n.geometry?.materials = [material]
            root.addChildNode(n)
        }
        capsule("torso", 0.48, 2.45, SCNVector3(0, 1.72, 0), skin)
        sphere("shoulder_mass", 0.66, SCNVector3(0, 2.48, 0), SCNVector3(1.24, 0.63, 0.62), wet)
        capsule("neck", 0.19, 0.64, SCNVector3(0.02, 3.14, 0), skin)
        sphere("head", 0.44, SCNVector3(0.03, 3.63, -0.02), SCNVector3(0.72, 1.18, 0.73), skin)
        capsule("left_arm", 0.14, 2.15, SCNVector3(-0.77, 1.83, 0.03), skin, -0.17)
        capsule("right_arm", 0.14, 2.25, SCNVector3(0.77, 1.77, 0.03), skin, 0.16)
        capsule("left_forearm", 0.105, 1.78, SCNVector3(-0.98, 0.64, -0.04), wet, -0.11)
        capsule("right_forearm", 0.105, 1.73, SCNVector3(0.98, 0.58, -0.04), wet, 0.12)
        capsule("left_leg", 0.18, 2.2, SCNVector3(-0.3, -0.02, 0.03), skin, -0.04)
        capsule("right_leg", 0.18, 2.2, SCNVector3(0.3, -0.02, 0.03), skin, 0.04)
        capsule("left_hand", 0.075, 0.48, SCNVector3(-1.02, -0.22, -0.08), skin, -0.12)
        capsule("right_hand", 0.075, 0.48, SCNVector3(1.02, -0.25, -0.08), skin, 0.12)
        sphere("eye_socket_left", 0.09, SCNVector3(-0.13, 3.68, -0.34), SCNVector3(0.7, 0.55, 0.2), wet)
        sphere("eye_socket_right", 0.09, SCNVector3(0.19, 3.68, -0.34), SCNVector3(0.7, 0.55, 0.2), wet)
        let eye = SCNMaterial()
        eye.diffuse.contents = UIColor(red: 0.44, green: 0.12, blue: 0.1, alpha: 1)
        eye.emission.contents = UIColor(red: 0.35, green: 0.03, blue: 0.025, alpha: 1)
        eye.emission.intensity = 0.25
        sphere("eye_glint_left", 0.025, SCNVector3(-0.13, 3.68, -0.39), SCNVector3(1, 1, 0.5), eye)
        sphere("eye_glint_right", 0.025, SCNVector3(0.19, 3.68, -0.39), SCNVector3(1, 1, 0.5), eye)
        let coatHem = SCNNode(geometry: SCNCone(topRadius: 0.58, bottomRadius: 0.82, height: 1.25))
        coatHem.position = SCNVector3(0, 1.05, 0.06)
        coatHem.geometry?.materials = [skin]
        root.addChildNode(coatHem)
        root.scale = SCNVector3(1.0, 1.0, 1.0)
        let idle = SCNAction.repeatForever(.sequence([
            .rotateTo(x: 0.025, y: 0, z: -0.018, duration: 1.7),
            .rotateTo(x: -0.025, y: 0, z: 0.018, duration: 1.7)
        ]))
        root.runAction(idle)
        return root
    }

    private func distance(_ a: SCNVector3, _ b: SCNVector3) -> Float {
        let dx = a.x - b.x, dy = a.y - b.y, dz = a.z - b.z
        return sqrt(dx * dx + dy * dy + dz * dz)
    }
}
