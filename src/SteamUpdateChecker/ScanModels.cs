using Playnite.SDK.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SteamUpdateChecker
{
    internal enum ScanStatus
    {
        UpdateAvailable,
        Current,
        NoSteamUpdateEvents,
        NoReferenceTime,
        NoAppId,
        SkippedSteamLibraryGame,
        SkippedNotInstalled,
        Error,
        Cancelled
    }

    internal sealed class GameScanInput
    {
        public Game Game { get; set; }
        public string Name { get; set; }
        public string SourceName { get; set; }
        public bool IsInstalled { get; set; }
        public bool IsSteamLibraryGame { get; set; }
        public int? AppId { get; set; }
        public DateTime? PlayniteRecentActivity { get; set; }
        public DateTime? LocalExecutableModified { get; set; }
        public string LocalExecutablePath { get; set; }

        public DateTime? ReferenceTime
        {
            get
            {
                return DateTimeHelpers.Max(PlayniteRecentActivity, LocalExecutableModified);
            }
        }
    }

    internal sealed class GameScanResult
    {
        public GameScanInput Input { get; set; }
        public SteamUpdateEvent LatestSteamEvent { get; set; }
        public ScanStatus Status { get; set; }
        public string ErrorMessage { get; set; }

        public bool ShouldHaveUpdateTag
        {
            get { return Status == ScanStatus.UpdateAvailable; }
        }

        public bool ShouldClearUpdateTag
        {
            get
            {
                return Status == ScanStatus.Current ||
                    Status == ScanStatus.NoSteamUpdateEvents ||
                    Status == ScanStatus.NoReferenceTime ||
                    Status == ScanStatus.NoAppId ||
                    Status == ScanStatus.SkippedSteamLibraryGame ||
                    Status == ScanStatus.SkippedNotInstalled;
            }
        }
    }

    internal sealed class ScanSummary
    {
        public ScanSummary()
        {
            Results = new List<GameScanResult>();
        }

        public bool Cancelled { get; set; }
        public List<GameScanResult> Results { get; private set; }

        public int Count(ScanStatus status)
        {
            return Results.Count(result => result.Status == status);
        }

        public string ToDialogText(int tagAdds, int tagRemoves)
        {
            var builder = new StringBuilder();
            builder.AppendLine("Steam Update Checker \u626b\u63cf\u7ed3\u679c");
            builder.AppendLine();
            builder.AppendLine("\u68c0\u67e5\u5019\u9009\u6e38\u620f: " + CountScannedCandidates());
            builder.AppendLine("\u53d1\u73b0 AppID: " + Results.Count(result =>
                result.Input.AppId.HasValue &&
                result.Status != ScanStatus.SkippedSteamLibraryGame &&
                result.Status != ScanStatus.SkippedNotInstalled));
            builder.AppendLine("\u53ef\u80fd\u9700\u8981\u66f4\u65b0: " + Count(ScanStatus.UpdateAvailable));
            builder.AppendLine("\u5df2\u662f\u6700\u65b0: " + Count(ScanStatus.Current));
            builder.AppendLine("\u65e0 Steam \u66f4\u65b0/\u8865\u4e01\u4e8b\u4ef6: " + Count(ScanStatus.NoSteamUpdateEvents));
            builder.AppendLine("\u7f3a\u5c11\u5bf9\u6bd4\u65f6\u95f4: " + Count(ScanStatus.NoReferenceTime));
            builder.AppendLine("\u672a\u8bc6\u522b AppID: " + Count(ScanStatus.NoAppId));
            builder.AppendLine("\u8df3\u8fc7 Steam \u5e93\u6e38\u620f: " + Count(ScanStatus.SkippedSteamLibraryGame));
            builder.AppendLine("\u8df3\u8fc7\u672a\u5b89\u88c5\u6e38\u620f: " + Count(ScanStatus.SkippedNotInstalled));
            builder.AppendLine("\u9519\u8bef: " + Count(ScanStatus.Error));
            builder.AppendLine("\u6807\u7b7e\u65b0\u589e: " + tagAdds);
            builder.AppendLine("\u6807\u7b7e\u79fb\u9664: " + tagRemoves);

            if (Cancelled)
            {
                builder.AppendLine();
                builder.AppendLine("\u626b\u63cf\u5df2\u53d6\u6d88\uff0c\u7ed3\u679c\u53ea\u5305\u542b\u5df2\u5b8c\u6210\u7684\u90e8\u5206\u3002");
            }

            ScanSummaryFormatting.AppendResultSection(builder, Results, "\u53ef\u80fd\u9700\u8981\u66f4\u65b0", ScanStatus.UpdateAvailable, 50);
            ScanSummaryFormatting.AppendResultSection(builder, Results, "\u5df2\u662f\u6700\u65b0", ScanStatus.Current, 30);
            ScanSummaryFormatting.AppendResultSection(builder, Results, "\u672a\u8bc6\u522b AppID", ScanStatus.NoAppId, 30);
            ScanSummaryFormatting.AppendResultSection(builder, Results, "\u9519\u8bef", ScanStatus.Error, 30);

            return builder.ToString();
        }

        private int CountScannedCandidates()
        {
            return Results.Count(result =>
                result.Status != ScanStatus.SkippedSteamLibraryGame &&
                result.Status != ScanStatus.SkippedNotInstalled);
        }
    }

    internal static class ScanSummaryFormatting
    {
        public static void AppendResultSection(
            StringBuilder builder,
            IEnumerable<GameScanResult> allResults,
            string title,
            ScanStatus status,
            int maxItems)
        {
            var results = allResults
                .Where(result => result.Status == status)
                .OrderBy(result => result.Input.Name)
                .Take(maxItems + 1)
                .ToList();

            if (results.Count == 0)
            {
                return;
            }

            builder.AppendLine();
            builder.AppendLine(title + ":");

            foreach (var result in results.Take(maxItems))
            {
                builder.Append("- ");
                builder.Append(result.Input.Name);

                if (result.Input.AppId.HasValue)
                {
                    builder.Append(" (AppID ");
                    builder.Append(result.Input.AppId.Value);
                    builder.Append(")");
                }

                if (result.LatestSteamEvent != null)
                {
                    builder.Append(" | Steam: ");
                    builder.Append(DateTimeHelpers.Format(result.LatestSteamEvent.PublishedAt));
                    builder.Append(" | ");
                    builder.Append(result.LatestSteamEvent.Title);
                }

                if (result.Input.ReferenceTime.HasValue)
                {
                    builder.Append(" | \u672c\u5730\u53c2\u8003: ");
                    builder.Append(DateTimeHelpers.Format(result.Input.ReferenceTime));
                }

                if (!string.IsNullOrEmpty(result.ErrorMessage))
                {
                    builder.Append(" | ");
                    builder.Append(result.ErrorMessage);
                }

                builder.AppendLine();
            }

            if (results.Count > maxItems)
            {
                builder.AppendLine("- \u8fd8\u6709\u66f4\u591a\u9879\u76ee\u672a\u663e\u793a\u3002");
            }
        }
    }

    public sealed class SteamUpdateEvent
    {
        public string Id { get; set; }
        public int EventType { get; set; }
        public string Title { get; set; }
        public DateTime PublishedAt { get; set; }
        public string Url { get; set; }
    }

    internal sealed class TagChangeSummary
    {
        public int Added { get; set; }
        public int Removed { get; set; }
    }

    internal static class DateTimeHelpers
    {
        public static DateTime? Max(DateTime? left, DateTime? right)
        {
            if (!left.HasValue)
            {
                return right;
            }

            if (!right.HasValue)
            {
                return left;
            }

            return left.Value >= right.Value ? left : right;
        }

        public static string Format(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("yyyy-MM-dd HH:mm") : "\u65e0";
        }
    }
}
