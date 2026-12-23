import SceneKit
import UIKit

struct WorldInteractable {
    let node: SCNNode
    let identifier: Int
    let kind: Kind
    enum Kind { case fragment, journal, battery, medicine, gate }
}

enum ProceduralWorld {
    static let roomCount = 32
    static let roomsPerAct = 8
    static let roomStride: Float = 28

    static func build(in scene: SCNScene) -> [WorldInteractable] {
        let root = scene.rootNode
        var interactables: [WorldInteractable] = []
        let palette: [(UIColor, UIColor)] = [
            (UIColor(red: 0.16, green: 0.19, blue: 0.21, alpha: 1), UIColor(red: 0.17, green: 0.27, blue: 0.29, alpha: 1)),
            (UIColor(red: 0.18, green: 0.16, blue: 0.17, alpha: 1), UIColor(red: 0.30, green: 0.19, blue: 0.20, alpha: 1)),
            (UIColor(red: 0.14, green: 0.17, blue: 0.17, alpha: 1), UIColor(red: 0.20, green: 0.27, blue: 0.24, alpha: 1)),
            (UIColor(red: 0.17, green: 0.16, blue: 0.21, alpha: 1), UIColor(red: 0.27, green: 0.22, blue: 0.33, alpha: 1))
        ]

        for room in 0..<roomCount {
            let act = room / roomsPerAct
            let local = room % roomsPerAct
            let baseX = Float(room) * roomStride
            let centerX = baseX + 11
            let colors = palette[act]
            let wall = material(colors.0, roughness: 0.92)
            let trim = material(colors.1, roughness: 0.62, emission: colors.1.withAlphaComponent(0.13))
            let floor = material(UIColor(red: 0.075, green: 0.085, blue: 0.09, alpha: 1), roughness: 1)
            let ceiling = material(UIColor(red: 0.055, green: 0.06, blue: 0.065, alpha: 1), roughness: 1)

            addBox(root, name: "floor_\(room)", size: SCNVector3(22, 0.24, 14), position: SCNVector3(centerX, -0.14, 0), material: floor)
            addBox(root, name: "ceiling_\(room)", size: SCNVector3(22, 0.22, 14), position: SCNVector3(centerX, 4.1, 0), material: ceiling)
            addBox(root, name: "wall_n_\(room)", size: SCNVector3(22, 4, 0.32), position: SCNVector3(centerX, 1.9, -6.9), material: wall)
            addBox(root, name: "wall_s_\(room)", size: SCNVector3(22, 4, 0.32), position: SCNVector3(centerX, 1.9, 6.9), material: wall)
            addBox(root, name: "wall_w_a_\(room)", size: SCNVector3(0.32, 4, 5), position: SCNVector3(baseX, 1.9, -4.5), material: wall)
            addBox(root, name: "wall_w_b_\(room)", size: SCNVector3(0.32, 4, 5), position: SCNVector3(baseX, 1.9, 4.5), material: wall)
            addBox(root, name: "wall_e_a_\(room)", size: SCNVector3(0.32, 4, 5), position: SCNVector3(baseX + 22, 1.9, -4.5), material: wall)
            addBox(root, name: "wall_e_b_\(room)", size: SCNVector3(0.32, 4, 5), position: SCNVector3(baseX + 22, 1.9, 4.5), material: wall)

            // Two offset internal openings turn each module into a small navigational maze.
            let firstOpening: Float = room % 2 == 0 ? 3.15 : -3.15
            let secondOpening = -firstOpening
            addPartition(root, room: room, x: baseX + 7, opening: firstOpening, material: wall)
            addPartition(root, room: room, x: baseX + 15, opening: secondOpening, material: wall)

            // Short connector corridors keep the whole campaign traversable without imported environment assets.
            addBox(root, name: "connector_floor_\(room)", size: SCNVector3(6, 0.24, 4), position: SCNVector3(baseX + 25, -0.14, 0), material: floor)
            addBox(root, name: "connector_ceiling_\(room)", size: SCNVector3(6, 0.22, 4), position: SCNVector3(baseX + 25, 4.1, 0), material: ceiling)
            addBox(root, name: "connector_n_\(room)", size: SCNVector3(6, 4, 0.3), position: SCNVector3(baseX + 25, 1.9, -2), material: wall)
            addBox(root, name: "connector_s_\(room)", size: SCNVector3(6, 4, 0.3), position: SCNVector3(baseX + 25, 1.9, 2), material: wall)

            // Structural ribs and recessed light wells vary by room, so repeated modules do not look identical.
            for rib in 0..<3 {
                let x = baseX + 4 + Float(rib) * 7
                addBox(root, name: "rib_\(room)_\(rib)", size: SCNVector3(0.18, 3.65, 13.55), position: SCNVector3(x, 1.9, 0), material: trim)
            }
            let lamp = SCNNode(geometry: SCNBox(width: 1.8, height: 0.08, length: 0.42, chamferRadius: 0.05))
            lamp.name = "lamp_\(room)"
            lamp.geometry?.materials = [material(UIColor(red: 0.73, green: 0.78, blue: 0.72, alpha: 1), roughness: 0.3, emission: UIColor(red: 0.72, green: 0.8, blue: 0.7, alpha: 0.8))]
            lamp.position = SCNVector3(centerX, 3.94, 0)
            root.addChildNode(lamp)
            if local == 0 || local == 4 {
                let light = SCNNode()
                let area = SCNLight()
                area.type = .omni
                area.color = UIColor(red: 0.57, green: 0.68, blue: 0.65, alpha: 1)
                area.intensity = 115
                area.attenuationStartDistance = 1
                area.attenuationEndDistance = 11
                light.name = "room_light"
                light.light = area
                light.position = SCNVector3(centerX, 3.55, 0)
                root.addChildNode(light)
            }

            addWallMarkings(root, room: room, centerX: centerX, material: trim)
            addRoomVariation(root: root, room: room, centerX: centerX, wall: wall, trim: trim)

            if local == 1 || local == 3 || local == 5 {
                let id = room
                let fragment = makeFragment()
                fragment.name = "fragment_\(id)"
                fragment.position = SCNVector3(centerX + (local % 2 == 0 ? 2 : -2), 1.05, local == 3 ? 2.5 : -2.5)
                root.addChildNode(fragment)
                interactables.append(WorldInteractable(node: fragment, identifier: id, kind: .fragment))
            }

            if local % 2 == 0 {
                let id = room
                let page = makeJournal()
                page.name = "journal_\(id)"
                page.position = SCNVector3(centerX + 6, 1.05, local < 4 ? -3.4 : 3.4)
                root.addChildNode(page)
                interactables.append(WorldInteractable(node: page, identifier: id, kind: .journal))
            }

            if local == 4 {
                let cell = makePickup(symbol: "+", color: UIColor(red: 0.3, green: 0.74, blue: 0.67, alpha: 1))
                cell.name = "battery_\(room)"
                cell.position = SCNVector3(centerX, 0.75, 4)
                root.addChildNode(cell)
                interactables.append(WorldInteractable(node: cell, identifier: room, kind: .battery))
            }

            if local == 0 && room > 0 {
                let med = makePickup(symbol: "•", color: UIColor(red: 0.72, green: 0.38, blue: 0.34, alpha: 1))
                med.name = "medicine_\(room)"
                med.position = SCNVector3(baseX + 4, 0.75, -4)
                root.addChildNode(med)
                interactables.append(WorldInteractable(node: med, identifier: room, kind: .medicine))
            }

            if local == 7 {
                let gate = makeGate()
                gate.name = "gate_\(act)"
                gate.position = SCNVector3(baseX + 25, 1.55, 0)
                root.addChildNode(gate)
                interactables.append(WorldInteractable(node: gate, identifier: act, kind: .gate))
            }
        }

        addDistantSilhouette(to: root)
        return interactables
    }

