# SUPER LUDO PRO — Unity 3D Prototype

This prototype is isolated on the `unity-3d-prototype` branch. The existing HTML game and its APK branch remain unchanged.

## Open in Unity
1. Install Unity Hub and Unity 2022.3 LTS with Android Build Support, Android SDK & NDK Tools, and OpenJDK.
2. Add this `Unity3D` folder as a project in Unity Hub.
3. Create a scene named `Main`, add an empty GameObject named `Game`, and attach `Assets/Scripts/PrototypeBootstrap.cs`.
4. Press Play to generate the 3D board and test the prototype.

## Implemented prototype rules
- Two-, three-, and four-player local modes (2: RED/YELLOW; 3: RED/BLUE/YELLOW; 4: all teams).
- Four tokens per active team.
- Dice roll and turn rotation; a six is required to leave the home area.
- Tokens move one animated step at a time.
- The board now renders a 15×15 grid, 52-cell cross track, colored home areas, six-cell finish lanes, and highlighted safe squares.
- Exact roll required to reach the finish.
- Tokens are captured only when an opponent lands on them; safe squares are protected.
- A team wins only after all four of its tokens reach the finish.
- A six or a successful capture grants the current team another turn.

## Still required
The generated 15×15 board, track ordering, and home-lane alignment still need visual and rules testing in Unity; do not treat this as a fully verified tournament-standard Ludo implementation yet. Remaining work includes audio, polished 3D character models and animations, online multiplayer, full device testing, and an Android APK build. This source scaffold is not yet an installable APK.