# SUPER LUDO PRO — Unity Android Project

- Unity Editor: 6000.6.1211f1
- Unity project root: `UnityProject/`
- Main scene: `Assets/Scenes/Main.unity`
- Android application ID: `com.superludopro.game`
- Orientation: Landscape

## Current offline game features
- Procedurally generated 3D square board and four colored cartoon-style characters
- 2-player (Red vs Yellow), 3-player and 4-player local pass-and-play modes
- Dice roll and token selection
- A maximum of two consecutive sixes; after two sixes the next dice result is limited to 1–5
- Six required to leave home, safe squares, token capture, home lanes, exact finish and winner detection
- Basic token hop movement animation
- Procedural UI sound tones with a sound toggle
- Main menu, settings panel and new-game/reset flow

## Build setup
Unity Cloud Build:
- Repository: `Arun7903/SUPER-LUDO-PRO`
- Branch: `main`
- Project subfolder: `UnityProject`
- Build target: Android

The Editor setup script sets the Android package ID, landscape orientation and main build scene when Unity loads the project.

## Not yet complete / must not be represented as finished
- Online multiplayer: no room/lobby service, networking transport, authoritative server, matchmaking or reconnect handling is implemented.
- Art is procedural prototype geometry, not final polished 3D character models.
- Movement is a simple hop, not a full walk-cycle animation.
- Audio is generated UI tones, not a complete sound/music pack.
- The project has not yet passed a successful Unity Cloud compile or on-device gameplay test.

Build only after reviewing the Unity Cloud logs. After a successful build, install the APK and test every player mode and game rule on Android before release.
