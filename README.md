# Outpost Theta

Outpost Theta is a sci-fi tower defense game built in Unity. Defend the headquarters from waves of alien enemies by placing weapons, defenses, support buildings, and controllable vehicles on a randomly generated battlefield.

## Getting started

1. Install **Unity 6000.5.4f1** with Unity Hub. Install the Windows Build Support module if you want to create a Windows build.
2. Clone this repository and add the repository folder as a project in Unity Hub.
3. Open the project and allow Unity to import its assets and packages.
4. Open `Assets/Scenes/MainMenu.unity` and press **Play**. Choose **Start** from the main menu.

The project's configured scene order is `MainMenu`, followed by `Testing` (the gameplay scene). The first import can take several minutes.

## How to play

- Protect the headquarters for 50 waves. After wave 50, choose to restart or continue in unlimited mode.
- Earn supplies by defeating enemies and building Requisition Hubs. Spend them on attack towers, support buildings, defenses, research, and vehicle upgrades.
- Tower and defense capacity both begin at 10. Civil Enlistment increases tower capacity, while 3D Fabrication increases defense capacity.
- Hills and mountains block enemy movement. Hills can support structures, subject to edge restrictions; mountains cannot. At least one route from the enemy spawn to the headquarters must remain open.
- Select an artillery piece in the Artillery menu and choose a cell within its displayed range. It fires at that location during waves.
- Launch pads deploy airships; vehicle foundries deploy hover tanks. Use their separate menus to move, recall, and upgrade them.
- Research labs increase the available levels of each research upgrade. If a lab is lost, purchased levels above the remaining capacity pause until capacity is restored.

The **Info** button on the main menu, or the information section of the in-game pause menu, contains a field guide to enemies, structures, and research.

## Controls

| Input | Action |
| --- | --- |
| W / A / S / D | Move the camera |
| Mouse wheel | Zoom in or out |
| Hold right mouse and move | Rotate the camera |
| Left mouse | Place a structure or choose a destination |
| R | Rotate a structure before placing it |
| Esc | Open or close the pause menu |
| F8 | Advance the wave counter by five between waves (testing) |
| F9 | Add supplies (testing) |

The testing shortcuts are currently available in builds as well as in the editor.

## Creating a Windows build

1. Open **File > Build Profiles** in Unity and select the Windows profile.
2. Check that `Assets/Scenes/MainMenu.unity` is first and `Assets/Scenes/Testing.unity` is second in the scene list.
3. Select **Build**, choose an output folder outside the project, and wait for Unity to finish.
4. Run `Outpost Theta.exe` from the build folder. Keep the executable together with its `_Data` folder and the other files Unity generates.

## Repository layout

- `Assets/` — scenes, scripts, prefabs, audio, and other game assets.
- `Packages/` — Unity package manifest and lock file.
- `ProjectSettings/` — editor, input, and build configuration.
- `Library/`, `Temp/`, `Logs/`, and other generated editor files are ignored and recreated locally by Unity.

The repository also contains files from an earlier Windows build. For development, open the repository root as the Unity project and create a fresh build when needed.
