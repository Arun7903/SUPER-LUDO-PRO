# SUPER LUDO PRO — Unity Android Project

- Unity Editor: 6000.6.1211f1
- Unity project root: `UnityProject/`
- Main scene: `Assets/Scenes/Main.unity`
- Android application ID: `com.superludopro.game`
- Orientation: Landscape

## Offline gameplay in this upgrade branch
- Procedural 3D board with four colored home yards, a 52-space outer track and six-space home lanes
- Four cartoon-style player pawns per color, with head, face, arms and legs built from lightweight primitives
- 2-player (Red vs Yellow), 3-player and 4-player local pass-and-play modes
- Single-player vs computer mode with a lightweight move evaluator that prioritizes leaving the yard, captures, safe squares, progress and finishing
- Animated 3D dice with visible, correctly-counted pip faces (1–6) and individual token selection
- Gold perimeter trim, raised center jewel and visible markers on safe squares
- Six required to leave the yard, safe squares, captures, home lanes, exact finish and winner detection
- A maximum of two consecutive sixes for the same player; the next roll is restricted to 1–5
- Lightweight hop movement, subtle idle animation and a procedural winner celebration
- Procedural UI sound tones with a sound toggle
- Main menu, settings panel and new-game/reset flow

## Build setup
- Unity project root: `UnityProject/`
- Android application ID: `com.superludopro.game`
- Build target: Android
- Orientation: Landscape

`Assets/Editor/LudoBuildSetup.cs` now configures the Android package ID (`com.superludopro.game`), landscape orientation, minimum Android API 23, ARM64 architecture and the Main scene in Build Settings. It runs when the Editor loads and again before an Android build. This branch must still be compiled in Unity 6.6 and tested on a physical Android device before release.

## Online multiplayer status
A Node.js WebSocket room/turn relay and Unity WebSocket client are present. They are still a development scaffold and are not yet a complete, verified online game. Production-authoritative state validation, full Unity UI integration, matchmaking, reconnect/resume and multi-device gameplay QA remain.

## Remaining polish and release checks
- Replace procedural character primitives with final optimized character assets and full walk/victory animations
- Add a polished 3D dice model and complete sound/music pack
- Upgrade the computer opponent from random legal moves to strategic play
- Compile the Unity project, inspect logs, install the APK and test all local player modes and rules on Android
- Complete and security-test online multiplayer before advertising it as playable
