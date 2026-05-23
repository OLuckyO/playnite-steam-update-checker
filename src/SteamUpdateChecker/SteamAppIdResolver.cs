using Playnite.SDK;
using Playnite.SDK.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace SteamUpdateChecker
{
    internal sealed class SteamAppIdResolver
    {
        private static readonly Regex SteamAppIdMarkerRegex = new Regex(
            @"\bSteam\s*App\s*Id\b\s*[:=]\s*(\d{2,10})|\bSteamAppId\b\s*[:=]\s*(\d{2,10})",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex SteamUrlRegex = new Regex(
            @"(?:store\.steampowered\.com/app/|steamcommunity\.com/app/|steam://(?:run|rungameid)/)(\d{2,10})",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex NumericRegex = new Regex(@"^\d{2,10}$", RegexOptions.Compiled);

        private readonly IPlayniteAPI playniteApi;

        public SteamAppIdResolver(IPlayniteAPI playniteApi)
        {
            this.playniteApi = playniteApi;
        }

        public GameScanInput BuildInput(Game game)
        {
            var candidateDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var candidateTexts = new List<string>();
            string localExecutable = null;

            AddText(candidateTexts, game.GameId);
            AddText(candidateTexts, game.Notes);
            AddText(candidateTexts, game.Description);

            if (game.Links != null)
            {
                foreach (var link in game.Links)
                {
                    AddText(candidateTexts, link.Name);
                    AddText(candidateTexts, link.Url);
                }
            }

            AddDirectory(candidateDirectories, ExpandString(game, game.InstallDirectory));
            CollectActionData(game, candidateTexts, candidateDirectories, ref localExecutable);

            var appId = ResolveFromTexts(candidateTexts);

            if (!appId.HasValue)
            {
                appId = ResolveFromSteamAppIdFiles(candidateDirectories);
            }

            var executableModified = ResolveLocalExecutableModified(localExecutable, candidateDirectories);

            return new GameScanInput
            {
                Game = game,
                Name = game.Name,
                SourceName = game.Source == null ? null : game.Source.Name,
                IsInstalled = game.IsInstalled,
                IsSteamLibraryGame = IsSteamLibraryGame(game),
                AppId = appId,
                PlayniteRecentActivity = game.RecentActivity,
                LocalExecutableModified = executableModified.Modified,
                LocalExecutablePath = executableModified.Path
            };
        }

        private void CollectActionData(
            Game game,
            List<string> candidateTexts,
            HashSet<string> candidateDirectories,
            ref string localExecutable)
        {
            if (game.GameActions == null)
            {
                return;
            }

            foreach (var action in game.GameActions)
            {
                var expanded = ExpandAction(game, action);
                if (expanded == null)
                {
                    continue;
                }

                AddText(candidateTexts, expanded.Path);
                AddText(candidateTexts, expanded.Arguments);
                AddText(candidateTexts, expanded.AdditionalArguments);
                AddText(candidateTexts, expanded.WorkingDir);
                AddText(candidateTexts, expanded.TrackingPath);

                AddDirectory(candidateDirectories, expanded.WorkingDir);

                var path = CleanPath(expanded.Path);
                if (!string.IsNullOrEmpty(path))
                {
                    if (File.Exists(path))
                    {
                        AddDirectory(candidateDirectories, Path.GetDirectoryName(path));

                        if (localExecutable == null &&
                            expanded.Type == GameActionType.File &&
                            IsExecutable(path) &&
                            expanded.IsPlayAction)
                        {
                            localExecutable = path;
                        }
                    }
                    else if (Directory.Exists(path))
                    {
                        AddDirectory(candidateDirectories, path);
                    }
                }

                var trackingPath = CleanPath(expanded.TrackingPath);
                if (!string.IsNullOrEmpty(trackingPath))
                {
                    if (File.Exists(trackingPath))
                    {
                        AddDirectory(candidateDirectories, Path.GetDirectoryName(trackingPath));
                    }
                    else if (Directory.Exists(trackingPath))
                    {
                        AddDirectory(candidateDirectories, trackingPath);
                    }
                }
            }
        }

        private int? ResolveFromTexts(IEnumerable<string> texts)
        {
            foreach (var text in texts.Where(value => !string.IsNullOrWhiteSpace(value)))
            {
                var markerMatch = SteamAppIdMarkerRegex.Match(text);
                if (markerMatch.Success)
                {
                    var value = markerMatch.Groups[1].Success
                        ? markerMatch.Groups[1].Value
                        : markerMatch.Groups[2].Value;

                    return ParseAppId(value);
                }

                var urlMatch = SteamUrlRegex.Match(text);
                if (urlMatch.Success)
                {
                    return ParseAppId(urlMatch.Groups[1].Value);
                }
            }

            foreach (var text in texts.Where(value => !string.IsNullOrWhiteSpace(value)))
            {
                var trimmed = text.Trim();
                if (NumericRegex.IsMatch(trimmed))
                {
                    return ParseAppId(trimmed);
                }
            }

            return null;
        }

        private int? ResolveFromSteamAppIdFiles(IEnumerable<string> candidateDirectories)
        {
            foreach (var directory in candidateDirectories.Where(Directory.Exists))
            {
                var path = Path.Combine(directory, "steam_appid.txt");
                if (!File.Exists(path))
                {
                    continue;
                }

                try
                {
                    var firstLine = File.ReadLines(path).FirstOrDefault();
                    var appId = ParseAppId(firstLine);
                    if (appId.HasValue)
                    {
                        return appId;
                    }
                }
                catch
                {
                    // Ignore unreadable marker files and continue with other candidates.
                }
            }

            return null;
        }

        private LocalExecutableInfo ResolveLocalExecutableModified(
            string preferredExecutable,
            IEnumerable<string> candidateDirectories)
        {
            if (!string.IsNullOrEmpty(preferredExecutable) && File.Exists(preferredExecutable))
            {
                return new LocalExecutableInfo
                {
                    Path = preferredExecutable,
                    Modified = File.GetLastWriteTime(preferredExecutable)
                };
            }

            var executables = new List<string>();
            foreach (var directory in candidateDirectories.Where(Directory.Exists))
            {
                try
                {
                    executables.AddRange(Directory.EnumerateFiles(directory, "*.exe", SearchOption.TopDirectoryOnly));
                }
                catch
                {
                    // Ignore directories we cannot enumerate.
                }
            }

            var newestExecutable = executables
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(path => new LocalExecutableInfo
                {
                    Path = path,
                    Modified = File.GetLastWriteTime(path)
                })
                .OrderByDescending(info => info.Modified)
                .FirstOrDefault();

            return newestExecutable ?? new LocalExecutableInfo();
        }

        private GameAction ExpandAction(Game game, GameAction action)
        {
            try
            {
                return playniteApi.ExpandGameVariables(game, action.GetCopy());
            }
            catch
            {
                return action;
            }
        }

        private string ExpandString(Game game, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            try
            {
                return playniteApi.ExpandGameVariables(game, value);
            }
            catch
            {
                return value;
            }
        }

        private static bool IsSteamLibraryGame(Game game)
        {
            return game.Source != null &&
                string.Equals(game.Source.Name, "Steam", StringComparison.OrdinalIgnoreCase);
        }

        private static int? ParseAppId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            int appId;
            if (int.TryParse(value.Trim(), out appId) && appId > 0)
            {
                return appId;
            }

            return null;
        }

        private static void AddText(List<string> values, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                values.Add(value);
            }
        }

        private static void AddDirectory(HashSet<string> directories, string directory)
        {
            var cleaned = CleanPath(directory);
            if (string.IsNullOrWhiteSpace(cleaned))
            {
                return;
            }

            try
            {
                if (File.Exists(cleaned))
                {
                    cleaned = Path.GetDirectoryName(cleaned);
                }

                if (!string.IsNullOrWhiteSpace(cleaned))
                {
                    directories.Add(cleaned);
                }
            }
            catch
            {
                // Ignore invalid paths.
            }
        }

        private static string CleanPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            var cleaned = Environment.ExpandEnvironmentVariables(path.Trim().Trim('"'));

            if (File.Exists(cleaned) || Directory.Exists(cleaned))
            {
                return cleaned;
            }

            var exeIndex = cleaned.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exeIndex > 0)
            {
                return cleaned.Substring(0, exeIndex + 4).Trim().Trim('"');
            }

            return cleaned;
        }

        private static bool IsExecutable(string path)
        {
            return string.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase);
        }

        private sealed class LocalExecutableInfo
        {
            public string Path { get; set; }
            public DateTime? Modified { get; set; }
        }
    }
}