    private static func material(_ color: UIColor, roughness: CGFloat, emission: UIColor? = nil) -> SCNMaterial {
        let material = SCNMaterial()
        material.diffuse.contents = color
        material.roughness.contents = roughness
        material.metalness.contents = 0.08
        if let emission { material.emission.contents = emission }
        material.lightingModel = .physicallyBased
        return material
    }

    private static func addBox(_ root: SCNNode, name: String, size: SCNVector3, position: SCNVector3, material: SCNMaterial) {
        let node = SCNNode(geometry: SCNBox(width: CGFloat(size.x), height: CGFloat(size.y), length: CGFloat(size.z), chamferRadius: 0))
        node.name = name
        node.geometry?.materials = [material]
        node.position = position
        root.addChildNode(node)
    }

    private static func makeFragment() -> SCNNode {
        let root = SCNNode()
        let crystal = SCNNode(geometry: SCNPyramid(width: 0.3, height: 0.66, length: 0.3))
        crystal.geometry?.materials = [material(UIColor(red: 0.42, green: 0.88, blue: 0.82, alpha: 1), roughness: 0.18, emission: UIColor(red: 0.23, green: 0.72, blue: 0.65, alpha: 0.85))]
        crystal.eulerAngles.z = .pi / 4
        root.addChildNode(crystal)
        let halo = SCNNode(geometry: SCNTorus(ringRadius: 0.43, pipeRadius: 0.018))
        halo.geometry?.materials = [material(UIColor(red: 0.28, green: 0.75, blue: 0.69, alpha: 1), roughness: 0.2, emission: UIColor(red: 0.22, green: 0.68, blue: 0.62, alpha: 0.9))]
        halo.eulerAngles.x = .pi / 2
        root.addChildNode(halo)
        return root
    }

