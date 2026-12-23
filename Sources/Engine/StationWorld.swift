import Foundation
import SceneKit
import UIKit

enum InteractableKind {
    case fuse
    case generator
    case radio
    case heater
}

struct WorldInteractable {
    let node: SCNNode
    let kind: InteractableKind
    let title: String
}

struct CollisionBlock {
    let x: Float
    let z: Float
    let halfWidth: Float
    let halfDepth: Float
}

struct StationWorldResult {
    let interactables: [WorldInteractable]
    let collisions: [CollisionBlock]
}

enum StationWorld {
    static func build(in scene: SCNScene) -> StationWorldResult {
        let root = scene.rootNode
        var objects: [WorldInteractable] = []
        var collisions: [CollisionBlock] = []

        let concrete = material(asset: "concrete", tint: UIColor(red: 0.78, green: 0.82, blue: 0.84, alpha: 1), roughness: 0.92)
        let steel = material(asset: "metal_plate", tint: UIColor(red: 0.52, green: 0.61, blue: 0.65, alpha: 1), roughness: 0.48, metalness: 0.72)
        let rust = material(asset: "rust_coarse_01", tint: UIColor(red: 0.58, green: 0.31, blue: 0.22, alpha: 1), roughness: 0.86, metalness: 0.34)
        let snow = material(asset: "snow_02", tint: UIColor(red: 0.76, green: 0.86, blue: 0.91, alpha: 1), roughness: 0.97)
        let dark = plain(UIColor(red: 0.035, green: 0.055, blue: 0.064, alpha: 1), roughness: 0.82, metalness: 0.28)
        let navy = plain(UIColor(red: 0.075, green: 0.12, blue: 0.15, alpha: 1), roughness: 0.66, metalness: 0.4)
        let cyan = emissive(UIColor(red: 0.23, green: 0.83, blue: 0.91, alpha: 1), intensity: 1.9)
        let red = emissive(UIColor(red: 0.94, green: 0.11, blue: 0.09, alpha: 1), intensity: 1.4)
        let glass = plain(UIColor(red: 0.23, green: 0.42, blue: 0.48, alpha: 0.18), roughness: 0.16, metalness: 0.18)
        glass.transparency = 0.24
        glass.isDoubleSided = true

        // Exterior snow apron and the station's large, recognisable silhouette.
        addBox(root, "snow_apron", SCNVector3(0, -0.22, 8), SCNVector3(76, 0.45, 98), snow)
        addBox(root, "station_foundation", SCNVector3(0, 0.25, -24), SCNVector3(36, 0.55, 42), steel)

        // The facade is deliberately built around a real entrance, not a row of corridor modules.
        addBox(root, "facade_left", SCNVector3(-10.2, 5.6, -5.8), SCNVector3(15.6, 11.2, 1.2), concrete)
        addBox(root, "facade_right", SCNVector3(10.2, 5.6, -5.8), SCNVector3(15.6, 11.2, 1.2), concrete)
        addBox(root, "facade_lintel", SCNVector3(0, 10.1, -5.8), SCNVector3(5.2, 2.2, 1.2), concrete)
        addBox(root, "facade_sign", SCNVector3(0, 8.05, -5.08), SCNVector3(5.3, 0.48, 0.12), dark)
        addText(root, "POLAR RESEARCH  /  SECTOR 09", at: SCNVector3(0, 8.02, -4.98), size: 0.22, material: cyan)
        addBox(root, "airlock_left_frame", SCNVector3(-2.58, 2.35, -5.5), SCNVector3(0.2, 4.7, 0.34), steel)
        addBox(root, "airlock_right_frame", SCNVector3(2.58, 2.35, -5.5), SCNVector3(0.2, 4.7, 0.34), steel)
        addBox(root, "airlock_top_frame", SCNVector3(0, 4.63, -5.5), SCNVector3(5.35, 0.18, 0.34), steel)
        let glassDoor = addBox(root, "frosted_airlock_door", SCNVector3(0, 2.05, -5.42), SCNVector3(4.8, 4.05, 0.08), glass)
        glassDoor.geometry?.firstMaterial?.transparency = 0.2
        addBox(root, "airlock_warning_stripe", SCNVector3(0, 0.55, -5.30), SCNVector3(4.8, 0.12, 0.05), red)
        addBox(root, "facade_window_top", SCNVector3(0, 6.55, -5.12), SCNVector3(8.8, 2.1, 0.08), glass)
        addBox(root, "facade_window_left", SCNVector3(-5.3, 3.7, -5.12), SCNVector3(4.5, 2.8, 0.08), glass)
        addBox(root, "facade_window_right", SCNVector3(5.3, 3.7, -5.12), SCNVector3(4.5, 2.8, 0.08), glass)

        // Roof silhouette, snow build-up, satellite dish, antenna and warning beacons.
        addBox(root, "roof_slab", SCNVector3(0, 11.35, -16), SCNVector3(36, 0.55, 22), steel)
        addBox(root, "roof_snow", SCNVector3(0, 11.66, -16), SCNVector3(34, 0.18, 20), snow)
        addCylinder(root, "antenna_mast", SCNVector3(-13.8, 14.2, -15), 0.09, 6.2, steel)
        for y in [12.5 as Float, 14.0, 15.4] {
            addSphere(root, "antenna_beacon", SCNVector3(-13.8, y, -15), 0.16, red)
        }
        addDish(root, at: SCNVector3(12.4, 13.2, -15), material: steel)
        addBox(root, "roof_vent", SCNVector3(-4.2, 12.35, -21), SCNVector3(3.2, 1.5, 2.2), rust)
        addBox(root, "roof_vent_cap", SCNVector3(-4.2, 13.15, -21), SCNVector3(3.8, 0.18, 2.8), steel)

        // Exterior practical lights, security fencing, ice-coated rock outcrops.
        addPoleLight(root, at: SCNVector3(-17, 7.4, 1), steel: steel, cyan: cyan)
        addPoleLight(root, at: SCNVector3(17, 7.4, 1), steel: steel, cyan: cyan)
        for i in 0..<11 {
            let x = -24 + Float(i) * 4.8
            addCylinder(root, "fence_post_\(i)", SCNVector3(x, 1.0, 6.2), 0.075, 2.0, steel)
            if i < 10 {
                addBox(root, "fence_rail_\(i)", SCNVector3(x + 2.4, 1.45, 6.2), SCNVector3(4.8, 0.08, 0.08), steel)
                addBox(root, "fence_lower_\(i)", SCNVector3(x + 2.4, 0.72, 6.2), SCNVector3(4.8, 0.06, 0.06), rust)
            }
        }
        for i in 0..<16 {
            let side: Float = i % 2 == 0 ? -1.0 : 1.0
            let rockStep: Float = Float((i % 4) * 3)
            let offsetFromCenter: Float = Float(12) + rockStep
            let x: Float = side * offsetFromCenter
            let row: Float = Float(i / 2)
            let z: Float = 11.0 + row * 2.7
            let radius: CGFloat = 0.8 + CGFloat(i % 3) * 0.55
            let rock = addSphere(root, "ice_rock_\(i)", SCNVector3(x, 0.2, z), radius, snow)
            rock.scale = SCNVector3(1.6, 0.7 + Float(i % 2) * 0.25, 1.15)
            rock.eulerAngles.y = Float(i) * 0.47
        }
        addBox(root, "snow_ramp", SCNVector3(0, 0.02, 0.0), SCNVector3(8.5, 0.22, 11), snow)

        // Interior lobby: a large room with a reception desk and visible sightlines.
        addBox(root, "lobby_floor", SCNVector3(0, 0.03, -17.5), SCNVector3(21, 0.28, 23), steel)
        addBox(root, "lobby_ceiling", SCNVector3(0, 5.55, -17.5), SCNVector3(21, 0.28, 23), dark)
        addBox(root, "west_lobby_wall", SCNVector3(-10.4, 2.8, -17.5), SCNVector3(0.45, 5.5, 23), concrete)
        addBox(root, "east_lobby_wall", SCNVector3(10.4, 2.8, -17.5), SCNVector3(0.45, 5.5, 23), concrete)
        // Three full-height door openings connect the lobby to the generator room,
        // central corridor and operations room. Their collision volumes mirror these exact spans.
        addBox(root, "lobby_back_west_pier", SCNVector3(-10.0, 2.8, -29.0), SCNVector3(0.8, 5.5, 0.45), concrete)
        addBox(root, "lobby_back_west_center", SCNVector3(-5.0, 2.8, -29.0), SCNVector3(2.8, 5.5, 0.45), concrete)
        addBox(root, "lobby_back_east_center", SCNVector3(5.0, 2.8, -29.0), SCNVector3(2.8, 5.5, 0.45), concrete)
        addBox(root, "lobby_back_east_pier", SCNVector3(10.0, 2.8, -29.0), SCNVector3(0.8, 5.5, 0.45), concrete)
        addBox(root, "lobby_back_lintel", SCNVector3(0, 5.0, -29), SCNVector3(20.8, 1.2, 0.45), concrete)
        addBox(root, "generator_threshold_floor", SCNVector3(-8.35, 0.02, -29.9), SCNVector3(2.5, 0.28, 1.8), steel)
        addBox(root, "operations_threshold_floor", SCNVector3(8.35, 0.02, -29.9), SCNVector3(2.5, 0.28, 1.8), steel)

        // Corridor is a connecting space, not the whole game. Side rooms have distinct floor plans.
        addBox(root, "corridor_floor", SCNVector3(0, 0.02, -42), SCNVector3(8.2, 0.28, 27), steel)
        addBox(root, "corridor_ceiling", SCNVector3(0, 5.45, -42), SCNVector3(8.2, 0.28, 27), dark)
        addBox(root, "corridor_west", SCNVector3(-4.15, 2.75, -42), SCNVector3(0.35, 5.4, 27), concrete)
        addBox(root, "corridor_east", SCNVector3(4.15, 2.75, -42), SCNVector3(0.35, 5.4, 27), concrete)
        addBox(root, "far_wall_left", SCNVector3(-3.2, 2.75, -55.4), SCNVector3(1.8, 5.4, 0.35), concrete)
        addBox(root, "far_wall_right", SCNVector3(3.2, 2.75, -55.4), SCNVector3(1.8, 5.4, 0.35), concrete)

        // Generator room opens on the left side of the corridor.
        addBox(root, "generator_floor", SCNVector3(-10.1, 0.02, -39.8), SCNVector3(12, 0.28, 18), steel)
        addBox(root, "generator_ceiling", SCNVector3(-10.1, 5.45, -39.8), SCNVector3(12, 0.28, 18), dark)
        addBox(root, "generator_west_wall", SCNVector3(-16.1, 2.75, -39.8), SCNVector3(0.35, 5.4, 18), concrete)
        addBox(root, "generator_back_wall", SCNVector3(-10.1, 2.75, -48.8), SCNVector3(12, 5.4, 0.35), concrete)
        addBox(root, "generator_front_left", SCNVector3(-14.6, 2.75, -30.8), SCNVector3(3, 5.4, 0.35), concrete)
        addBox(root, "generator_front_right", SCNVector3(-5.6, 2.75, -30.8), SCNVector3(3, 5.4, 0.35), concrete)

        // Operations room on the right, with a bank of dead monitors and a second fuse.
        addBox(root, "ops_floor", SCNVector3(10.1, 0.02, -40.0), SCNVector3(12, 0.28, 18), steel)
        addBox(root, "ops_ceiling", SCNVector3(10.1, 5.45, -40.0), SCNVector3(12, 0.28, 18), dark)
        addBox(root, "ops_east_wall", SCNVector3(16.1, 2.75, -40.0), SCNVector3(0.35, 5.4, 18), concrete)
        addBox(root, "ops_back_wall", SCNVector3(10.1, 2.75, -49.0), SCNVector3(12, 5.4, 0.35), concrete)
        addBox(root, "ops_front_left", SCNVector3(5.6, 2.75, -31.0), SCNVector3(3, 5.4, 0.35), concrete)
        addBox(root, "ops_front_right", SCNVector3(14.6, 2.75, -31.0), SCNVector3(3, 5.4, 0.35), concrete)

        // Structural ribs, pipework and cable trays break up repeated silhouettes.
        for i in 0..<6 {
            let z = -11.0 - Float(i) * 3.0
            addBox(root, "ceiling_beam_\(i)", SCNVector3(0, 5.1, z), SCNVector3(20.3, 0.25, 0.35), steel)
            addCylinder(root, "pipe_\(i)", SCNVector3(-8.8, 4.65, z - 1.2), 0.075, 3.3, rust, vertical: false)
            addCylinder(root, "pipe_\(i)_b", SCNVector3(8.6, 4.5, z - 1.2), 0.055, 3.1, steel, vertical: false)
        }
        for i in 0..<5 {
            addCeilingLamp(root, at: SCNVector3(Float(i % 2) * 3.4 - 1.7, 5.22, -11.5 - Float(i) * 7.4), lens: cyan)
        }
        addCeilingLamp(root, at: SCNVector3(-10.2, 5.22, -39.8), lens: cyan)
        addCeilingLamp(root, at: SCNVector3(10.2, 5.22, -40.0), lens: red)

        // Lived-in props: reception, cabinets, crates, benches, wall panels, exposed conduits.
        addDesk(root, at: SCNVector3(0, 0.62, -21.2), steel: steel, dark: dark, screen: cyan)
        addCabinet(root, at: SCNVector3(-7.5, 1.1, -12.8), steel: steel, rust: rust)
        addCabinet(root, at: SCNVector3(7.5, 1.1, -12.8), steel: steel, rust: rust)
        addBench(root, at: SCNVector3(-6.5, 0.45, -25.0), steel: steel, dark: dark)
        addBench(root, at: SCNVector3(6.5, 0.45, -25.0), steel: steel, dark: dark)
        for i in 0..<4 {
            addCrate(root, at: SCNVector3(-13.8 + Float(i % 2) * 2.0, 0.75, -34.0 - Float(i / 2) * 2.1), steel: steel, rust: rust)
        }
        addMonitorBank(root, at: SCNVector3(10.2, 1.7, -47.7), steel: steel, dark: dark, cyan: cyan, red: red)
        addGeneratorModel(root, at: SCNVector3(-10.2, 0, -39.5), steel: steel, rust: rust, cyan: cyan)
        addRadioDesk(root, at: SCNVector3(0, 0, -52.0), steel: steel, dark: dark, cyan: cyan)

        // Heater, fuel fuses and interactive equipment have deliberately bright, readable accents.
        let heater = addHeater(root, at: SCNVector3(3.4, 0, -17.0), steel: steel, red: red)
        objects.append(WorldInteractable(node: heater, kind: .heater, title: "ЗАПУСТИТЬ НАГРЕВАТЕЛЬ"))
        let fuseA = addFuse(root, at: SCNVector3(-6.2, 1.08, -20.7), cyan: cyan, steel: steel)
        objects.append(WorldInteractable(node: fuseA, kind: .fuse, title: "ПРЕДОХРАНИТЕЛЬ"))
        let fuseB = addFuse(root, at: SCNVector3(12.5, 1.1, -44.0), cyan: cyan, steel: steel)
        objects.append(WorldInteractable(node: fuseB, kind: .fuse, title: "ПРЕДОХРАНИТЕЛЬ"))
        let generator = root.childNode(withName: "generator_interaction", recursively: true) ?? SCNNode()
        generator.position = SCNVector3(-7.0, 1.2, -38.0)
        objects.append(WorldInteractable(node: generator, kind: .generator, title: "ЗАПУСТИТЬ ГЕНЕРАТОР"))
        let radio = root.childNode(withName: "radio_interaction", recursively: true) ?? SCNNode()
        radio.position = SCNVector3(0, 1.2, -51.0)
        objects.append(WorldInteractable(node: radio, kind: .radio, title: "ВЫЗВАТЬ ДИСПЕТЧЕРА"))

        // Solid collision volumes match the visible walls and architectural openings.
        collisions += [
            CollisionBlock(x: -10.2, z: -5.8, halfWidth: 7.8, halfDepth: 0.6),
            CollisionBlock(x: 10.2, z: -5.8, halfWidth: 7.8, halfDepth: 0.6),
            CollisionBlock(x: 0, z: -5.42, halfWidth: 2.4, halfDepth: 0.1),
            CollisionBlock(x: -10.4, z: -17.5, halfWidth: 0.42, halfDepth: 11.2),
            CollisionBlock(x: 10.4, z: -17.5, halfWidth: 0.42, halfDepth: 11.2),
            CollisionBlock(x: -10.0, z: -29.0, halfWidth: 0.4, halfDepth: 0.28),
            CollisionBlock(x: -5.0, z: -29.0, halfWidth: 1.4, halfDepth: 0.28),
            CollisionBlock(x: 5.0, z: -29.0, halfWidth: 1.4, halfDepth: 0.28),
            CollisionBlock(x: 10.0, z: -29.0, halfWidth: 0.4, halfDepth: 0.28),
            CollisionBlock(x: -4.15, z: -42, halfWidth: 0.35, halfDepth: 13.5),
            CollisionBlock(x: 4.15, z: -42, halfWidth: 0.35, halfDepth: 13.5),
            CollisionBlock(x: -16.1, z: -39.8, halfWidth: 0.35, halfDepth: 9),
            CollisionBlock(x: -10.1, z: -48.8, halfWidth: 6, halfDepth: 0.35),
            CollisionBlock(x: -14.6, z: -30.8, halfWidth: 1.5, halfDepth: 0.35),
            CollisionBlock(x: -5.6, z: -30.8, halfWidth: 1.5, halfDepth: 0.35),
            CollisionBlock(x: 16.1, z: -40, halfWidth: 0.35, halfDepth: 9),
            CollisionBlock(x: 10.1, z: -49, halfWidth: 6, halfDepth: 0.35),
            CollisionBlock(x: 5.6, z: -31, halfWidth: 1.5, halfDepth: 0.35),
            CollisionBlock(x: 14.6, z: -31, halfWidth: 1.5, halfDepth: 0.35)
        ]
        return StationWorldResult(interactables: objects, collisions: collisions)
    }

