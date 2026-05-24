# Usage Guide

<p align="center">
  <strong>English</strong> | <a href="USAGE.zh-CN.md">简体中文</a>
</p>

## 1. Install The Plugin

Download `SteamUpdateChecker.pext` from the
[GitHub releases page](https://github.com/OLuckyO/playnite-steam-update-checker/releases)
and open it with Playnite. Restart Playnite if it asks you to.

After installation, the plugin appears under:

```text
Main menu > Extensions > Steam Update Checker
```

## 2. Add Or Verify Steam AppIDs

Steam Update Checker needs a Steam AppID for each non-Steam game. It tries to
detect one automatically from:

- Steam store links such as `https://store.steampowered.com/app/123456/...`.
- Steam community links such as `https://steamcommunity.com/app/123456`.
- `steam://run/123456` or `steam://rungameid/123456` actions.
- Notes or descriptions containing `SteamAppId: 123456`,
  `SteamAppId=123456`, or `Steam App Id: 123456`.
- Numeric Playnite `GameId` values.
- `steam_appid.txt` near the install directory, play action executable, working
  directory, or tracking path.

The most explicit and reliable option is to add this to the game's notes:

```text
SteamAppId: 123456
```

Steam library games are skipped because Steam already manages their updates.

## 3. Run A Scan

Use one of these scan modes:

- Manual full scan:
  `Extensions > Steam Update Checker > 检查 Steam 更新动态`
- Startup scan:
  Enable it in plugin settings. It runs silently and shows progress in the top
  panel.
- Selected-game scan:
  Right-click one or more games, open the game menu, and choose the Steam Update
  Checker scan action.

Manual scans show a result window. Startup and selected-game scans use Playnite
notifications instead of modal popups.

## 4. Read The Results

When a game may need an update, the plugin adds:

```text
Steam Update Available
```

You can find pending games through:

- The Playnite tag list.
- The Steam pending-update entry in the sidebar.
- The game details status block, if the active theme includes the plugin's
  custom details element.

The details block shows the cached Steam event title and publish time when
available. If a new scan is still running, it can show the previous scan's cached
event first and update after the scan finishes.

## 5. Refresh A Game's Comparison Time

If you manually update a game outside Playnite, right-click the game and choose
the Steam Update Checker action that updates the comparison time.

This action:

- Sets Playnite's recent activity time to now.
- Recalculates install size when the install directory is available.
- Removes the `Steam Update Available` tag from the selected game.

Use this after you have installed or copied a game update locally.

## 6. Settings

Open:

```text
Extensions > Steam Update Checker > 设置...
```

Available settings:

- Auto scan after Playnite starts.
- Show a notification after silent startup scans.
- Include uninstalled games.
- Show the sidebar pending-update entry.
- Show the game details status block when the active theme supports it.
- Startup scan delay in seconds.

## 7. Limitations

- The check is based on Steam news/update events, not depot or build IDs.
- Some games do not publish update/patch events on Steam.
- A game without AppID cannot be checked.
- A game without local reference time cannot be compared.
- The Steam Store event endpoint is not documented as a stable public API.
