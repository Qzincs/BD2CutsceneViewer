# BD2 Cutscene Viewer

**简体中文** | [English](./README.en.md) | [插件发布页](https://bd2.qzink.me)

一个可在《棕色尘埃 2》中搜索服装并播放、录制对应过场动画的 BepInEx 插件。

这个插件在本地调用游戏自带的过场动画播放器来播放指定服装的过场动画，不会修改游戏数值、存档，也不会发送任何额外网络请求。

## 安装

1. 下载 [BepInEx 5.4.22（x64）](https://github.com/BepInEx/BepInEx/releases/download/v5.4.22/BepInEx_x64_5.4.22.0.zip)，解压到 `BrownDust II.exe` 所在的游戏目录。
2. 从 [Release](https://github.com/Qzincs/BD2CutsceneViewer/releases) 下载最新的插件 ZIP 包，解压到同一个游戏目录。
3. （可选）录制视频功能需要下载 [FFmpeg](https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip)，解压后将 `bin` 目录下的 `ffmpeg.exe` 放入游戏根目录（`BrownDust II.exe` 同级目录）。
4. 启动游戏。

**如果电脑中同时安装了 Google 版和独立版两个 PC 客户端，插件目录相互独立，请安装到你实际启动的那个客户端根目录中。**

## 使用

1. 在游戏中按 `F9` 打开过场动画菜单。
2. 在搜索框输入角色名或服装名。
3. 点击服装旁的 **Open** 播放对应的过场动画。
4. 点击 **Record** 可录制该套服装的过场动画（末段循环播放一轮后自动保存，也可按 `F9` 提前结束）。视频保存在游戏目录下的 `Recordings/BD2CutsceneViewer`。
5. 菜单打开时，再按一次 `F9` 即可关闭。

## 更新

插件支持启动时自动适配游戏程序集，一般情况下游戏小更新后无需重装插件。但游戏推出新服装后，需要更新 `cutscene_costumes.json` 清单文件才能在列表中搜索到新服装。

Release 名称会标记游戏更新的日期，如 `release-261119` 对应游戏 2026 年 11 月 19 日的更新。

下载最新的插件 ZIP 包，解压覆盖原有文件即可完成更新。

## 卸载

关闭游戏，从游戏目录中删除以下插件文件夹即可：

```text
BepInEx/plugins/BD2CutsceneViewer
```

## 常见问题

### 为什么插件用不了？

- 请检查 BepInEx 和插件是否已解压到 `BrownDust II.exe` 所在的根目录，并确认 `BepInEx/plugins/BD2CutsceneViewer/` 下包含插件 DLL 与 `cutscene_costumes.json`。
- 如果同时安装了 Google 版与独立版客户端，请确认插件安装在了你实际启动的客户端目录中。
- 如使用 **Record** 录制失败，请确认已将 `ffmpeg.exe` 放到 `BrownDust II.exe` 同目录（或系统 `PATH` 中）并重启游戏。
- 可打开游戏目录下的 `BepInEx/LogOutput.log` 查看插件日志。

### 为什么查看过场动画是黑屏？

请在游戏设置中关闭**剪影模式**后重试。

### 为什么选单里没有新服装？

请检查 `cutscene_costumes.json` 是否为最新版本；若不是，请下载最新的插件 ZIP 包覆盖原有文件。

如果以上方法都无法解决问题，**请附带 `BepInEx/LogOutput.log`** 在 [Issues](https://github.com/Qzincs/BD2CutsceneViewer/issues) 中提交反馈。

## 从源码构建

需要 .NET SDK 与 .NET Framework 4.7.2 Targeting Pack。

在 `BD2CutsceneViewer.csproj` 同目录下创建 `Game.Local.props`，将 `GameDir` 设为 `BrownDust II.exe` 所在的目录：

```xml
<Project>
  <PropertyGroup>
    <GameDir>D:\Games\Brown Dust 2</GameDir>
  </PropertyGroup>
</Project>
```

运行 `dotnet build -c Release` 即可构建。构建产物位于 `bin\Release\net472`，将其中的 `BD2CutsceneViewer.dll` 和 `cutscene_costumes.json` 放入 `BepInEx/plugins/BD2CutsceneViewer` 即可。

## 相关插件

- **[BD2ResourceSelector](https://github.com/Qzincs/BD2ResourceSelector)**：在同一客户端中同时使用独立版立绘动画与谷歌版完整配音。

## 免责声明

这是一个非官方的第三方插件，与《棕色尘埃 2》官方及发行商无任何关联。虽然插件仅作用于本地客户端表现、不修改任何游戏数值或网络通信，但使用第三方插件理论上仍存在违反游戏用户协议的风险，请自行评估并决定是否下载使用。