    private static func makeJournal() -> SCNNode {
        let root = SCNNode()
        let paper = SCNNode(geometry: SCNBox(width: 0.43, height: 0.045, length: 0.58, chamferRadius: 0.025))
        paper.geometry?.materials = [material(UIColor(red: 0.63, green: 0.60, blue: 0.50, alpha: 1), roughness: 0.95)]
        root.addChildNode(paper)
        for line in 0..<4 {
            let mark = SCNNode(geometry: SCNBox(width: 0.27 - CGFloat(line % 2) * 0.045, height: 0.008, length: 0.012, chamferRadius: 0))
            mark.geometry?.materials = [material(UIColor(white: 0.16, alpha: 1), roughness: 1)]
            mark.position = SCNVector3(-0.02, 0.028, -0.18 + Float(line) * 0.09)
            root.addChildNode(mark)
        }
        return root
    }

    private static func makePickup(symbol: String, color: UIColor) -> SCNNode {
        let root = SCNNode()
        let body = SCNNode(geometry: SCNCylinder(radius: 0.22, height: 0.42))
        body.geometry?.materials = [material(color, roughness: 0.35, emission: color.withAlphaComponent(0.45))]
        root.addChildNode(body)
        let label = SCNText(string: symbol, extrusionDepth: 0.01)
        label.font = UIFont.systemFont(ofSize: 0.38, weight: .semibold)
        label.flatness = 0.2
        label.firstMaterial?.diffuse.contents = UIColor.white
        let text = SCNNode(geometry: label)
        text.scale = SCNVector3(0.55, 0.55, 0.55)
        text.position = SCNVector3(-0.11, -0.13, 0.23)
        root.addChildNode(text)
        return root
    }

    private static func makeGate() -> SCNNode {
        let root = SCNNode()
        let slab = SCNNode(geometry: SCNBox(width: 0.35, height: 3.35, length: 3.35, chamferRadius: 0.04))
        slab.geometry?.materials = [material(UIColor(red: 0.10, green: 0.15, blue: 0.16, alpha: 1), roughness: 0.4, emission: UIColor(red: 0.10, green: 0.34, blue: 0.33, alpha: 0.45))]
        root.addChildNode(slab)
        for index in -2...2 {
            let line = SCNNode(geometry: SCNBox(width: 0.4, height: 0.035, length: 0.035, chamferRadius: 0))
            line.geometry?.materials = [material(UIColor(red: 0.36, green: 0.75, blue: 0.69, alpha: 1), roughness: 0.3, emission: UIColor(red: 0.3, green: 0.68, blue: 0.62, alpha: 1))]
            line.position = SCNVector3(0.2, Float(index) * 0.48, 0)
            root.addChildNode(line)
        }
        return root
    }

    private static func addPartition(_ root: SCNNode, room: Int, x: Float, opening: Float, material: SCNMaterial) {
        let roomMin: Float = -6.72
        let roomMax: Float = 6.72
        let gapHalf: Float = 1.12
        let leftEnd = opening - gapHalf
        let rightStart = opening + gapHalf
        if leftEnd > roomMin {
            let length = leftEnd - roomMin
            addBox(root, name: "partition_a_\(room)_\(Int(x))", size: SCNVector3(0.28, 3.75, length),
                   position: SCNVector3(x, 1.88, (roomMin + leftEnd) / 2), material: material)
        }
        if rightStart < roomMax {
            let length = roomMax - rightStart
            addBox(root, name: "partition_b_\(room)_\(Int(x))", size: SCNVector3(0.28, 3.75, length),
                   position: SCNVector3(x, 1.88, (rightStart + roomMax) / 2), material: material)
        }
    }

