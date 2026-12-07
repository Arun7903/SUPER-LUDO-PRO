# SUPER LUDO PRO — Unity prototype

Unity project root: this folder.

## Current prototype files
- Procedural 3D board and 4 coloured yards
- 16 capsule placeholder tokens
- Dice and basic turn UI
- Shared Ludo rules helpers (yard exit on six, track index, safe-square list, exact finish bound)
- Token movement animation helper
- Editor bootstrap creates Assets/Scenes/Main.unity on first import

## Important status
This is an early prototype, not a complete or tested Ludo game. The current UI/movement manager is still a temporary prototype and must be replaced/integrated with the rule helpers before gameplay is considered correct. Capture logic, full home lanes, valid-token selection, 2/3/4 player configuration, online rooms, reconnection, voice/chat, character models/animations, audio, accessibility, and Android QA remain outstanding.

## Build
Open this folder as a Unity project in Unity Editor. Let scripts compile, inspect the generated scene, assign/verify Android Build Support and Player Settings, then test on a device. Unity Cloud Build requires this folder to be selected as the project root and a compatible editor version.