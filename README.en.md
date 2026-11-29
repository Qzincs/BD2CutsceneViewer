# BD2 Cutscene Viewer

**English** | [简体中文](./README.md)

A BepInEx plugin that adds a searchable cutscene viewer to Brown Dust 2.

## Installation

1. Download [BepInEx 5.4.22 (x64)](https://github.com/BepInEx/BepInEx/releases/download/v5.4.22/BepInEx_x64_5.4.22.0.zip) and extract it into the game directory containing `BrownDust II.exe`.
2. Download the plugin ZIP from the [Releases](https://github.com/Qzincs/BD2CutsceneViewer/releases) page and extract it into the same game directory.
3. Start the game.

## Usage

1. Press `F9` in game to open the cutscene menu.
2. Search by character name, costume name, or ID.
3. Click **Open** next to a costume to view its cutscene.
4. Press `F9` again to close the menu.

## Update

When the game is updated, the plugin may need to be updated as well to function correctly.

Release names will indicate the date of the game update, for example `release-261119` corresponds to the game update on November 19, 2026.

Download the latest plugin ZIP file and extract it over the existing files.

## Uninstallation

Delete this:

```text
BepInEx/plugins/BD2CutsceneViewer
```

## Building from source

Create `Game.Local.props` next to `BD2CutsceneViewer.csproj` and set `GameDir` to the folder containing `BrownDust II.exe`. For example:

```xml
<Project>
  <PropertyGroup>
    <GameDir>D:\Games\Brown Dust 2</GameDir>
  </PropertyGroup>
</Project>
```