    private static func material(asset: String, tint: UIColor, roughness: CGFloat, metalness: CGFloat = 0) -> SCNMaterial {
        let material = SCNMaterial()
        material.lightingModel = .physicallyBased

        if let albedo = texture("\(asset)_albedo") {
            material.diffuse.contents = albedo
        } else {
            material.diffuse.contents = tint
        }
        if let normal = texture("\(asset)_normal") {
            material.normal.contents = normal
        }
        if let roughnessMap = texture("\(asset)_roughness") {
            material.roughness.contents = roughnessMap
        } else {
            material.roughness.contents = NSNumber(value: Double(roughness))
        }
        if let metalnessMap = texture("\(asset)_metalness") {
            material.metalness.contents = metalnessMap
        } else {
            material.metalness.contents = NSNumber(value: Double(metalness))
        }
        if let ambientOcclusion = texture("\(asset)_ao") {
            material.ambientOcclusion.contents = ambientOcclusion
        }

        let textureProperties = [
            material.diffuse, material.normal, material.roughness,
            material.metalness, material.ambientOcclusion
        ]
        for property in textureProperties {
            property.wrapS = .repeat
            property.wrapT = .repeat
            property.contentsTransform = SCNMatrix4MakeScale(3, 3, 1)
        }
        material.isDoubleSided = true
        return material
    }

