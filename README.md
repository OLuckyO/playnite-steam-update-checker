# Steam Update Checker for Playnite

**Steam Update Checker** is a Playnite generic plugin that checks Steam update
and patch news for non-Steam game entries. It helps spot games that may need a
manual local update by comparing the latest Steam update event with Playnite and
local executable timestamps.

Suggested repository name: `playnite-steam-update-checker`.

## Features

- Adds a Playnite main menu command to check Steam update events.
- Can run a silent startup scan with top-panel progress.
- Adds a `Steam Update Available` tag when a game may need updating.
- Shows a sidebar entry and optional game-details status block for pending
  updates.
- Adds per-game context menu actions to scan selected games or refresh their
  comparison time.
- Caches the last known Steam update event so details stay visible before the
  next scan finishes.
- Optionally checks uninstalled games if they have a Steam AppID and comparison
  time.

## Steam AppID Detection

The plugin tries to detect a Steam AppID from:

- Steam store, community, or `steam://run` links in Playnite metadata.
- `SteamAppId: 123`, `SteamAppId=123`, `Steam App Id: 123`, or similar markers
  in notes or descriptions.
- Numeric Playnite `GameId` values.
- `steam_appid.txt` near the install directory, play action executable, working
  directory, or tracking path.

Steam library games are skipped because the Steam library plugin already owns
their install/update state.

## How The Check Works

Steam Update Checker reads Steam Store event data for update and patch event
types (`12` and `13`). It compares the newest matching Steam event with the
newest local reference time:

- Playnite recent activity time.
- Local executable last modified time.

If the Steam event is newer than the local reference time, the game is marked as
possibly needing an update. This is a practical heuristic, not an official Steam
depot/build version comparison.

## Install

Download the `.pext` package from a GitHub release and open it with Playnite, or
install it from Playnite's add-on browser after the plugin is accepted into the
official add-on database.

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

## Publishing To Playnite Add-ons

To make the plugin searchable in Playnite:

1. Create the GitHub repository `playnite-steam-update-checker`.
2. Push this source repository.
3. Create a GitHub release, for example `v0.3.1`.
4. Upload `dist\SteamUpdateChecker.pext` as a release asset.
5. Ensure `manifests/Generic_SteamUpdateChecker.yaml` points to that release
   asset.
6. Fork `JosefNemec/PlayniteAddonDatabase`.
7. Add a new file under `addons/generic/`, using
   `docs/playnite-addon-database-entry.yaml` as the starting point.
8. Open a pull request to the add-on database.

After the pull request is reviewed and merged, the plugin can appear in
Playnite's built-in add-on browser and can use Playnite's add-on update system.

The publishing metadata is prepared for
`OLuckyO/playnite-steam-update-checker` on the `main` branch. If you publish
from another fork later, update `extension.yaml`,
`manifests/Generic_SteamUpdateChecker.yaml`, and
`docs/playnite-addon-database-entry.yaml`.

## License

This project is licensed under the MIT License. See `LICENSE`.

---

# Steam Update Checker for Playnite（中文）

**Steam Update Checker** 是一个 Playnite GenericPlugin，用来给非 Steam 安装的
游戏检查 Steam 上最新的更新/补丁动态，并根据本地时间判断游戏是否可能需要手动更新。

建议 GitHub 仓库名：`playnite-steam-update-checker`。

## 功能

- 在 Playnite 主菜单里提供 Steam 更新检查入口。
- 支持启动 Playnite 后静默检查，并在顶部栏显示进度。
- 当游戏可能需要更新时，添加 `Steam Update Available` 标签。
- 在侧边栏显示待更新入口，并可在游戏详情里显示待更新状态。
- 在单个游戏或多选游戏的更多菜单里，支持只检查所选游戏。
- 支持刷新所选游戏的对比时间，并重新计算占用空间。
- 缓存上次 Steam 更新事件，启动后在新扫描完成前也能显示上次详情。
- 可在设置里选择是否检查未安装游戏。

## Steam AppID 识别

插件会尝试从这些位置识别 Steam AppID：

- Playnite 链接、备注、描述、启动参数里的 Steam 商店/社区链接或 `steam://run` 链接。
- 备注或描述里的 `SteamAppId: 123`、`SteamAppId=123`、`Steam App Id: 123`
  等标记。
- 纯数字的 Playnite `GameId`。
- 安装目录、启动 exe、工作目录或追踪路径附近的 `steam_appid.txt`。

Steam 库游戏会跳过，因为它们的安装和更新状态已经由 Steam 库插件管理。

## 判断依据

插件读取 Steam Store 的更新/补丁事件类型（`12` 和 `13`），取最新事件时间，然后和
本地参考时间比较：

- Playnite 最近活动时间。
- 本地 exe 的最后修改时间。

如果 Steam 更新事件晚于本地参考时间，就标记为“可能需要更新”。这是一种实用判断，
不是 Steam 官方 depot/build 版本校验。

## 安装

从 GitHub Release 下载 `.pext` 文件后用 Playnite 打开安装；当插件被官方 add-on
database 接受后，也可以直接在 Playnite 的 Add-ons 浏览器里搜索安装。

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

## 发布到 Playnite 插件搜索

要让插件能在 Playnite 里被搜索到：

1. 在 GitHub 创建仓库 `playnite-steam-update-checker`。
2. 推送当前源码。
3. 创建 GitHub Release，例如 `v0.3.1`。
4. 上传 `dist\SteamUpdateChecker.pext`。
5. 确认 `manifests/Generic_SteamUpdateChecker.yaml` 指向该 Release 文件。
6. Fork `JosefNemec/PlayniteAddonDatabase`。
7. 在 `addons/generic/` 下新增一个插件 manifest，可参考
   `docs/playnite-addon-database-entry.yaml`。
8. 向官方 add-on database 提交 Pull Request。

PR 审核合并后，插件才会出现在 Playnite 内置 Add-ons 搜索里，并支持官方的插件更新
机制。

发布元数据已经按 `OLuckyO/playnite-steam-update-checker` 和 `main` 分支准备好。
如果以后改到其他 fork，需要同步修改 `extension.yaml`、
`manifests/Generic_SteamUpdateChecker.yaml` 和
`docs/playnite-addon-database-entry.yaml` 里的仓库 URL。

## 许可证

本项目使用 MIT License。见 `LICENSE`。
