# SUPER LUDO PRO — Unity Android Project

- Unity Editor: 6000.6.1211f1
- Unity project root: `UnityProject/`
- Main scene: `Assets/Scenes/Main.unity`
- Android application ID: `com.superludopro.game`
- Orientation: Landscape

## Current offline game features
- Procedurally generated 3D square board and four colored cartoon-style characters with arms, legs and simple facial features
- 2-player (Red vs Yellow), 3-player and 4-player local pass-and-play modes
- Dice roll and token selection
- A maximum of two consecutive sixes; after two sixes the next dice result is limited to 1–5
- Six required to leave home, safe squares, token capture, home lanes, exact finish and winner detection
- Token hop movement with a simple procedural arm/leg swing animation
- Procedural UI sound tones with a sound toggle
- Main menu, settings panel and new-game/reset flow

## Build setup
Unity Cloud Build:
- Repository: `Arun7903/SUPER-LUDO-PRO`
- Branch: `main`
- Project subfolder: `UnityProject`
- Build target: Android

The Editor setup script sets the Android package ID, landscape orientation and main build scene when Unity loads the project.

## Online multiplayer development
- A Node.js WebSocket room/turn relay MVP is in `server/` and has a Render blueprint.
- A Unity WebSocket client wrapper is in `Assets/Scripts/LudoOnlineClient.cs`; it uses NativeWebSocket from the Unity Package Manager.
- Before connecting, deploy `server/` to Render and replace the placeholder URL in the client with the service's `wss://` URL.
- Online room creation/joining and authoritative dice/token state synchronization are wired into the Unity game script. The lobby displays the server-reported player list.

## Not yet complete / must not be represented as finished
- Online multiplayer still needs end-to-end testing on two or more Android devices. Player identity, reconnect/resume, matchmaking, and safe handling of a player disconnecting during an active game are not implemented.
- Art is procedural prototype geometry, not final polished 3D character models.
- Movement is a simple hop, not a full walk-cycle animation.
- Audio is generated UI tones, not a complete sound/music pack.
- The project has not yet passed a successful Unity Cloud compile or on-device gameplay test.

Build only after reviewing the Unity Cloud logs. After a successful build, install the APK and test every player mode and game rule on Android before release.