    private static func texture(_ name: String) -> UIImage? {
        let bundle = Bundle.main
        let url = bundle.url(forResource: name, withExtension: "jpg", subdirectory: "Textures")
            ?? bundle.url(forResource: name, withExtension: "png", subdirectory: "Textures")
        return url.flatMap { UIImage(contentsOfFile: $0.path) }
    }

    private static func plain(_ color: UIColor, roughness: CGFloat, metalness: CGFloat = 0) -> SCNMaterial {
        let m = SCNMaterial()
        m.lightingModel = .physicallyBased
        m.diffuse.contents = color
        m.roughness.contents = NSNumber(value: Double(roughness))
        m.metalness.contents = NSNumber(value: Double(metalness))
        return m
    }

    private static func emissive(_ color: UIColor, intensity: CGFloat) -> SCNMaterial {
        let m = plain(color, roughness: 0.3)
        m.emission.contents = color
        m.emission.intensity = intensity
        return m
    }

    @discardableResult
    private static func addBox(_ root: SCNNode, _ name: String, _ position: SCNVector3,
                               _ size: SCNVector3, _ material: SCNMaterial, bevel: CGFloat = 0.025) -> SCNNode {
        let n = SCNNode(geometry: SCNBox(width: CGFloat(size.x), height: CGFloat(size.y), length: CGFloat(size.z), chamferRadius: bevel))
        n.name = name
        n.position = position
        n.geometry?.materials = [material]
        root.addChildNode(n)
        return n
    }

