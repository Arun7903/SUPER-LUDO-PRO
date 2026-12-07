# SUPER LUDO PRO — Unity Android Project

Unity project root: `UnityProject/`
Editor version: `6000.6.1211f1`
Main scene: `Assets/Scenes/Main.unity`

## Included in this build candidate
- Procedurally generated 3D board and four colored cartoon-style pawns
- Local pass-and-play modes for 2, 3 and 4 players
- Dice roll, token selection, six-to-exit, safe squares, captures, home lanes, exact finish, winner detection
- Basic hop movement animation, restart and menu controls
- Android target can be selected in Unity Cloud Build

## Important limitations
This is an offline/local playable build candidate, not a finished commercial release. Online multiplayer is not implemented; it requires a networking backend, room/lobby flow, player synchronization, reconnection handling and server-side validation. Sound toggle is currently a UI setting only; sound assets/audio playback are not yet included. The procedural art is a starter style, not final polished character animation.

## Unity Cloud Build
- Repository: `Arun7903/SUPER-LUDO-PRO`
- Branch: `main`
- Project subfolder: `UnityProject`
- Build target: Android
- Build scene: `Assets/Scenes/Main.unity`

After a successful compile, install and test the APK on a real Android device before treating it as release-ready.
