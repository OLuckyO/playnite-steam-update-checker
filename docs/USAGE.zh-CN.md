# 使用教程

<p align="center">
  <a href="USAGE.md">English</a> | <strong>简体中文</strong>
</p>

## 1. 安装插件

从
[GitHub Releases 页面](https://github.com/OLuckyO/playnite-steam-update-checker/releases)
下载 `SteamUpdateChecker.pext`，然后用 Playnite 打开安装。如果 Playnite 提示重启，
就重启一次。

安装后，插件入口在：

```text
主菜单 > 扩展 > Steam Update Checker
```

## 2. 添加或确认 Steam AppID

Steam Update Checker 需要知道每个非 Steam 游戏对应哪个 Steam AppID。插件会尝试从
这些位置自动识别：

- Steam 商店链接，例如 `https://store.steampowered.com/app/123456/...`。
- Steam 社区链接，例如 `https://steamcommunity.com/app/123456`。
- `steam://run/123456` 或 `steam://rungameid/123456` 启动动作。
- 备注或描述里的 `SteamAppId: 123456`、`SteamAppId=123456`、
  `Steam App Id: 123456`。
- 纯数字的 Playnite `GameId`。
- 安装目录、启动 exe、工作目录或追踪路径附近的 `steam_appid.txt`。

最稳定、最推荐的方式是在游戏备注里加一行：

```text
SteamAppId: 123456
```

Steam 库游戏会跳过，因为 Steam 已经负责管理这些游戏的更新状态。

## 3. 执行检查

可以用这些方式检查：

- 手动全量检查：
  `扩展 > Steam Update Checker > 检查 Steam 更新动态`
- 启动时静默检查：
  在插件设置里开启。启动后不会弹窗，只在顶部栏显示进度。
- 只检查所选游戏：
  右键单个游戏或多选游戏，在更多菜单里选择 Steam Update Checker 的检查动作。

手动检查会弹出结果窗口。启动检查和单个游戏检查会使用 Playnite 通知，不会弹出大窗口。

## 4. 查看结果

当插件判断游戏可能需要更新时，会给游戏添加标签：

```text
Steam Update Available
```

你可以通过这些位置查看待更新游戏：

- Playnite 标签列表。
- 左侧栏的 Steam 待更新入口。
- 如果当前主题包含插件的自定义详情元素，游戏详情里也会显示待更新信息。

详情信息会显示缓存的 Steam 更新标题和发布时间。刚启动时如果新检查还没完成，会先显示
上次缓存结果，等本次检查完成后再更新。

## 5. 更新游戏的对比时间

如果你已经在 Playnite 外手动更新了游戏，右键该游戏，选择 Steam Update Checker 的
“更新对比时间”动作。

这个动作会：

- 把 Playnite 最近活动时间更新到当前时间。
- 如果有安装目录，重新计算占用空间。
- 移除所选游戏的 `Steam Update Available` 标签。

建议在你手动覆盖、解压或安装游戏更新后使用这个动作。

## 6. 设置项

打开：

```text
扩展 > Steam Update Checker > 设置...
```

可用设置：

- 启动 Playnite 后自动静默检查。
- 静默检查完成后是否显示 Playnite 通知。
- 是否同时检查未安装游戏。
- 是否显示侧边栏待更新入口。
- 当前主题支持时，是否在游戏详情里显示状态块。
- 启动检查延迟秒数。

## 7. 限制

- 检查依据是 Steam 新闻/更新事件，不是 Steam depot 或 build ID。
- 有些游戏不会在 Steam 发布更新/补丁事件。
- 没有 AppID 的游戏无法检查。
- 没有本地参考时间的游戏无法比较。
- Steam Store 事件接口不是官方稳定公开 API。