    private static func addCylinder(_ root: SCNNode, _ name: String, _ position: SCNVector3,
                                    _ radius: CGFloat, _ length: CGFloat, _ material: SCNMaterial, vertical: Bool = true) {
        let n = SCNNode(geometry: SCNCylinder(radius: radius, height: length))
        n.name = name
        n.position = position
        n.geometry?.materials = [material]
        if !vertical { n.eulerAngles.z = .pi / 2 }
        root.addChildNode(n)
    }

    private static func addSphere(_ root: SCNNode, _ name: String, _ position: SCNVector3, _ radius: CGFloat, _ material: SCNMaterial) -> SCNNode {
        let n = SCNNode(geometry: SCNSphere(radius: radius))
        n.name = name
        n.position = position
        n.geometry?.materials = [material]
        root.addChildNode(n)
        return n
    }

    private static func addText(_ root: SCNNode, _ text: String, at position: SCNVector3, size: CGFloat, material: SCNMaterial) {
        let geometry = SCNText(string: text, extrusionDepth: 0.01)
        geometry.font = UIFont.monospacedSystemFont(ofSize: size, weight: .semibold)
        geometry.flatness = 0.15
        geometry.firstMaterial = material
        let node = SCNNode(geometry: geometry)
        node.position = position
        node.scale = SCNVector3(0.01, 0.01, 0.01)
        node.eulerAngles.y = .pi
        root.addChildNode(node)
    }

