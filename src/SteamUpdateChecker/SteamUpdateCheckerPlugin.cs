using Playnite.SDK;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamUpdateChecker
{
    public sealed class SteamUpdateCheckerPlugin : GenericPlugin
    {
        private const string UpdateTagName = "Steam Update Available";
        private static readonly ILogger logger = LogManager.GetLogger();

        private readonly SteamAppIdResolver appIdResolver;
        private readonly Guid id = Guid.Parse("dc6d19b6-72ba-479c-8d04-0a360dd1399e");

        public override Guid Id
        {
            get { return id; }
        }

        public SteamUpdateCheckerPlugin(IPlayniteAPI api) : base(api)
        {
            appIdResolver = new SteamAppIdResolver(api);
            Properties = new GenericPluginProperties
            {
                HasSettings = false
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
                    Action = _ => ScanLibrary()
                }
            };
        }

        private void ScanLibrary()
        {
            var inputs = PlayniteApi.Database.Games
                .Select(game => appIdResolver.BuildInput(game))
                .ToList();

            var summary = new ScanSummary();

            PlayniteApi.Dialogs.ActivateGlobalProgress(progress =>
            {
                progress.ProgressMaxValue = inputs.Count;
                progress.CurrentProgressValue = 0;

                using (var client = new SteamEventClient())
                {
                    var eventCache = new Dictionary<int, SteamUpdateEvent>();
                    var errorCache = new Dictionary<int, string>();

                    foreach (var input in inputs)
                    {
                        if (progress.CancelToken.IsCancellationRequested)
                        {
                            summary.Cancelled = true;
                            break;
                        }

                        progress.Text = "\u68c0\u67e5 " + input.Name;
                        summary.Results.Add(ScanGame(input, client, eventCache, errorCache, progress.CancelToken));
                        progress.CurrentProgressValue += 1;
                    }
                }
            }, new GlobalProgressOptions("\u68c0\u67e5 Steam \u66f4\u65b0\u52a8\u6001", true)
            {
                IsIndeterminate = false
            });

            var tagChanges = ApplyTags(summary);
            PlayniteApi.Dialogs.ShowSelectableString(
                "\u626b\u63cf\u5b8c\u6210\u3002\u4e0b\u9762\u7684\u6587\u672c\u53ef\u4ee5\u590d\u5236\u3002",
                "Steam Update Checker",
                summary.ToDialogText(tagChanges.Added, tagChanges.Removed));
        }

        private static GameScanResult ScanGame(
            GameScanInput input,
            SteamEventClient client,
            Dictionary<int, SteamUpdateEvent> eventCache,
            Dictionary<int, string> errorCache,
            System.Threading.CancellationToken cancellationToken)
        {
            var result = new GameScanResult
            {
                Input = input
            };

            if (!input.IsInstalled)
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

        private sealed class TagChangeSummary
        {
            public int Added { get; set; }
            public int Removed { get; set; }
        }
    }
}
