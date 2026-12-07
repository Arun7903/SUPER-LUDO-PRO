# SUPER LUDO PRO — Unity 3D Prototype

This prototype is isolated on the `unity-3d-prototype` branch. The existing HTML game and its APK branch remain unchanged.

## Open and prepare in Unity
1. Install Unity Hub and Unity 2022.3 LTS with Android Build Support, Android SDK & NDK Tools, and OpenJDK.
2. Add this `Unity3D` folder as a project in Unity Hub and open it.
3. Wait for Unity to import scripts and packages. Fix any Console errors before continuing.
4. In the Unity menu, select **SUPER LUDO → 1. Create Main Scene**. This creates the scene, adds the game controller, and sets the Android package name to `com.superludopro.game`.
5. Open **File → Build Settings**, select **Android**, and press **Switch Platform**.
6. Confirm Android Build Support/SDK/NDK/JDK are installed in Unity Hub. Then select **SUPER LUDO → 2. Build Android APK**.
7. The APK output path is `Builds/Android/SUPER-LUDO-PRO.apk`.

The build menu is an editor helper; it does not run on an Android phone and does not bypass Unity licensing or the need for an installed Unity Editor.

## Implemented prototype rules
- Two-, three-, and four-player local modes (2: RED/YELLOW; 3: RED/BLUE/YELLOW; 4: all teams).
- Four tokens per active team.
- Dice roll and turn rotation; a six is required to leave the home area.
- Tap any part of the current player's character to select it; NEXT TOKEN is also available.
- Tokens move one animated step at a time with a basic arm-swing animation.
- The board now renders a 15×15 grid, 52-cell cross track, colored home areas, six-cell finish lanes, and highlighted safe squares.
- Exact roll required to reach the finish.
- Tokens are captured only when an opponent lands on them; safe squares are protected.
- A team wins only after all four of its tokens reach the finish.
- A six or a successful capture grants the current team another turn.

## Still required
The generated 15×15 board, track ordering, and home-lane alignment still need visual and rules testing in Unity; do not treat this as a fully verified tournament-standard Ludo implementation yet. Remaining work includes visual/rules validation in Unity, refined character models and victory animation, sound effects, online multiplayer, full device testing, and an Android APK build. A GitHub Actions source-check workflow validates source structure and track data only; it is not a Unity compile. The current character models are procedural low-poly placeholders. This source scaffold is not yet an installable APK.