    private static func addDish(_ root: SCNNode, at position: SCNVector3, material: SCNMaterial) {
        let dish = addSphere(root, "satellite_dish", position, 2.2, material)
        dish.scale = SCNVector3(1.45, 0.16, 1.0)
        dish.eulerAngles.x = -0.18
        addCylinder(root, "dish_pedestal", SCNVector3(position.x, position.y - 1.2, position.z), 0.12, 2.1, material)
    }

    private static func addPoleLight(_ root: SCNNode, at position: SCNVector3, steel: SCNMaterial, cyan: SCNMaterial) {
        addCylinder(root, "floodlight_pole", SCNVector3(position.x, position.y / 2, position.z), 0.1, CGFloat(position.y), steel)
        let lamp = addBox(root, "floodlight", SCNVector3(position.x, position.y, position.z), SCNVector3(1.2, 0.18, 0.32), cyan)
        let light = SCNLight()
        light.type = .spot
        light.intensity = 950
        light.color = UIColor(red: 0.48, green: 0.78, blue: 0.91, alpha: 1)
        light.spotInnerAngle = 45
        light.spotOuterAngle = 85
        light.attenuationEndDistance = 36
        light.castsShadow = true
        let node = SCNNode()
        node.light = light
        node.position = SCNVector3(0, -0.2, 0)
        node.eulerAngles.x = -.pi / 2
        lamp.addChildNode(node)
    }

