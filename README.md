# Steam Update Checker for Playnite

Steam Update Checker is a Playnite generic plugin for non-Steam game entries.
It tries to identify a Steam AppID for each installed non-Steam game, reads
recent Steam update or patch events, and tags games that may need a local
update.

## First version scope

- Adds a Playnite main menu item for checking Steam update events.
- Detects Steam AppIDs from:
  - Steam store/community links in Playnite links, notes, description, game ID,
    and URL actions.
  - `SteamAppId: 123` or `SteamAppId=123` in notes/description.
  - Numeric Playnite `GameId`.
  - `steam_appid.txt` near the install directory, play action executable, or
    working directory.
- Reads Steam Store event data for update/patch event types.
- Compares the latest Steam update event time against:
  - Playnite `RecentActivity`.
  - Local executable last write time.
- Adds or removes the tag `Steam Update Available`.
- Shows a selectable result dialog after each scan.

## Build requirements

- Windows
- Visual Studio Build Tools 2022/2026 or Visual Studio Community 2022/2026
- MSBuild with the C# Roslyn compiler
- Playnite installed locally
- .NET Framework 4.6.2 targeting pack

By default the project references the local Playnite SDK:

```powershell
$env:LOCALAPPDATA\Playnite\Playnite.SDK.dll
```

If Playnite is installed elsewhere, pass `PlayniteInstallDir` to MSBuild.
If local Playnite is not installed, restore NuGet packages and the project will
fall back to `packages\PlayniteSDK.6.16.0\lib\net462\Playnite.SDK.dll`.

## Build

Use a Developer PowerShell, or pass the full MSBuild path manually:

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe" .\SteamUpdateChecker.sln /p:Configuration=Release
```

Or use the packaging script:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\package.ps1
```

The packaged extension is written to `dist\SteamUpdateChecker.pext`.

The script searches common VS 2026, VS 2022, and system MSBuild locations. If
needed, pass `-MSBuildPath`:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\package.ps1 -MSBuildPath "C:\Path\To\MSBuild.exe"
```

## Development install

After building, copy the Release output folder contents to:

```text
%APPDATA%\Playnite\Extensions\SteamUpdateChecker_dc6d19b6-72ba-479c-8d04-0a360dd1399e
```

Then restart Playnite.

## Steam endpoint note

This version uses Steam Store's `ajaxgetadjacentpartnerevents` endpoint with
event type filters `12,13`, which Steam currently uses for update and patch
events. This endpoint is not documented as a stable public API, so the Steam
access code is isolated in `SteamEventClient.cs`.
