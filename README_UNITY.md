# YŌHAKU — Unity foundation

The Unity project is being introduced on the `unity-foundation` branch. The existing Swift/SceneKit prototype on `main` is intentionally preserved.

## Editor version

Unity **6000.6.12f1 (Unity 6.7 LTS)** with the Universal Render Pipeline package.

Install Unity Hub, sign in, activate Unity Personal, then install this Editor version with **iOS Build Support**. Open the repository root as the Unity project.

## First launch

The first editor launch imports the project. In the Unity menu choose:

`YOHaku → Generate Prototype Scene`

This creates `Assets/Scenes/YOHaku_Prototype.unity`, copies the currently tracked ambience audio into Resources, configures URP and sets the iOS player defaults.

The first scene is a playable blockout used to verify touch movement, look, flashlight, cold exposure, heartbeat feedback and ambience transitions. It is not the final station art. The generated Claude station and Listener FBX assets will be integrated after their Blender scripts have been validated.

## Controls

- Mobile: dynamic joystick on the left half; drag on the right half to look.
- Sprint and flashlight buttons are on the right side.
- Editor: WASD, hold right mouse button to look, Left Shift to sprint, F to toggle flashlight.

## Audio

Ambience is loaded from `Assets/Resources/Sounds/Ambience`. The editor bootstrap copies files from the repository's `Sounds/Ambience` folder. The heartbeat is a one-shot loaded from `Assets/Resources/Sounds/Player/PLAYER_Heartbeat_OneShot` when that file is added later.

## GitHub Actions

`.github/workflows/unity-ios.yml` exports an Xcode project using GameCI. Before the job can build, add these repository secrets under **Settings → Secrets and variables → Actions**:

- `UNITY_LICENSE`: complete contents of the Unity Personal `.ulf` file.
- `UNITY_EMAIL`: email of the Unity account.
- `UNITY_PASSWORD`: password of the Unity account.

Do not commit the license or credentials. If secrets are absent, the workflow reports that CI is not activated and exits without attempting a licensed build.

The Linux GameCI job exports an Xcode project, not a signed IPA. Xcode compilation and Apple code signing are a separate macOS step and require an Apple signing setup.

## Current limitations

- The scene is a first playable blockout, not final station geometry.
- The Claude Blender scripts have not yet been executed or validated.
- Creature AI, doors, generator puzzle, radio sequence, objectives, save system, final UI, and Apple signing are not included in this foundation commit.
