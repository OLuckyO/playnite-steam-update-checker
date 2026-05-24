using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace SteamUpdateChecker
{
    public sealed class SteamUpdateCheckerPlugin : GenericPlugin
    {
        private const string UpdateTagName = "Steam Update Available";
        private const string NotificationId = "SteamUpdateChecker.UpdateStatus";
        private const string GameMenuNotificationId = "SteamUpdateChecker.GameMenuStatus";
        private const string UpdateReferenceNotificationId = "SteamUpdateChecker.UpdateReferenceTime";
        private const string GameDetailsElementName = "SteamUpdateStatus";
        private static readonly ILogger logger = LogManager.GetLogger();

        private readonly SteamAppIdResolver appIdResolver;
        private readonly Guid id = Guid.Parse("dc6d19b6-72ba-479c-8d04-0a360dd1399e");
        private readonly object scanLock = new object();
        private readonly SteamUpdateCheckerSettingsViewModel settings;
        private readonly SteamUpdateStatusCache statusCache;

        private SidebarItem sidebarItem;
        private TopPanelItem topPanelItem;
        private TextBlock topPanelText;
        private bool isScanning;
        private int scanProgressValue;
        private int scanProgressMaximum;
        private ScanSummary lastSummary;
        private TagChangeSummary lastTagChanges = new TagChangeSummary();

        internal event EventHandler GameDetailsStatusChanged;

        public override Guid Id
        {
            get { return id; }
        }

        public SteamUpdateCheckerPlugin(IPlayniteAPI api) : base(api)
        {
            appIdResolver = new SteamAppIdResolver(api);
            settings = new SteamUpdateCheckerSettingsViewModel(this);
            statusCache = new SteamUpdateStatusCache(GetPluginUserDataPath());
            Properties = new GenericPluginProperties
            {
                HasSettings = true
            };

            RegisterCustomElements();
        }

        public override void OnApplicationStarted(OnApplicationStartedEventArgs args)
        {
            RefreshUiExtensionItems();

            if (settings.Settings.AutoScanOnStartup)
            {
                StartScan(ScanTrigger.Startup, null);
            }
        }

        public override ISettings GetSettings(bool firstRunSettings)
        {
            return settings;
        }

        public override UserControl GetSettingsView(bool firstRunSettings)
        {
            return new SteamUpdateCheckerSettingsView
            {
                DataContext = settings
            };
        }

        public override IEnumerable<MainMenuItem> GetMainMenuItems(GetMainMenuItemsArgs args)
        {
            return new[]
            {
                new MainMenuItem
                {
                    Description = "\u68c0\u67e5 Steam \u66f4\u65b0\u52a8\u6001",
                    MenuSection = "@Steam Update Checker",
                    Action = _ => StartManualScan()
                },
                new MainMenuItem
                {
                    Description = "\u8bbe\u7f6e...",
                    MenuSection = "@Steam Update Checker",
                    Action = _ => PlayniteApi.MainView.OpenPluginSettings(Id)
                }
            };
        }

        public override IEnumerable<GameMenuItem> GetGameMenuItems(GetGameMenuItemsArgs args)
        {
            if (args == null || args.Games == null || args.Games.Count == 0)
            {
                return Enumerable.Empty<GameMenuItem>();
            }

            return new[]
            {
                new GameMenuItem
                {
                    Description = args.Games.Count == 1
                        ? "\u53ea\u68c0\u67e5\u8be5\u6e38\u620f\u7684 Steam \u66f4\u65b0"
                        : "\u53ea\u68c0\u67e5\u6240\u9009\u6e38\u620f\u7684 Steam \u66f4\u65b0",
                    MenuSection = "@Steam Update Checker",
                    Action = actionArgs =>
                    {
                        var ids = actionArgs.Games.Select(game => game.Id).ToList();
                        StartScan(ScanTrigger.GameMenu, ids);
                    }
                },
                new GameMenuItem
                {
                    Description = args.Games.Count == 1
                        ? "\u66f4\u65b0\u8be5\u6e38\u620f\u7684\u5bf9\u6bd4\u65f6\u95f4"
                        : "\u66f4\u65b0\u6240\u9009\u6e38\u620f\u7684\u5bf9\u6bd4\u65f6\u95f4",
                    MenuSection = "@Steam Update Checker",
                    Action = actionArgs =>
                    {
                        var ids = actionArgs.Games.Select(game => game.Id).ToList();
                        UpdateReferenceTime(ids);
                    }
                }
            };
        }

        public override Control GetGameViewControl(GetGameViewControlArgs args)
        {
            if (args != null && string.Equals(args.Name, GameDetailsElementName, StringComparison.OrdinalIgnoreCase))
            {
                return new SteamUpdateStatusControl(this);
            }

            return null;
        }

        public override IEnumerable<SidebarItem> GetSidebarItems()
        {
            EnsureUiItems();
            RefreshUiExtensionItems();
            return new[] { sidebarItem };
        }

        public override IEnumerable<TopPanelItem> GetTopPanelItems()
        {
            EnsureUiItems();
            RefreshUiExtensionItems();
            return new[] { topPanelItem };
        }

        public void StartManualScan()
        {
            StartScan(ScanTrigger.Manual, null);
        }

        public void ShowLastScanResults()
        {
            if (lastSummary == null)
            {
                StartManualScan();
                return;
            }

            ScanResultWindow.Show(
                PlayniteApi,
                lastSummary.ToDialogText(lastTagChanges.Added, lastTagChanges.Removed));
        }

        public void ShowPendingUpdatesWindow()
        {
            var window = PlayniteApi.Dialogs.CreateWindow(new WindowCreationOptions
            {
                ShowCloseButton = true,
                ShowMaximizeButton = false,
                ShowMinimizeButton = false
            });

            window.Title = "Steam Update Checker";
            window.Width = 420;
            window.Height = 560;
            window.MinWidth = 320;
            window.MinHeight = 360;
            window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            window.Content = new PendingUpdatesView(this);
            window.ShowDialog();
        }

        public void RefreshUiExtensionItems()
        {
            EnsureUiItems();

            var pendingCount = GetPendingUpdateGames().Count;
            sidebarItem.Visible = settings.Settings.ShowSidebarIndicator && pendingCount > 0;
            sidebarItem.Title = "Steam \u5f85\u66f4\u65b0: " + pendingCount;
            sidebarItem.ProgressMaximum = 100;
            sidebarItem.ProgressValue = 0;
            RefreshTopPanelItem();
        }

        internal List<Game> GetPendingUpdateGames()
        {
            var updateTag = FindUpdateTag();
            if (updateTag == null)
            {
                return new List<Game>();
            }

            return PlayniteApi.Database.Games
                .Where(game => game.TagIds != null && game.TagIds.Contains(updateTag.Id))
                .ToList();
        }

        internal void SelectGame(Guid gameId)
        {
            PlayniteApi.MainView.SwitchToLibraryView();
            PlayniteApi.MainView.SelectGame(gameId);
        }

        internal GameScanResult GetLastScanResult(Guid gameId)
        {
            return lastSummary == null
                ? null
                : lastSummary.Results.LastOrDefault(result => result.Input.Game.Id == gameId);
        }

        internal SteamUpdateEvent GetLatestKnownSteamEvent(Guid gameId)
        {
            var result = GetLastScanResult(gameId);
            if (result != null && result.LatestSteamEvent != null)
            {
                return result.LatestSteamEvent;
            }

            return statusCache.GetLatestEvent(gameId);
        }

        internal bool ShouldShowGameDetailsStatus(Game game)
        {
            if (game == null || !settings.Settings.ShowGameDetailsStatus)
            {
                return false;
            }

            var updateTag = FindUpdateTag();
            return updateTag != null && game.TagIds != null && game.TagIds.Contains(updateTag.Id);
        }

        private void StartScan(ScanTrigger trigger, List<Guid> gameIds)
        {
            lock (scanLock)
            {
                if (isScanning)
                {
                    if (trigger == ScanTrigger.Manual)
                    {
                        PlayniteApi.Dialogs.ShowMessage(
                            "\u5df2\u7ecf\u6709\u4e00\u4e2a Steam \u66f4\u65b0\u68c0\u67e5\u5728\u8fd0\u884c\u3002",
                            "Steam Update Checker");
                    }
                    else if (trigger == ScanTrigger.GameMenu)
                    {
                        PlayniteApi.Notifications.Add(
                            GameMenuNotificationId,
                            "\u5df2\u7ecf\u6709\u4e00\u4e2a Steam \u66f4\u65b0\u68c0\u67e5\u5728\u8fd0\u884c\u3002",
                            NotificationType.Info);
                    }

                    return;
                }

                isScanning = true;
                scanProgressValue = 0;
                scanProgressMaximum = 0;
            }

            BeginOnUi(RefreshUiExtensionItems);

            if (trigger == ScanTrigger.Startup || trigger == ScanTrigger.GameMenu)
            {
                Task.Run(() => ExecuteScanSilently(trigger, gameIds));
            }
            else
            {
                BeginOnUi(() => ExecuteScanWithGlobalProgress(trigger, gameIds));
            }
        }

        private void ExecuteScanSilently(ScanTrigger trigger, List<Guid> gameIds)
        {
            ScanSummary summary = null;
            Exception failure = null;

            try
            {
                UpdateTopPanelProgress(0, 0, "\u51c6\u5907\u68c0\u67e5 Steam \u66f4\u65b0...");

                if (trigger == ScanTrigger.Startup && settings.Settings.StartupScanDelaySeconds > 0)
                {
                    Thread.Sleep(TimeSpan.FromSeconds(settings.Settings.StartupScanDelaySeconds));
                }

                var inputs = InvokeOnUi(() => BuildInputs(gameIds));
                summary = RunScan(inputs, CancellationToken.None, UpdateTopPanelProgress);
            }
            catch (Exception exception)
            {
                failure = exception;
                logger.Error(exception, "Steam update scan failed.");
            }

            BeginOnUi(() => CompleteScan(trigger, summary ?? new ScanSummary(), failure));
        }

        private void ExecuteScanWithGlobalProgress(ScanTrigger trigger, List<Guid> gameIds)
        {
            ScanSummary summary = null;
            Exception failure = null;
            GlobalProgressResult progressResult = null;

            progressResult = PlayniteApi.Dialogs.ActivateGlobalProgress(progress =>
            {
                try
                {
                    progress.IsIndeterminate = true;
                    progress.Text = "\u51c6\u5907\u68c0\u67e5 Steam \u66f4\u65b0...";

                    if (trigger == ScanTrigger.Startup && settings.Settings.StartupScanDelaySeconds > 0)
                    {
                        Thread.Sleep(TimeSpan.FromSeconds(settings.Settings.StartupScanDelaySeconds));
                    }

                    var inputs = progress.MainDispatcher.Invoke(() => BuildInputs(gameIds));
                    summary = RunScan(
                        inputs,
                        progress.CancelToken,
                        (value, maximum, text) => UpdateGlobalProgress(progress, value, maximum, text));
                }
                catch (OperationCanceledException)
                {
                    if (summary == null)
                    {
                        summary = new ScanSummary();
                    }

                    summary.Cancelled = true;
                }
                catch (Exception exception)
                {
                    failure = exception;
                    logger.Error(exception, "Steam update scan failed.");
                }
            }, new GlobalProgressOptions("\u68c0\u67e5 Steam \u66f4\u65b0\u52a8\u6001", true));

            if (progressResult != null && progressResult.Canceled)
            {
                if (summary == null)
                {
                    summary = new ScanSummary();
                }

                summary.Cancelled = true;
            }

            if (progressResult != null && progressResult.Error != null && failure == null)
            {
                failure = progressResult.Error;
            }

            CompleteScan(trigger, summary ?? new ScanSummary(), failure);
        }

        private List<GameScanInput> BuildInputs(List<Guid> gameIds)
        {
            var idSet = gameIds == null ? null : new HashSet<Guid>(gameIds);
            return PlayniteApi.Database.Games
                .Where(game => idSet == null || idSet.Contains(game.Id))
                .Select(game => appIdResolver.BuildInput(game))
                .ToList();
        }

        private ScanSummary RunScan(
            List<GameScanInput> inputs,
            CancellationToken cancellationToken,
            Action<int, int, string> updateProgress)
        {
            var summary = new ScanSummary();

            updateProgress(0, inputs.Count, "\u5f00\u59cb\u68c0\u67e5 Steam \u66f4\u65b0...");

            using (var client = new SteamEventClient())
            {
                var eventCache = new Dictionary<int, SteamUpdateEvent>();
                var errorCache = new Dictionary<int, string>();
                var checkUninstalledGames = settings.Settings.CheckUninstalledGames;

                for (var index = 0; index < inputs.Count; index++)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var input = inputs[index];
                    var currentProgress = index + 1;
                    updateProgress(
                        currentProgress,
                        inputs.Count,
                        "\u6b63\u5728\u68c0\u67e5 " + input.Name + " (" + currentProgress + "/" + inputs.Count + ")");

                    summary.Results.Add(ScanGame(input, client, eventCache, errorCache, checkUninstalledGames, cancellationToken));
                }
            }

            return summary;
        }

        private void UpdateGlobalProgress(GlobalProgressActionArgs progress, int value, int maximum, string text)
        {
            SetScanProgress(value, maximum);

            progress.IsIndeterminate = maximum <= 0;
            progress.ProgressMaxValue = Math.Max(1, maximum);
            progress.CurrentProgressValue = value;
            progress.Text = text;
        }

        private void UpdateTopPanelProgress(int value, int maximum, string text)
        {
            SetScanProgress(value, maximum);
        }

        private void SetScanProgress(int value, int maximum)
        {
            scanProgressValue = value;
            scanProgressMaximum = maximum;
            BeginOnUi(RefreshTopPanelItem);
        }

        private void CompleteScan(ScanTrigger trigger, ScanSummary summary, Exception failure)
        {
            TagChangeSummary tagChanges;
            if (failure == null)
            {
                tagChanges = ApplyTags(summary);
            }
            else
            {
                tagChanges = new TagChangeSummary();
            }

            lastSummary = summary;
            lastTagChanges = tagChanges;
            if (failure == null)
            {
                try
                {
                    statusCache.UpdateFromSummary(summary);
                }
                catch (Exception exception)
                {
                    logger.Error(exception, "Failed to update Steam update status cache.");
                }
            }

            lock (scanLock)
            {
                isScanning = false;
                scanProgressValue = 0;
                scanProgressMaximum = 0;
            }

            RefreshUiExtensionItems();
            NotifyGameDetailsStatusChanged();

            if (failure != null)
            {
                if (trigger == ScanTrigger.Manual)
                {
                    PlayniteApi.Dialogs.ShowErrorMessage(failure.GetBaseException().Message, "Steam Update Checker");
                }
                else if (trigger == ScanTrigger.GameMenu)
                {
                    ShowGameMenuScanNotification(summary, failure);
                }
                else
                {
                    ShowStartupNotification(summary, failure);
                }

                return;
            }

            if (trigger == ScanTrigger.Manual)
            {
                ShowLastScanResults();
            }
            else if (trigger == ScanTrigger.GameMenu)
            {
                ShowGameMenuScanNotification(summary, null);
            }
            else
            {
                ShowStartupNotification(summary, null);
            }
        }

        private void ShowGameMenuScanNotification(ScanSummary summary, Exception failure)
        {
            PlayniteApi.Notifications.Remove(GameMenuNotificationId);

            if (failure != null)
            {
                PlayniteApi.Notifications.Add(new NotificationMessage(
                    GameMenuNotificationId,
                    "Steam Update Checker failed: " + failure.GetBaseException().Message,
                    NotificationType.Error,
                    ShowLastScanResults));
                return;
            }

            var updateCount = summary.Count(ScanStatus.UpdateAvailable);
            var currentCount = summary.Count(ScanStatus.Current);
            var errorCount = summary.Count(ScanStatus.Error);
            var checkedCount = summary.Results.Count(result =>
                result.Status != ScanStatus.SkippedSteamLibraryGame &&
                result.Status != ScanStatus.SkippedNotInstalled);

            var message = "Steam Update Checker: \u5df2\u68c0\u67e5 " + checkedCount + " \u4e2a\u6e38\u620f";
            if (updateCount > 0)
            {
                message += "\uff0c" + updateCount + " \u4e2a\u53ef\u80fd\u9700\u8981\u66f4\u65b0\u3002";
            }
            else if (errorCount > 0)
            {
                message += "\uff0c" + errorCount + " \u4e2a\u68c0\u67e5\u5931\u8d25\u3002";
            }
            else
            {
                message += "\uff0c" + currentCount + " \u4e2a\u5df2\u662f\u6700\u65b0\u3002";
            }

            PlayniteApi.Notifications.Add(new NotificationMessage(
                GameMenuNotificationId,
                message,
                errorCount > 0 ? NotificationType.Error : NotificationType.Info,
                ShowLastScanResults));
        }

        private void ShowStartupNotification(ScanSummary summary, Exception failure)
        {
            if (!settings.Settings.ShowNotificationAfterStartupScan)
            {
                return;
            }

            PlayniteApi.Notifications.Remove(NotificationId);

            if (failure != null)
            {
                PlayniteApi.Notifications.Add(new NotificationMessage(
                    NotificationId,
                    "Steam Update Checker failed: " + failure.GetBaseException().Message,
                    NotificationType.Error,
                    ShowLastScanResults));
                return;
            }

            var updateCount = summary.Count(ScanStatus.UpdateAvailable);
            var errorCount = summary.Count(ScanStatus.Error);
            if (updateCount > 0)
            {
                PlayniteApi.Notifications.Add(new NotificationMessage(
                    NotificationId,
                    "Steam Update Checker: " + updateCount + " games may need updates.",
                    NotificationType.Info,
                    ShowLastScanResults));
            }
            else if (errorCount > 0)
            {
                PlayniteApi.Notifications.Add(new NotificationMessage(
                    NotificationId,
                    "Steam Update Checker: " + errorCount + " games could not be checked.",
                    NotificationType.Error,
                    ShowLastScanResults));
            }
        }

        private void UpdateReferenceTime(List<Guid> gameIds)
        {
            if (gameIds == null || gameIds.Count == 0)
            {
                return;
            }

            var inputs = InvokeOnUi(() => BuildReferenceTimeUpdateInputs(gameIds));
            Task.Run(() =>
            {
                var results = inputs.Select(input => new ReferenceTimeUpdateResult
                {
                    GameId = input.GameId,
                    GameName = input.GameName,
                    InstallSize = CalculateInstallSize(input.InstallDirectory)
                }).ToList();

                BeginOnUi(() => CompleteReferenceTimeUpdate(results));
            });
        }

        private List<ReferenceTimeUpdateInput> BuildReferenceTimeUpdateInputs(List<Guid> gameIds)
        {
            var idSet = new HashSet<Guid>(gameIds);
            return PlayniteApi.Database.Games
                .Where(game => idSet.Contains(game.Id))
                .Select(game => new ReferenceTimeUpdateInput
                {
                    GameId = game.Id,
                    GameName = game.Name,
                    InstallDirectory = ExpandGameString(game, game.InstallDirectory)
                })
                .ToList();
        }

        private void CompleteReferenceTimeUpdate(List<ReferenceTimeUpdateResult> results)
        {
            var now = DateTime.Now;
            var resultMap = results.ToDictionary(result => result.GameId);
            var updateTag = FindUpdateTag();
            var gamesToUpdate = PlayniteApi.Database.Games
                .Where(game => resultMap.ContainsKey(game.Id))
                .ToList();

            var recalculatedSizeCount = 0;
            var clearedTagCount = 0;
            foreach (var game in gamesToUpdate)
            {
                ReferenceTimeUpdateResult result;
                if (!resultMap.TryGetValue(game.Id, out result))
                {
                    continue;
                }

                game.LastActivity = now;
                if (result.InstallSize.HasValue)
                {
                    game.InstallSize = result.InstallSize;
                    game.LastSizeScanDate = now;
                    recalculatedSizeCount += 1;
                }

                if (updateTag != null && game.TagIds != null && game.TagIds.Remove(updateTag.Id))
                {
                    clearedTagCount += 1;
                }
            }

            if (gamesToUpdate.Count > 0)
            {
                PlayniteApi.Database.Games.Update(gamesToUpdate);
            }

            RefreshUiExtensionItems();
            NotifyGameDetailsStatusChanged();

            PlayniteApi.Notifications.Remove(UpdateReferenceNotificationId);
            PlayniteApi.Notifications.Add(
                UpdateReferenceNotificationId,
                "\u5df2\u66f4\u65b0 " + gamesToUpdate.Count + " \u4e2a\u6e38\u620f\u7684\u6700\u8fd1\u6d3b\u52a8\u65f6\u95f4\uff0c\u91cd\u65b0\u8ba1\u7b97 " +
                    recalculatedSizeCount + " \u4e2a\u5360\u7528\u7a7a\u95f4\uff0c\u6e05\u9664 " + clearedTagCount + " \u4e2a\u5f85\u66f4\u65b0\u6807\u8bb0\u3002",
                NotificationType.Info);
        }

        private static ulong? CalculateInstallSize(string installDirectory)
        {
            if (string.IsNullOrWhiteSpace(installDirectory) || !System.IO.Directory.Exists(installDirectory))
            {
                return null;
            }

            ulong total = 0;
            var directories = new Stack<string>();
            directories.Push(installDirectory);

            while (directories.Count > 0)
            {
                var directory = directories.Pop();
                try
                {
                    foreach (var file in System.IO.Directory.EnumerateFiles(directory))
                    {
                        try
                        {
                            total += (ulong)new System.IO.FileInfo(file).Length;
                        }
                        catch
                        {
                            // Ignore files that disappear or cannot be read.
                        }
                    }

                    foreach (var subdirectory in System.IO.Directory.EnumerateDirectories(directory))
                    {
                        try
                        {
                            if ((System.IO.File.GetAttributes(subdirectory) & System.IO.FileAttributes.ReparsePoint) == 0)
                            {
                                directories.Push(subdirectory);
                            }
                        }
                        catch
                        {
                            // Ignore inaccessible subdirectories.
                        }
                    }
                }
                catch
                {
                    // Ignore inaccessible directories and continue with the rest.
                }
            }

            return total;
        }

        private string ExpandGameString(Game game, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            try
            {
                return PlayniteApi.ExpandGameVariables(game, value);
            }
            catch
            {
                return value;
            }
        }

        private static GameScanResult ScanGame(
            GameScanInput input,
            SteamEventClient client,
            Dictionary<int, SteamUpdateEvent> eventCache,
            Dictionary<int, string> errorCache,
            bool checkUninstalledGames,
            CancellationToken cancellationToken)
        {
            var result = new GameScanResult
            {
                Input = input
            };

            if (!input.IsInstalled && !checkUninstalledGames)
            {
                result.Status = ScanStatus.SkippedNotInstalled;
                return result;
            }

            if (input.IsSteamLibraryGame)
            {
                result.Status = ScanStatus.SkippedSteamLibraryGame;
                return result;
            }

            if (!input.AppId.HasValue)
            {
                result.Status = ScanStatus.NoAppId;
                return result;
            }

            SteamUpdateEvent latestEvent;
            if (eventCache.ContainsKey(input.AppId.Value))
            {
                latestEvent = eventCache[input.AppId.Value];
            }
            else if (errorCache.ContainsKey(input.AppId.Value))
            {
                result.Status = ScanStatus.Error;
                result.ErrorMessage = errorCache[input.AppId.Value];
                return result;
            }
            else
            {
                try
                {
                    latestEvent = client
                        .GetLatestUpdateEventAsync(input.AppId.Value, cancellationToken)
                        .GetAwaiter()
                        .GetResult();
                    eventCache[input.AppId.Value] = latestEvent;
                }
                catch (OperationCanceledException)
                {
                    result.Status = ScanStatus.Cancelled;
                    return result;
                }
                catch (Exception exception)
                {
                    var message = exception.GetBaseException().Message;
                    errorCache[input.AppId.Value] = message;
                    result.Status = ScanStatus.Error;
                    result.ErrorMessage = message;
                    logger.Error(exception, "Failed to fetch Steam update events for AppID " + input.AppId.Value);
                    return result;
                }
            }

            result.LatestSteamEvent = latestEvent;

            if (latestEvent == null)
            {
                result.Status = ScanStatus.NoSteamUpdateEvents;
                return result;
            }

            if (!input.ReferenceTime.HasValue)
            {
                result.Status = ScanStatus.NoReferenceTime;
                return result;
            }

            result.Status = latestEvent.PublishedAt > input.ReferenceTime.Value.AddMinutes(1)
                ? ScanStatus.UpdateAvailable
                : ScanStatus.Current;

            return result;
        }

        private TagChangeSummary ApplyTags(ScanSummary summary)
        {
            var updateTag = FindUpdateTag();
            var needsTag = summary.Results.Any(result => result.ShouldHaveUpdateTag);

            if (updateTag == null && needsTag)
            {
                updateTag = PlayniteApi.Database.Tags.Add(new List<string> { UpdateTagName }).First();
            }

            if (updateTag == null)
            {
                return new TagChangeSummary();
            }

            var changedGames = new List<Game>();
            var changes = new TagChangeSummary();

            foreach (var result in summary.Results)
            {
                var game = result.Input.Game;
                if (result.ShouldHaveUpdateTag)
                {
                    if (game.TagIds == null)
                    {
                        game.TagIds = new List<Guid>();
                    }

                    if (!game.TagIds.Contains(updateTag.Id))
                    {
                        game.TagIds.Add(updateTag.Id);
                        changedGames.Add(game);
                        changes.Added += 1;
                    }
                }
                else if (result.ShouldClearUpdateTag && game.TagIds != null && game.TagIds.Remove(updateTag.Id))
                {
                    changedGames.Add(game);
                    changes.Removed += 1;
                }
            }

            if (changedGames.Count > 0)
            {
                PlayniteApi.Database.Games.Update(changedGames);
            }

            return changes;
        }

        private Tag FindUpdateTag()
        {
            return PlayniteApi.Database.Tags.FirstOrDefault(tag =>
                string.Equals(tag.Name, UpdateTagName, StringComparison.OrdinalIgnoreCase));
        }

        private void EnsureUiItems()
        {
            if (sidebarItem == null)
            {
                sidebarItem = new SidebarItem
                {
                    Type = SiderbarItemType.Button,
                    Icon = CreateSidebarIcon(),
                    IconPadding = new Thickness(8),
                    Title = "Steam \u5f85\u66f4\u65b0: 0",
                    Visible = true,
                    Activated = ShowPendingUpdatesWindow
                };
            }

            if (topPanelItem == null)
            {
                topPanelItem = new TopPanelItem
                {
                    Icon = CreateTopPanelContent(),
                    Title = "\u68c0\u67e5 Steam \u66f4\u65b0",
                    Visible = false,
                    Activated = ShowLastScanResults
                };
            }
        }

        private void RefreshTopPanelItem()
        {
            if (topPanelItem == null)
            {
                return;
            }

            topPanelItem.Visible = isScanning;
            if (!isScanning)
            {
                topPanelItem.Title = "\u68c0\u67e5 Steam \u66f4\u65b0";
                if (topPanelText != null)
                {
                    topPanelText.Text = string.Empty;
                }

                return;
            }

            var text = scanProgressMaximum > 0
                ? "Steam \u68c0\u67e5 " + scanProgressValue + "/" + scanProgressMaximum
                : "Steam \u68c0\u67e5\u4e2d...";

            topPanelItem.Title = text;
            if (topPanelText != null)
            {
                topPanelText.Text = text;
            }
        }

        private static Path CreateSidebarIcon()
        {
            return CreateSyncIcon(24);
        }

        private StackPanel CreateTopPanelContent()
        {
            var panel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 8, 0)
            };

            panel.Children.Add(CreateSyncIcon(16));

            topPanelText = new TextBlock
            {
                Text = "Steam \u68c0\u67e5\u4e2d...",
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 12
            };
            topPanelText.SetBinding(TextBlock.ForegroundProperty, new Binding("Foreground")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Control), 1)
            });

            panel.Children.Add(topPanelText);
            return panel;
        }

        private static Path CreateSyncIcon(double size)
        {
            var icon = new Path
            {
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                Data = Geometry.Parse("M17.65 6.35C16.2 4.9 14.21 4 12 4C7.58 4 4.02 7.58 4.02 12S7.58 20 12 20C15.73 20 18.84 17.45 19.73 14H17.65C16.82 16.33 14.6 18 12 18C8.69 18 6 15.31 6 12S8.69 6 12 6C13.66 6 15.14 6.69 16.22 7.78L13 11H20V4L17.65 6.35Z"),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            icon.SetBinding(Shape.FillProperty, new Binding("Foreground")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Control), 1)
            });
            return icon;
        }

        internal void NotifyGameDetailsStatusChanged()
        {
            var handler = GameDetailsStatusChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void RegisterCustomElements()
        {
            try
            {
                PlayniteApi.AddCustomElementSupport(this, new AddCustomElementSupportArgs
                {
                    SourceName = "SteamUpdateChecker",
                    ElementList = new List<string> { GameDetailsElementName }
                });
            }
            catch (Exception exception)
            {
                logger.Error(exception, "Failed to register Steam update game details control.");
            }
        }

        private void BeginOnUi(Action action)
        {
            var dispatcher = GetDispatcher();
            if (dispatcher == null || dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                dispatcher.BeginInvoke(action);
            }
        }

        private T InvokeOnUi<T>(Func<T> action)
        {
            var dispatcher = GetDispatcher();
            if (dispatcher == null || dispatcher.CheckAccess())
            {
                return action();
            }

            return (T)dispatcher.Invoke(action);
        }

        private Dispatcher GetDispatcher()
        {
            return PlayniteApi.MainView == null ? null : PlayniteApi.MainView.UIDispatcher;
        }

        private enum ScanTrigger
        {
            Manual,
            Startup,
            GameMenu
        }

        private sealed class ReferenceTimeUpdateInput
        {
            public Guid GameId { get; set; }
            public string GameName { get; set; }
            public string InstallDirectory { get; set; }
        }

        private sealed class ReferenceTimeUpdateResult
        {
            public Guid GameId { get; set; }
            public string GameName { get; set; }
            public ulong? InstallSize { get; set; }
        }
    }
}
