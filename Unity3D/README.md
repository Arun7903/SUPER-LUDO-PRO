# SUPER LUDO PRO — Unity 3D Prototype

This is a separate Unity project scaffold on the `unity-3d-prototype` branch. The existing HTML game and APK branch are untouched.

## Open in Unity
1. Install Unity Hub and a Unity 2022.3 LTS (or newer LTS) editor with Android Build Support, Android SDK & NDK Tools, and OpenJDK.
2. In Unity Hub, choose **Add project from disk** and select the `Unity3D` folder.
3. Create a new scene named `Main`, add an empty GameObject named `Game`, and attach `Assets/Scripts/PrototypeBootstrap.cs`.
4. Press Play. The prototype generates a low-poly board, four colored home zones, tokens, and a simple dice/turn control.

## Prototype scope
- Procedural low-poly 3D board and four token groups
- Tap/click dice roll and step-by-step token movement demo
- Optimized primitive meshes and simple materials for modest Android devices

This is a starting prototype, not a finished Ludo rules engine, online multiplayer build, or installable APK. Those require further implementation and a Unity Android build environment.