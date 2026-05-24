using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace SteamUpdateChecker
{
    internal sealed class SteamEventClient : IDisposable
    {
        private const string EndpointFormat =
            "https://store.steampowered.com/events/ajaxgetadjacentpartnerevents/?appid={0}&count_before=0&count_after=50&event_type_filter=12%2C13";

        private readonly HttpClient httpClient;
        private readonly JavaScriptSerializer serializer;

        public SteamEventClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(20)
            };
            var version = typeof(SteamEventClient).Assembly.GetName().Version;
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
                "SteamUpdateChecker/" + (version == null ? "0.0" : version.ToString(3)));

            serializer = new JavaScriptSerializer
            {
                MaxJsonLength = int.MaxValue
            };
        }

        public async Task<SteamUpdateEvent> GetLatestUpdateEventAsync(int appId, CancellationToken cancellationToken)
        {
            var url = string.Format(EndpointFormat, appId);
            var response = await httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var root = serializer.DeserializeObject(json) as Dictionary<string, object>;
            if (root == null || !root.ContainsKey("events"))
            {
                return null;
            }

            return EnumerateDictionaries(root["events"])
                .Select(map => ParseEvent(appId, map))
                .Where(item => item != null)
                .OrderByDescending(item => item.PublishedAt)
                .FirstOrDefault();
        }

        public void Dispose()
        {
            httpClient.Dispose();
        }

        private static SteamUpdateEvent ParseEvent(int appId, Dictionary<string, object> map)
        {
            var eventType = GetInt(map, "event_type");
            if (eventType != 12 && eventType != 13)
            {
                return null;
            }

            if (GetInt(map, "hidden") == 1)
            {
                return null;
            }

            if (map.ContainsKey("published") && GetInt(map, "published") == 0)
            {
                return null;
            }

            var announcementBody = GetDictionary(map, "announcement_body");
            var title = GetString(map, "event_name");
            var eventId = GetString(map, "event_gid");
            if (string.IsNullOrWhiteSpace(eventId))
            {
                eventId = GetString(map, "gid");
            }

            string announcementId = null;

            if (announcementBody != null)
            {
                var headline = GetString(announcementBody, "headline");
                if (!string.IsNullOrWhiteSpace(headline))
                {
                    title = headline;
                }

                announcementId = GetString(announcementBody, "gid");
            }

            var timestamp = DateTimeHelpers.Max(
                UnixToLocalDateTime(GetLong(announcementBody, "posttime")),
                UnixToLocalDateTime(GetLong(map, "rtime32_start_time")));

            if (!timestamp.HasValue)
            {
                timestamp = DateTimeHelpers.Max(
                    UnixToLocalDateTime(GetLong(map, "rtime32_last_modified")),
                    UnixToLocalDateTime(GetLong(map, "rtime_created")));
            }

            if (!timestamp.HasValue)
            {
                return null;
            }

            return new SteamUpdateEvent
            {
                Id = eventId,
                EventType = eventType.Value,
                Title = string.IsNullOrWhiteSpace(title) ? "Steam update event" : title,
                PublishedAt = timestamp.Value,
                Url = BuildEventUrl(appId, string.IsNullOrWhiteSpace(announcementId) ? eventId : announcementId)
            };
        }

        private static string BuildEventUrl(int appId, string eventId)
        {
            if (string.IsNullOrWhiteSpace(eventId))
            {
                return "https://store.steampowered.com/news/app/" + appId;
            }

            return "https://store.steampowered.com/news/app/" + appId + "/view/" + eventId;
        }

        private static IEnumerable<Dictionary<string, object>> EnumerateDictionaries(object value)
        {
            var array = value as IEnumerable;
            if (array == null)
            {
                yield break;
            }

            foreach (var item in array)
            {
                var map = item as Dictionary<string, object>;
                if (map != null)
                {
                    yield return map;
                }
            }
        }

        private static Dictionary<string, object> GetDictionary(Dictionary<string, object> map, string key)
        {
            if (map == null || !map.ContainsKey(key))
            {
                return null;
            }

            return map[key] as Dictionary<string, object>;
        }

        private static string GetString(Dictionary<string, object> map, string key)
        {
            if (map == null || !map.ContainsKey(key) || map[key] == null)
            {
                return null;
            }

            return Convert.ToString(map[key]);
        }

        private static int? GetInt(Dictionary<string, object> map, string key)
        {
            var value = GetLong(map, key);
            if (!value.HasValue)
            {
                return null;
            }

            return Convert.ToInt32(value.Value);
        }

        private static long? GetLong(Dictionary<string, object> map, string key)
        {
            if (map == null || !map.ContainsKey(key) || map[key] == null)
            {
                return null;
            }

            try
            {
                return Convert.ToInt64(map[key]);
            }
            catch
            {
                return null;
            }
        }

        private static DateTime? UnixToLocalDateTime(long? timestamp)
        {
            if (!timestamp.HasValue || timestamp.Value <= 0)
            {
                return null;
            }

            return DateTimeOffset.FromUnixTimeSeconds(timestamp.Value).LocalDateTime;
        }
    }
}
