# DOWDebugMenu

An in-game debug command browser for Dawn of War IV, built as a BepInEx 6 IL2CPP plugin.

![DOWDebugMenu overlay](docs/screenshot.jpg)

Dawn of War IV still contains KingArt's debug command backend, but the original `com.kingart.debugview` menu package is not installed. This plugin reads `IDebugCommandsService` directly and exposes the available commands in a searchable, categorized overlay.

## Features

- `F10` opens and closes the menu.
- Lists every command returned by the game's debug command service.
- Groups commands into logical categories with live counts.
- Search filters by command name, description, and category.
- Compact paginated command list with a selected-command detail panel.
- Supports typed command arguments and displays execution status.
- Captures the cursor and disables game input while the menu is open.
- Scales the overlay for high-resolution displays.

## Requirements

- Dawn of War IV.
- BepInEx 6 IL2CPP pack from Nexus Mods:
  <https://www.nexusmods.com/warhammer40000dawnofwariv/mods/2>

Use the BepInEx 6 IL2CPP pack linked above. This project does not redistribute BepInEx, and other BepInEx builds are not supported.

The .NET 6 SDK or newer is required only when building from source.

## Download and install

1. Install the BepInEx 6 IL2CPP pack from the Nexus Mods link above.
2. Extract it into the game folder that contains `DawnOfWar4.exe`.

   On a typical Steam install this is the inner folder:

   ```text
   <Steam library>\steamapps\common\DawnOfWar4\DawnOfWar4\
   ```

   After extraction, `BepInEx\` and `DawnOfWar4.exe` should be side by side.

3. Download `DOWDebugMenu.zip` from the latest release:
   <https://github.com/ajfdv/DoW4-debug-UI/releases/latest>
4. Extract the `DOWDebugMenu` folder from the zip into:

   ```text
   <Dawn of War IV game folder>\BepInEx\plugins\
   ```

   The final path should be:

   ```text
   <Dawn of War IV game folder>\BepInEx\plugins\DOWDebugMenu\DOWDebugMenu.dll
   ```

5. Start the game and press `F10`.

## Usage

- `F10` toggles the menu.
- Use the category sidebar to filter commands. `All` shows the full catalog.
- The search field filters command names, descriptions, and categories.
- Select a command in the list to inspect it in the detail panel.
- Fill its argument fields, then press `Run`.
- Use the page buttons above the list to move through larger categories.
- While the menu is open, game input logic is disabled and the cursor is released. Closing the menu restores both.

## Categories

- Entities
- Gameplay & UI
- Scenarios & Replays
- Multiplayer
- Rendering & Textures
- Performance
- Automation & Tests
- Diagnostics
- System

Categories are assigned from command prefixes and known command purpose. Category counts respect the current search text.

## Configuration

The config is generated at:

```text
BepInEx\config\com.ajfdv.dow4.debugmenu.cfg
```

Default values:

```ini
[General]
Enabled = true
ToggleKey = F10
RequireAltModifier = false
OpenOnStart = false
```

- `ToggleKey` uses `UnityEngine.InputSystem` key names.
- `OpenOnStart` is useful for troubleshooting if the toggle key is not working.
- An invalid toggle key logs a warning and falls back to `F10`.

## Troubleshooting

- Menu does not open:
  Check `BepInEx\LogOutput.log`, confirm the Nexus Mods BepInEx 6 IL2CPP pack is installed in the folder containing `DawnOfWar4.exe`, and verify `ToggleKey` in the config. Set `OpenOnStart = true` and restart to test loading.
- No commands listed:
  The debug command service may not be ready yet. Press `Refresh` after reaching the main menu or loading a mission.
- Command fails:
  Some commands require an active mission, a selected entity, or a specific game state. The failure text is shown in the status line and the BepInEx log.
- Game input is still captured:
  Press `F10` to close the menu. If the game crashed while the menu was open, restart the game to restore input.

## How it works

- Harmony postfixes on the internal `KingArt.GameCore.Internal.ApplicationUpdater.ApplicationUpdateBehaviour.Update` and `.OnGUI` methods drive the menu.
- Commands are resolved through `KingArt.DebugCommands.Services.IDebugCommandsService` from the game's `ServiceLocator`.
- The plugin executes commands directly through the service and does not require the game's HTTP debug endpoint.
- The overlay uses absolute `GUI.*` controls because the game's stripped IMGUI layout and window internals fail at runtime.
- The UI is scaled with `GUI.matrix` so text and controls remain readable at high resolutions.
- A custom injected `MonoBehaviour` and the `UImGuiUtility.Layout` event both caused `coreclr.dll` crashes during testing. This plugin avoids both routes.

## Build from source

Set `DOW4_GAME_DIR` to the folder containing `DawnOfWar4.exe`, then run:

```powershell
$env:DOW4_GAME_DIR = '<Dawn of War IV game folder>'
dotnet build .\DOWDebugMenu.csproj -c Release
```

Or pass the path directly:

```powershell
dotnet build .\DOWDebugMenu.csproj -c Release -p:GameDir='<Dawn of War IV game folder>'
```

To build and deploy:

```powershell
.\deploy.ps1 -GameDir '<Dawn of War IV game folder>'
```

`deploy.ps1` copies the DLL to:

```text
BepInEx\plugins\DOWDebugMenu\DOWDebugMenu.dll
```

Close Dawn of War IV before deploying; the DLL is locked while the game is running.

## Notes and limitations

- The original `DebugView` menu is not restored. The retail install is missing the `com.kingart.debugview` package and the concrete `IDebugViewCoreProvider` implementation used by that UI stack.
- Debug commands can change game state, spawn entities, modify saves, or exit the application. Use them at your own risk.
- Use this plugin in single-player or offline sessions only. The multiplayer and lobby commands can disrupt live sessions.
- This project is not affiliated with KingArt Games or the Dawn of War IV developers.
