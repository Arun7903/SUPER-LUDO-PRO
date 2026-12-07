# SUPER-LUDO-PRO

Advanced online/offline Ludo game. The existing web version remains at the repository root.

## Unity 3D prototype

A separate Unity project is in `UnityProject/`; it does not overwrite the existing web game.

### Open and create the scene
1. Download/clone this repository and open the `UnityProject` folder in Unity Hub.
2. Use a Unity 6.0 editor (project version is set to 6000.0.60f1).
3. After the project imports, choose **SUPER LUDO PRO → Create 3D Ludo Scene** from the Unity menu.
4. The editor script creates `Assets/Scenes/SuperLudo3D.unity` with a 3D board, four colored cartoon-style prototype characters, lighting, camera and a clickable animated dice.
5. Press Play to preview. The dice logs its rolled value in the Console; this is a graphics prototype, not yet the complete playable Ludo rules or a verified Android APK.

### Current status
- Separate Unity starter project and scene-generation tool added on branch `unity-3d-prototype`.
- Existing GitHub Pages/web game is unchanged.
- Online multiplayer, complete board path/rules, UI, audio, character models/rigs, and Android build/testing remain future work.
- Unity Editor is required to generate the scene and build an APK; it cannot be run directly inside the ChatGPT Android app.