    private static func addCeilingLamp(_ root: SCNNode, at position: SCNVector3, lens: SCNMaterial) {
        addBox(root, "ceiling_light_housing", position, SCNVector3(2.2, 0.12, 0.38), plain(UIColor.darkGray, roughness: 0.8, metalness: 0.6))
        let panel = addBox(root, "ceiling_light_lens", SCNVector3(position.x, position.y - 0.09, position.z), SCNVector3(1.8, 0.035, 0.25), lens)
        let light = SCNLight()
        light.type = .omni
        light.color = UIColor(red: 0.42, green: 0.78, blue: 0.88, alpha: 1)
        light.intensity = 180
        light.attenuationEndDistance = 9
        let node = SCNNode()
        node.light = light
        node.position = SCNVector3(0, -0.2, 0)
        panel.addChildNode(node)
    }

    private static func addDesk(_ root: SCNNode, at p: SCNVector3, steel: SCNMaterial, dark: SCNMaterial, screen: SCNMaterial) {
        addBox(root, "reception_top", SCNVector3(p.x, p.y + 0.82, p.z), SCNVector3(5.2, 0.18, 1.1), steel)
        addBox(root, "reception_front", SCNVector3(p.x, p.y + 0.38, p.z + 0.42), SCNVector3(5.0, 0.78, 0.16), dark)
        for x in [-2.2 as Float, 2.2] {
            addBox(root, "desk_leg", SCNVector3(p.x + x, p.y + 0.42, p.z), SCNVector3(0.12, 0.82, 0.85), steel)
        }
        let monitor = addBox(root, "reception_monitor", SCNVector3(p.x, p.y + 1.55, p.z - 0.18), SCNVector3(1.5, 0.9, 0.12), dark)
        monitor.eulerAngles.x = -0.12
        addBox(root, "reception_screen", SCNVector3(p.x, p.y + 1.56, p.z - 0.11), SCNVector3(1.3, 0.7, 0.025), screen)
        addBox(root, "keyboard", SCNVector3(p.x, p.y + 0.95, p.z - 0.48), SCNVector3(0.95, 0.06, 0.32), dark)
    }

