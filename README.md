# YŌHAKU — The White Silence

A native iOS first-person survival-horror prototype set at a remote polar research facility. The current playable slice focuses on the exterior approach, the glass airlock, the reception hall, the generator room and operations room.

## Current gameplay slice

- First-person touch look with adjustable sensitivity and a separate movement joystick.
- Temperature survival: exposure to sub-zero weather gradually lowers core temperature; sprinting accelerates heat loss; an activated heater creates a local recovery zone.
- Cold impairment: movement speed drops as body temperature falls; the camera develops a cold tremor and the image becomes increasingly blurred.
- Hypothermia collapse: the player falls, the view loses focus, eyelids close, and the creature is revealed above the player before the scene fades.
- Two physical fuse pickups, a generator start sequence, a radio contact sequence and a heater interaction.
- During equipment interactions the camera remains movable through a 220-degree arc. On release it eases back to a small directional offset rather than snapping to center.
- The Listener has a distant peek/scare routine and a pursuit state after the generator is restored.
- Local save data, pause, settings exit, sensitivity, joystick size, vertical-look inversion and sound controls.

## Build

The GitHub Actions workflow starts a separate build for every push to main. It has no concurrency group, so a newer commit neither cancels nor serializes an already-started build.

1. Open Actions and select Build iOS.
2. Select the run associated with the desired commit.
3. Download YOHaku-unsigned-IPA.

The workflow prepares the supplied icon, fetches small PBR texture maps, generates the Xcode project with XcodeGen, builds for a generic iOS device and packages an unsigned IPA. Installation on a physical iPhone still requires signing with an Apple Developer certificate and provisioning profile.

## Visual assets and credits

The supplied station artwork is used as the app icon and menu key art. The build downloads 1K diffuse, normal, roughness, metalness and ambient-occlusion maps where available for concrete, painted steel, snow and weathered rust from Poly Haven. Poly Haven materials are CC0. The project includes this credit in the source tree and settings.

Poly Haven asset library: https://polyhaven.com
API documentation: https://polyhaven.com/our-api

Station geometry, equipment assembly, creature assembly, lighting setup and game code are original project content.

## Project layout

- Sources/App — app entry point
- Sources/Core — progression, persistence and settings
- Sources/Engine — SceneKit renderer, survival simulation, creature logic and station scene
- Sources/UI — menu, settings, HUD, touch controls and pause overlays
- Scripts/prepare_assets.py — icon and texture preparation
- project.yml — XcodeGen definition

## Platform

- iOS 17+
- Swift 5
- SwiftUI, SceneKit and AVFoundation
- Landscape iPhone gameplay
