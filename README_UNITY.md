# YŌHAKU — Unity foundation

The Unity project is being introduced on the `unity-foundation` branch. The existing Swift/SceneKit prototype on `main` is intentionally preserved.

## Editor version

Unity **6000.6.12f1 (Unity 6.6)** with the Universal Render Pipeline package.

Install Unity Hub, sign in, activate Unity Personal, then install this Editor version with **iOS Build Support**. Open the repository root as the Unity project.

## First launch

The first editor launch imports the project. In the Unity menu choose:

`YOHaku → Generate Prototype Scene`

This creates `Assets/Scenes/YOHaku_Prototype.unity`, copies ambience and soundtrack files into Resources, configures URP and sets the iOS player defaults.

The generated prototype scene initially uses simple geometry to verify movement, look, flashlight, cold exposure, heartbeat feedback and ambience. The import and assembly steps below replace that temporary geometry with the validated Claude station and Listener assets. Their FBX, Blend sources, reports, and texture sets are tracked under `models_claudeSonnet5-5/`.

## Import Claude models

After the first scene has been generated and Unity has finished compiling editor scripts:

1. Choose `YOHaku → 1. Import Claude Models And Textures`. This copies the generated FBX files and texture folders into `Assets/YOHaku/Station` and `Assets/YOHaku/Listener`.
2. Choose `YOHaku → 2. Build Station Prefab`.
3. Choose `YOHaku → 3. Build Listener Prefab And Animator`. This creates the Listener prefab and a Generic Animator Controller with the seven imported clips.
4. Choose `YOHaku → 4. Assemble Playable Episode`. This replaces the temporary blockout roots with the Claude station prefab, places the player and Listener at the FBX spawn markers, wires the gameplay systems, and adds the title/pause menu.
5. Keep the original `.blend` sources under `models_claudeSonnet5-5/`; they are not copied into Unity Assets.

The station importer creates collision proxies, doors with smooth hinge rotation, breaker/radio interaction targets, point lights and LOD groups where the FBX provides LOD meshes. The Listener uses Generic rig import so the long-neck and extreme poses remain faithful. Its runtime brain crossfades among Idle, Stalk, Walk, Run, Crawl, Lunge and StandOver. The first playable episode objective is: engage three generator breakers, start the diesel generator, send an emergency radio transmission from Operations, then escape outside. The flashlight drains its battery while switched on; spare batteries in Storage restore charge. The Listener starts stalking after the diesel generator is started and switches to an active hunt after the radio transmission.

## Controls

- Start at the YŌHAKU title screen with **Begin Expedition**. Desktop pause: Escape; mobile pause: the `Ⅱ` button.
- Mobile: dynamic joystick on the left half; drag on the right half to look. Sprint, flashlight, pause, and contextual INTERACT controls are on screen.
- Editor: WASD, hold right mouse button to look, Left Shift to sprint, F to toggle flashlight, E to interact.

## Audio

Ambience is loaded from `Assets/Resources/Sounds/Ambience`. The editor bootstrap copies files from the repository's `Sounds/Ambience` folder. Gemini's `02_Exterior_Blizzard.mp3` and `03_Interior_Abandoned.mp3` are copied from `music_Gemini/` to `Assets/Resources/Sounds/Music` and crossfade when the player enters or leaves the station. The title screen uses `01_MainMenu_ColdSilence.mp3`; starting the episode crossfades to `02_Exterior_Blizzard.mp3`, then to `03_Interior_Abandoned.mp3` when the player enters the station. Footsteps are loaded automatically from `Sounds/Footsteps/{Snow|Metal|Concrete}/` using the `FOOT_<Surface>_<Walk|Run>_01..06` naming convention; missing clips are safely skipped. The heartbeat is a one-shot loaded from `Assets/Resources/Sounds/Player/PLAYER_Heartbeat_OneShot` when that file is added later.

## GitHub Actions

`.github/workflows/unity-ios.yml` exports an Xcode project using GameCI. Before the job can build, add these repository secrets under **Settings → Secrets and variables → Actions**:

- `UNITY_LICENSE`: complete contents of the Unity Personal `.ulf` file.
- `UNITY_EMAIL`: email of the Unity account.
- `UNITY_PASSWORD`: password of the Unity account.

Do not commit the license or credentials. If secrets are absent, the workflow reports that CI is not activated and exits without attempting a licensed build.

The Linux GameCI job exports an Xcode project, not a signed IPA. Xcode compilation and Apple code signing are a separate macOS step and require an Apple signing setup.

## Current limitations

- The current build is a playable first-episode vertical slice, not a finished production game. It now includes a title/pause menu, a four-step escape objective, interactive doors, breaker and generator interactions, a radio transmission, a pursuing creature, flashlight battery pickups, and surface-aware footsteps when clips are supplied.
- The Listener uses a room-linked waypoint graph, local steering, and automatic door opening rather than a baked navigation mesh; pathing through every room still needs playtesting and refinement.
- The generator objective is a three-breaker interaction sequence. Additional inventory, keycards, scripted story events, checkpoint/save flow, and final balancing remain to be built.
- Foot IK, facial blendshapes, ragdoll, creature sound design, detailed jumpscares, and full narrative sequences are not implemented yet.
- The station is still the validated blockout-quality environment. Snow particles, richer snow dressing, environmental storytelling, and door sound/animation polish remain.
- The Linux GameCI workflow exports an Xcode project only. A signed IPA requires a separate macOS/Xcode build and Apple signing setup.
