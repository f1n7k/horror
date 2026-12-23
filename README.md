# YŌHAKU

A native iOS first-person horror game built around procedural geometry and runtime-generated sound. The project intentionally contains no imported 3D models, image textures, animation packs, music files, or sound-effect files: the environment, props, creature, materials, lighting, and audio are assembled or synthesized by Swift code.

## Project status

This is the first playable foundation: a four-act, 32-room campaign structure, touch movement and look controls, sprint, flashlight and battery management, health, interactable pickups and journal entries, a pursuing procedural creature, signal-sequence puzzles, three difficulty settings, and local save data.

The campaign is designed around a roughly three-hour first playthrough, but the actual duration and balance still need on-device playtesting. The source has been syntax-checked; it has not yet been compiled or profiled with Xcode on a physical iPhone.

## Requirements

- macOS with Xcode 15 or newer
- iOS 17 or newer
- XcodeGen

## Build through GitHub Actions

The repository includes `.github/workflows/build.yml`. It is deliberately **manual-only**: commits do not start builds automatically.

1. Open the repository's **Actions** tab.
2. Select **Build iOS**.
3. Press **Run workflow** and confirm the `main` branch.
4. When the run finishes, open it and download the `YOHaku-unsigned-IPA` artifact.

The workflow generates the Xcode project with XcodeGen, builds for a generic iOS device, and packages the app as an unsigned IPA. This verifies compilation on a GitHub-hosted macOS runner without requiring a Mac locally.

**Signing note:** the produced IPA is unsigned. It is a build artifact, not a directly installable App Store/TestFlight package. Installing it on a physical iPhone requires signing with an Apple Developer certificate and a matching provisioning profile. Those credentials are not stored in this repository.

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
