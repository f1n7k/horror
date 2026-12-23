# YŌHAKU

A native iOS first-person horror game built around procedural geometry and runtime-generated sound. The project intentionally contains no imported 3D models, image textures, animation packs, music files, or sound-effect files: the environment, props, creature, materials, lighting, and audio are assembled or synthesized by Swift code.

## Project status

This is the first playable foundation: a four-act, 32-room campaign structure, touch movement and look controls, sprint, flashlight and battery management, health, interactable pickups and journal entries, a pursuing procedural creature, signal-sequence puzzles, three difficulty settings, and local save data.

The campaign is designed around a roughly three-hour first playthrough, but the actual duration and balance still need on-device playtesting. The source has been syntax-checked; it has not yet been compiled or profiled with Xcode on a physical iPhone.

## Requirements

- macOS with Xcode 15 or newer
- iOS 17 or newer
- XcodeGen

## Generate and open the Xcode project

```bash
brew install xcodegen
xcodegen generate
open YOHaku.xcodeproj
```

Select an iPhone simulator or connected device, set your signing team if Xcode requests it, and run the `YOHaku` scheme.

## Structure

- `Sources/App` — SwiftUI application entry point
- `Sources/Core` — progression, save data, journal archive, puzzle sequences
- `Sources/Engine` — SceneKit world generation, first-person controller, creature behaviour, synthesized audio
- `Sources/UI` — menu, HUD, touch controls, pause, journal, settings and puzzle interfaces
- `project.yml` — XcodeGen project definition

## Notes

- Save data is stored locally in `UserDefaults`; no account or server is required.
- All scene content is generated at runtime. There are no external asset dependencies.
- No GitHub Actions workflow is included. In particular, this repository intentionally does not contain `build.yml`.
