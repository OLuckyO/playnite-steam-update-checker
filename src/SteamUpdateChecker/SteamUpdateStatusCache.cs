using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace SteamUpdateChecker
{
    internal sealed class SteamUpdateStatusCache
    {
        private const string CacheFileName = "steam-update-status-cache.json";

        private readonly string cachePath;
        private readonly JavaScriptSerializer serializer;
        private readonly Dictionary<string, CachedSteamUpdateStatus> entries;

        public SteamUpdateStatusCache(string pluginUserDataPath)
        {
            cachePath = Path.Combine(pluginUserDataPath, CacheFileName);
            serializer = new JavaScriptSerializer
            {
                MaxJsonLength = int.MaxValue
            };
            entries = LoadEntries();
        }

        public SteamUpdateEvent GetLatestEvent(Guid gameId)
        {
            CachedSteamUpdateStatus cached;
            return entries.TryGetValue(gameId.ToString(), out cached)
                ? cached.LatestSteamEvent
                : null;
        }

        public void UpdateFromSummary(ScanSummary summary)
        {
            if (summary == null || summary.Results == null)
            {
                return;
            }

            var changed = false;
            foreach (var result in summary.Results)
            {
                if (result == null || result.Input == null || result.Input.Game == null)
                {
                    continue;
                }

                var gameId = result.Input.Game.Id.ToString();
                if (result.ShouldHaveUpdateTag && result.LatestSteamEvent != null)
                {
                    entries[gameId] = new CachedSteamUpdateStatus
                    {
                        GameId = gameId,
                        GameName = result.Input.Name,
                        AppId = result.Input.AppId,
                        LatestSteamEvent = result.LatestSteamEvent,
                        CachedAt = DateTime.Now
                    };
                    changed = true;
                }
                else if (result.ShouldClearUpdateTag)
                {
                    changed = entries.Remove(gameId) || changed;
                }
            }

            if (changed)
            {
                SaveEntries();
            }
        }

        private Dictionary<string, CachedSteamUpdateStatus> LoadEntries()
        {
            try
            {
                if (!File.Exists(cachePath))
                {
                    return new Dictionary<string, CachedSteamUpdateStatus>();
                }

                var data = serializer.Deserialize<CachedSteamUpdateStatusFile>(File.ReadAllText(cachePath));
                return data != null && data.Games != null
                    ? data.Games
                    : new Dictionary<string, CachedSteamUpdateStatus>();
            }
            catch
            {
                return new Dictionary<string, CachedSteamUpdateStatus>();
            }
        }

        private void SaveEntries()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(cachePath));
            var data = new CachedSteamUpdateStatusFile
            {
                Games = entries
            };
            File.WriteAllText(cachePath, serializer.Serialize(data));
        }
    }

    public sealed class CachedSteamUpdateStatusFile
    {
        public Dictionary<string, CachedSteamUpdateStatus> Games { get; set; }
    }

    public sealed class CachedSteamUpdateStatus
    {
        public string GameId { get; set; }
        public string GameName { get; set; }
        public int? AppId { get; set; }
        public SteamUpdateEvent LatestSteamEvent { get; set; }
        public DateTime CachedAt { get; set; }
    }
}