    private static func addCabinet(_ root: SCNNode, at p: SCNVector3, steel: SCNMaterial, rust: SCNMaterial) {
        addBox(root, "storage_cabinet", SCNVector3(p.x, p.y + 1.0, p.z), SCNVector3(1.4, 2.0, 0.72), steel)
        for level in 0..<4 {
            addBox(root, "cabinet_shelf", SCNVector3(p.x, p.y + 0.4 + Float(level) * 0.42, p.z - 0.38), SCNVector3(1.28, 0.045, 0.06), rust)
        }
        for side in [-1.0, 1.0] {
            addCylinder(root, "cabinet_handle", SCNVector3(p.x + Float(side) * 0.36, p.y + 1.1, p.z - 0.42), 0.025, 0.32, rust)
        }
    }

    private static func addBench(_ root: SCNNode, at p: SCNVector3, steel: SCNMaterial, dark: SCNMaterial) {
        addBox(root, "bench_seat", SCNVector3(p.x, p.y + 0.42, p.z), SCNVector3(3.2, 0.16, 0.72), dark)
        for x in [-1.35 as Float, 1.35] {
            addBox(root, "bench_leg", SCNVector3(p.x + x, p.y + 0.2, p.z), SCNVector3(0.12, 0.42, 0.64), steel)
        }
        addBox(root, "bench_back", SCNVector3(p.x, p.y + 1.0, p.z + 0.28), SCNVector3(3.2, 0.8, 0.12), steel)
    }

    private static func addCrate(_ root: SCNNode, at p: SCNVector3, steel: SCNMaterial, rust: SCNMaterial) {
        addBox(root, "cargo_crate", SCNVector3(p.x, p.y, p.z), SCNVector3(1.45, 1.35, 1.35), steel)
        for i in 0..<3 {
            addBox(root, "crate_rib", SCNVector3(p.x - 0.53 + Float(i) * 0.53, p.y, p.z - 0.69), SCNVector3(0.09, 1.3, 0.06), rust)
        }
        addBox(root, "crate_latch", SCNVector3(p.x, p.y, p.z - 0.75), SCNVector3(0.24, 0.2, 0.06), rust)
    }

    private static func addMonitorBank(_ root: SCNNode, at p: SCNVector3, steel: SCNMaterial, dark: SCNMaterial, cyan: SCNMaterial, red: SCNMaterial) {
        addBox(root, "ops_console", SCNVector3(p.x, 0.85, p.z), SCNVector3(5.2, 1.6, 0.95), steel)
        for i in 0..<4 {
            let x = p.x - 1.85 + Float(i) * 1.23
            addBox(root, "ops_monitor_frame", SCNVector3(x, 2.35, p.z - 0.12), SCNVector3(1.08, 1.05, 0.14), dark)
            addBox(root, "ops_monitor_glass", SCNVector3(x, 2.35, p.z - 0.035), SCNVector3(0.92, 0.86, 0.035), i == 2 ? red : cyan)
            addBox(root, "ops_keypad", SCNVector3(x, 1.72, p.z - 0.58), SCNVector3(0.72, 0.08, 0.32), dark)
        }
    }