    private static func addRoomVariation(root: SCNNode, room: Int, centerX: Float, wall: SCNMaterial, trim: SCNMaterial) {
        switch room % 4 {
        case 0:
            for side in [-1.0, 1.0] {
                for offset in [-1.0, 1.0] {
                    let pillar = SCNNode(geometry: SCNBox(width: 0.62, height: 3.7, length: 0.62, chamferRadius: 0.04))
                    pillar.geometry?.materials = [wall, trim]
                    pillar.position = SCNVector3(centerX + Float(offset) * 7.2, 1.84, Float(side) * 4.6)
                    root.addChildNode(pillar)
                }
            }
        case 1:
            for pipe in 0..<3 {
                let conduit = SCNNode(geometry: SCNCylinder(radius: 0.095 + CGFloat(pipe % 2) * 0.035, height: 15))
                conduit.geometry?.materials = [trim]
                conduit.eulerAngles.z = .pi / 2
                conduit.position = SCNVector3(centerX, 3.35 - Float(pipe) * 0.28, -3.4 + Float(pipe) * 0.68)
                root.addChildNode(conduit)
            }
            let cabinet = SCNNode(geometry: SCNBox(width: 1.1, height: 2.2, length: 0.55, chamferRadius: 0.035))
            cabinet.geometry?.materials = [wall, trim]
            cabinet.position = SCNVector3(centerX - 7.5, 1.1, -6.45)
            root.addChildNode(cabinet)
        case 2:
            for screenIndex in 0..<3 {
                let panel = SCNNode(geometry: SCNBox(width: 1.6, height: 1.0, length: 0.12, chamferRadius: 0.025))
                panel.geometry?.materials = [wall, trim]
                panel.position = SCNVector3(centerX - 6 + Float(screenIndex) * 5.8, 2.1, 6.55)
                root.addChildNode(panel)
                let slit = SCNNode(geometry: SCNBox(width: 0.82, height: 0.035, length: 0.035, chamferRadius: 0))
                slit.geometry?.materials = [trim]
                slit.position = SCNVector3(0, 0.17, 0.08)
                panel.addChildNode(slit)
            }
        default:
            for archIndex in 0..<2 {
                let x = centerX - 4 + Float(archIndex) * 8
                let left = SCNNode(geometry: SCNBox(width: 0.22, height: 3.2, length: 0.25, chamferRadius: 0))
                let right = left.clone()
                let top = SCNNode(geometry: SCNBox(width: 4.2, height: 0.22, length: 0.25, chamferRadius: 0))
                left.geometry?.materials = [trim]
                right.geometry?.materials = [trim]
                top.geometry?.materials = [trim]
                left.position = SCNVector3(x - 2, 1.6, 0)
                right.position = SCNVector3(x + 2, 1.6, 0)
                top.position = SCNVector3(x, 3.15, 0)
                root.addChildNode(left)
                root.addChildNode(right)
                root.addChildNode(top)
            }
        }
    }

    private static func addWallMarkings(_ root: SCNNode, room: Int, centerX: Float, material: SCNMaterial) {
        let count = 2 + (room % 3)
        for index in 0..<count {
            let height = 0.4 + Float((room + index) % 4) * 0.2
            let mark = SCNNode(geometry: SCNBox(width: CGFloat(height), height: 0.035, length: 0.025, chamferRadius: 0))
            mark.geometry?.materials = [material]
            mark.position = SCNVector3(centerX - 6 + Float(index) * 4.8, 0.7 + Float(index % 3) * 0.8, -6.7)
            mark.eulerAngles.y = Float((room + index) % 5) * 0.08
            root.addChildNode(mark)
        }
    }

    private static func addDistantSilhouette(to root: SCNNode) {
        let shape = SCNNode()
        shape.name = "distant_shape"
        let dark = material(UIColor(red: 0.008, green: 0.012, blue: 0.014, alpha: 1), roughness: 1)
        let torso = SCNNode(geometry: SCNCapsule(capRadius: 0.31, height: 2.15))
        torso.geometry?.materials = [dark]
        torso.position = SCNVector3(0, 1.28, 0)
        shape.addChildNode(torso)
        let head = SCNNode(geometry: SCNSphere(radius: 0.28))
        head.geometry?.materials = [dark]
        head.position = SCNVector3(0.05, 2.58, 0)
        shape.addChildNode(head)
        let armL = SCNNode(geometry: SCNCapsule(capRadius: 0.11, height: 1.72))
        armL.geometry?.materials = [dark]
        armL.position = SCNVector3(-0.49, 1.35, 0)
        armL.eulerAngles.z = -0.17
        shape.addChildNode(armL)
        let armR = SCNNode(geometry: SCNCapsule(capRadius: 0.11, height: 1.88))
        armR.geometry?.materials = [dark]
        armR.position = SCNVector3(0.49, 1.25, 0)
        armR.eulerAngles.z = 0.2
        shape.addChildNode(armR)
        shape.position = SCNVector3(28, 0, -5.2)
        shape.opacity = 0.78
        root.addChildNode(shape)
    }
}
