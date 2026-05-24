# Steam Update Checker for Playnite

<p align="center">
  <a href="README.md">English</a> | <strong>简体中文</strong>
</p>

**Steam Update Checker** 是一个 Playnite GenericPlugin，用来给非 Steam 安装的
游戏检查 Steam 上最新的更新/补丁动态，并根据本地时间判断游戏是否可能需要手动更新。

## 功能

- 从链接、备注、描述、GameID、启动动作和 `steam_appid.txt` 识别 Steam AppID。
- 读取 Steam 上对应 AppID 的更新和补丁事件。
- 对比 Steam 事件时间、Playnite 最近活动时间、本地 exe 修改时间。
- 给可能需要更新的游戏添加 `Steam Update Available` 标签。
- 支持手动检查、启动时静默检查、只检查所选游戏。
- 在侧边栏显示待更新入口，在顶部栏显示检查进度。
- 缓存每个待更新游戏的上次 Steam 更新事件。
- 可选检查未安装游戏，只要能识别 AppID 并找到可对比时间。

## 使用教程

查看使用教程：

- [中文使用教程](docs/USAGE.zh-CN.md)
- [English usage guide](docs/USAGE.md)

## 判断依据

插件读取 Steam Store 的更新/补丁事件类型（`12` 和 `13`），取最新事件时间，然后和
本地参考时间比较：

- Playnite 最近活动时间。
- 本地 exe 的最后修改时间。

如果 Steam 更新事件晚于本地参考时间，就标记为“可能需要更新”。

这是实用判断，不是 Steam 官方 depot/build 版本校验。

## 安装

从
[GitHub Releases 页面](https://github.com/OLuckyO/playnite-steam-update-checker/releases)
下载 `.pext` 文件后，用 Playnite 打开安装。

本地开发调试时，可以把 Release 输出复制到：

```text
%APPDATA%\Playnite\Extensions\SteamUpdateChecker_dc6d19b6-72ba-479c-8d04-0a360dd1399e
```

复制后重启 Playnite。

## 构建

需要：

- Windows。
- Visual Studio 2022 或更新版本，或 Visual Studio Build Tools。
- 带 C# 编译器的 MSBuild。
- .NET Framework 4.6.2 targeting pack。
- 本机安装 Playnite，或允许 NuGet 还原 `PlayniteSDK`。

手动构建：

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" .\SteamUpdateChecker.sln /t:Rebuild /p:Configuration=Release /p:UseSharedCompilation=false
```

打包 `.pext`：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\package.ps1
```

生成文件位置：

```text
dist\SteamUpdateChecker.pext
```

## 许可证

本项目使用 MIT License。见 [LICENSE](LICENSE)。
