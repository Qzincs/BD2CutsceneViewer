# BD2 Cutscene Viewer

**简体中文** | [English](./README.en.md)

一个可在《棕色尘埃 2》中搜索服装并播放对应过场动画的 BepInEx 插件。

## 安装

1. 下载 [BepInEx 5.4.22（x64）](https://github.com/BepInEx/BepInEx/releases/download/v5.4.22/BepInEx_x64_5.4.22.0.zip)，解压到 `BrownDust II.exe` 所在的游戏目录。
2. 从 [Release](https://github.com/Qzincs/BD2CutsceneViewer/releases) 下载最新的插件 ZIP 包，解压到同一个游戏目录。
3. 启动游戏。

## 使用

1. 在游戏中按 `F9` 打开过场动画菜单。
2. 在搜索框输入角色名、服装名或服装 ID。
3. 点击服装旁的 **Open** 播放对应的过场动画。
4. 菜单打开时，再按一次 `F9` 即可关闭。

## 更新

当游戏更新后，插件可能需要更新才能正常使用。

Release 名称会标记游戏更新的日期，如 `release-261119` 对应游戏 2026年 11 月 19 日的更新。

下载最新的插件 ZIP 包，解压覆盖原有文件即可完成更新。

## 卸载

从游戏目录中删除以下插件文件夹。

```text
BepInEx/plugins/BD2CutsceneViewer
```

## 从源码构建

在 `BD2CutsceneViewer.csproj` 同目录下创建 `Game.Local.props`，将 `GameDir` 设为 `BrownDust II.exe` 所在的目录。

```xml
<Project>
  <PropertyGroup>
    <GameDir>D:\Games\Brown Dust 2</GameDir>
  </PropertyGroup>
</Project>
```