    private static func addGeneratorModel(_ root: SCNNode, at p: SCNVector3, steel: SCNMaterial, rust: SCNMaterial, cyan: SCNMaterial) {
        addBox(root, "generator_base", SCNVector3(p.x, 0.35, p.z), SCNVector3(4.6, 0.7, 2.3), darkGenerator())
        addBox(root, "generator_body", SCNVector3(p.x, 1.45, p.z), SCNVector3(4.2, 1.7, 2.0), steel)
        addBox(root, "generator_top", SCNVector3(p.x, 2.35, p.z), SCNVector3(4.0, 0.12, 1.9), rust)
        for i in 0..<6 {
            addBox(root, "generator_vent", SCNVector3(p.x - 1.25 + Float(i) * 0.5, 1.5, p.z - 1.03), SCNVector3(0.16, 0.9, 0.08), darkGenerator())
        }
        addCylinder(root, "generator_rotor", SCNVector3(p.x + 1.55, 1.52, p.z - 0.12), 0.62, 0.25, rust)
        for i in 0..<4 {
            let blade = addBox(root, "generator_blade", SCNVector3(p.x + 1.55, 1.52, p.z - 0.28), SCNVector3(0.12, 0.95, 0.08), steel)
            blade.eulerAngles.z = Float(i) * .pi / 2
        }
        addBox(root, "generator_status", SCNVector3(p.x - 1.6, 1.92, p.z - 1.08), SCNVector3(0.58, 0.26, 0.08), cyan)
        let lever = addBox(root, "generator_lever", SCNVector3(p.x - 1.45, 1.15, p.z - 1.18), SCNVector3(0.12, 0.85, 0.14), rust)
        lever.name = "generator_lever"
        let marker = SCNNode()
        marker.name = "generator_interaction"
        marker.position = SCNVector3(p.x + 3.4, 1.3, p.z + 1.1)
        root.addChildNode(marker)
    }

    private static func darkGenerator() -> SCNMaterial {
        plain(UIColor(red: 0.035, green: 0.055, blue: 0.062, alpha: 1), roughness: 0.58, metalness: 0.72)
    }

    private static func addRadioDesk(_ root: SCNNode, at p: SCNVector3, steel: SCNMaterial, dark: SCNMaterial, cyan: SCNMaterial) {
        addBox(root, "radio_desk", SCNVector3(p.x, 0.8, p.z), SCNVector3(5.2, 1.5, 1.1), steel)
        addBox(root, "radio_unit", SCNVector3(p.x, 1.78, p.z - 0.22), SCNVector3(2.4, 0.62, 0.75), dark)
        addBox(root, "radio_screen", SCNVector3(p.x - 0.25, 1.82, p.z - 0.61), SCNVector3(1.1, 0.42, 0.04), cyan)
        for i in 0..<4 {
            addCylinder(root, "radio_knob", SCNVector3(p.x + 0.72 + Float(i) * 0.3, 1.78, p.z - 0.66), 0.09, 0.12, steel)
        }
        addCylinder(root, "radio_antenna", SCNVector3(p.x - 1.0, 2.62, p.z - 0.28), 0.035, 1.35, steel)
        let marker = SCNNode()
        marker.name = "radio_interaction"
        marker.position = SCNVector3(p.x, 1.2, p.z + 1.0)
        root.addChildNode(marker)
    }

    private static func addHeater(_ root: SCNNode, at p: SCNVector3, steel: SCNMaterial, red: SCNMaterial) -> SCNNode {
        addBox(root, "heater_body", SCNVector3(p.x, 0.9, p.z), SCNVector3(1.5, 1.6, 0.52), steel)
        for i in 0..<7 {
            addBox(root, "heater_fin", SCNVector3(p.x - 0.55 + Float(i) * 0.18, 0.9, p.z - 0.28), SCNVector3(0.07, 1.3, 0.12), red)
        }
        let switchNode = addBox(root, "heater_switch", SCNVector3(p.x + 0.55, 1.45, p.z - 0.34), SCNVector3(0.22, 0.3, 0.08), red)
        let marker = SCNNode()
        marker.name = "heater_interaction"
        marker.position = SCNVector3(p.x, 1.0, p.z + 0.85)
        root.addChildNode(marker)
        switchNode.name = "heater_switch"
        return marker
    }

    private static func addFuse(_ root: SCNNode, at p: SCNVector3, cyan: SCNMaterial, steel: SCNMaterial) -> SCNNode {
        let fuse = SCNNode()
        fuse.name = "fuse_pickup"
        let body = SCNNode(geometry: SCNCylinder(radius: 0.12, height: 0.66))
        body.geometry?.materials = [cyan]
        body.eulerAngles.z = .pi / 2
        fuse.addChildNode(body)
        let capA = SCNNode(geometry: SCNCylinder(radius: 0.15, height: 0.12))
        capA.geometry?.materials = [steel]
        capA.position.x = -0.34
        capA.eulerAngles.z = .pi / 2
        fuse.addChildNode(capA)
        let capB = capA.clone()
        capB.position.x = 0.34
        fuse.addChildNode(capB)
        fuse.position = p
        root.addChildNode(fuse)
        return fuse
    }
}
