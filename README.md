# CineCam

CineCam is a cinematic free-camera mod for Schedule I. It supports both the default IL2CPP game and the `alternate` Mono branch.

## Install

1. Install MelonLoader for your Schedule I runtime.
2. Download the matching DLL from the latest GitHub release:
   - `CineCam_Il2CPP.dll` for the default/public IL2CPP game.
   - `CineCam_Mono.dll` for the `alternate` Mono branch.
3. Put the DLL in the game's `Mods` folder.
4. Remove any older or wrong-runtime CineCam DLL before launching the game.

No S1API installation is required.

## Release-ready features

- Free camera with world-relative and camera-relative movement.
- Adjustable movement speed, field of view, and precision movement.
- Camera follow and independent position/rotation follow controls.
- Reusable camera shots with save, load, and delete actions.
- Grid overlay, time freeze, and player-control toggles.
- Vehicle and skateboard camera handling.
- Configurable editor panels with mouse drag and resize support.

Press `F1` in gameplay to open the editor and `F2` to toggle free camera. The in-game Help panel lists all controls.

## Replay editor

The replay/timeline editor is unfinished and intentionally disabled in v1.1.0. It is shown as **Coming Soon** in the editor. Replay transport, timeline authoring, and dolly editing are not part of this release.

## Compatibility

v1.1.0 was built against Schedule I `0.4.6f13` for IL2CPP and the current local `alternate` Mono build available during release validation. Mono and IL2CPP use different DLLs and are validated separately.

## Building

Provide the matching game install through `S1_MONO_GAME_PATH` or `S1_IL2CPP_GAME_PATH`, or pass it directly without editing the project:

```powershell
dotnet build .\CineCam.csproj -c Mono -p:MonoGameInstallPath="<mono-install>" -p:AutomateLocalDeployment=false
dotnet build .\CineCam.csproj -c Il2cpp -p:Il2CppGameInstallPath="<il2cpp-install>" -p:AutomateLocalDeployment=false
```

Game assemblies, generated IL2CPP wrappers, copied installs, saves, logs, and other proprietary Schedule I artifacts are local development inputs and are not included in this repository or its releases.
