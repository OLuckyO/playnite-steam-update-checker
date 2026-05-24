# Steam Update Checker for Playnite

<p align="center">
  <strong>English</strong> | <a href="README.zh-CN.md">简体中文</a>
</p>

**Steam Update Checker** is a Playnite generic plugin for checking Steam update
and patch news for non-Steam game entries. It helps identify games that may need
a manual local update by comparing the latest Steam update event with Playnite
and local executable timestamps.

## Features

- Detects Steam AppIDs from links, notes, descriptions, game IDs, actions, and
  `steam_appid.txt`.
- Reads Steam update and patch events for detected AppIDs.
- Compares Steam event time against Playnite recent activity and local
  executable modified time.
- Adds the `Steam Update Available` tag to games that may need updates.
- Provides manual scans, silent startup scans, and selected-game scans.
- Shows a sidebar pending-update entry and top-panel scan progress.
- Caches the last known Steam update event for each pending game.
- Optionally checks uninstalled games when enough metadata is available.

## Usage

See the usage guide:

- [English usage guide](docs/USAGE.md)
- [中文使用教程](docs/USAGE.zh-CN.md)

## How It Works

Steam Update Checker uses Steam Store event data for update and patch event types
(`12` and `13`). For each non-Steam game, it compares the latest matching Steam
event with the newest available local reference time:

- Playnite recent activity time.
- Local executable last modified time.

If the Steam event is newer than the local reference time, the game is marked as
possibly needing an update.

This is a practical heuristic. It is not an official Steam depot/build version
check.

## Install

Download the `.pext` package from the
[GitHub releases page](https://github.com/OLuckyO/playnite-steam-update-checker/releases)
and open it with Playnite.

For local development, build the project and copy the Release output to:

```text
%APPDATA%\Playnite\Extensions\SteamUpdateChecker_dc6d19b6-72ba-479c-8d04-0a360dd1399e
```

Restart Playnite after copying plugin files.

## Build

Requirements:

- Windows.
- Visual Studio 2022 or newer, or Visual Studio Build Tools.
- MSBuild with the C# compiler.
- .NET Framework 4.6.2 targeting pack.
- Playnite installed locally, or NuGet package restore enabled for
  `PlayniteSDK`.

Build manually:

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" .\SteamUpdateChecker.sln /t:Rebuild /p:Configuration=Release /p:UseSharedCompilation=false
```

Package as `.pext`:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\package.ps1
```

The package is created at:

```text
dist\SteamUpdateChecker.pext
```

## License

This project is licensed under the MIT License. See [LICENSE](LICENSE).
