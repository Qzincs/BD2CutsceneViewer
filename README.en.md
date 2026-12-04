# BD2 Cutscene Viewer

**English** | [简体中文](./README.md) | [Plugin Hub](https://bd2.qzink.me)

A BepInEx plugin that adds a searchable cutscene viewer and recorder to Brown Dust 2.

This plugin calls the game's built-in cutscene viewer locally to play the selected costume's cutscene. It does not modify game values or save data, nor does it send any extra network requests.

## Installation

1. Download [BepInEx 5.4.22 (x64)](https://github.com/BepInEx/BepInEx/releases/download/v5.4.22/BepInEx_x64_5.4.22.0.zip) and extract it into the game directory containing `BrownDust II.exe`.
2. Download the latest plugin ZIP from the [Releases](https://github.com/Qzincs/BD2CutsceneViewer/releases) page and extract it into the same game directory.
3. *(Optional)* To record videos, download [FFmpeg](https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip) and copy `ffmpeg.exe` from its `bin` folder into the game root directory (next to `BrownDust II.exe`).
4. Start the game.

**If you have both the Google Play Games and standalone PC clients installed, their plugin folders are separate—make sure to install the plugin into the client directory you actually launch.**

## Usage

1. Press `F9` in game to open the cutscene menu.
2. Search by character name or costume name.
3. Click **Open** next to a costume to view its cutscene.
4. Click **Record** to record the cutscene (recording stops and saves automatically after one loop of the final segment, or press `F9` to stop early). Videos are saved to `Recordings/BD2CutsceneViewer` in the game directory.
5. Press `F9` again to close the menu.

## Update

The plugin adapts automatically to game assemblies on startup and usually keeps working after minor game updates. When new costumes are added to the game, update `cutscene_costumes.json` so they appear in search results.

Release names indicate the date of the game update, for example `release-261119` corresponds to the game update on November 19, 2026.

Download the latest plugin ZIP file and extract it over the existing files.

## Uninstallation

Close the game and delete the following plugin folder from the game directory:

```text
BepInEx/plugins/BD2CutsceneViewer
```

## FAQ

### Why isn't the plugin working?

- Make sure BepInEx and the plugin were extracted into the root folder containing `BrownDust II.exe`, and that `BepInEx/plugins/BD2CutsceneViewer/` contains both the plugin DLL and `cutscene_costumes.json`.
- If you have both the Google Play Games and standalone PC clients installed, make sure the plugin is installed in the client you actually launch.
- If **Record** fails, verify that `ffmpeg.exe` is placed next to `BrownDust II.exe` (or available in your system `PATH`) and restart the game.
- Check `BepInEx/LogOutput.log` in the game directory for plugin logs.

### Why is the screen black when viewing a cutscene?

Disable **Silhouette Mode** in the game settings and try again.

### Why are new costumes missing from the list?

Check whether `cutscene_costumes.json` is up to date. If not, download the latest plugin ZIP and overwrite the existing files.

If none of the above resolves the issue, please open a report in [Issues](https://github.com/Qzincs/BD2CutsceneViewer/issues) and **attach `BepInEx/LogOutput.log`**.

## Building from source

Requires the .NET SDK and the .NET Framework 4.7.2 Targeting Pack.

Create `Game.Local.props` next to `BD2CutsceneViewer.csproj` and set `GameDir` to the folder containing `BrownDust II.exe`:

```xml
<Project>
  <PropertyGroup>
    <GameDir>D:\Games\Brown Dust 2</GameDir>
  </PropertyGroup>
</Project>
```

Run `dotnet build -c Release` from the project directory. Copy `BD2CutsceneViewer.dll` and `cutscene_costumes.json` from `bin\Release\net472` into `BepInEx/plugins/BD2CutsceneViewer` in the game directory.

## Related Plugins

- **[BD2ResourceSelector](https://github.com/Qzincs/BD2ResourceSelector)**: Use the standalone client's artwork and animations together with the Google Play Games client's full voice lines in the same client.

## Disclaimer

This is an unofficial third-party plugin and is not affiliated with Brown Dust 2 or its publisher. Although the plugin only affects local client presentation and does not modify game values or network traffic, using third-party plugins still carries a theoretical risk of violating the game's Terms of Service. Please evaluate the risk and use it at your own discretion.
