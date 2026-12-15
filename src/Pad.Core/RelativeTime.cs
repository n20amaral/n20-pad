using System.Globalization;

namespace Pad.Core;

/// <summary>"2 min ago", "yesterday", "3 weeks ago"; a date once it is two months old.</summary>
public static class RelativeTime
{
    public static string Format(DateTimeOffset then, DateTimeOffset now)
    {
        var ago = now - then;
        return ago switch
        {
            { TotalMinutes: < 1 } => "just now", // also a replica's clock slightly ahead
            { TotalHours: < 1 } => $"{(int)ago.TotalMinutes} min ago",
            { TotalDays: < 1 } => $"{(int)ago.TotalHours} h ago",
            { TotalDays: < 2 } => "yesterday",
            { TotalDays: < 14 } => $"{(int)ago.TotalDays} days ago",
            { TotalDays: < 56 } => $"{(int)ago.TotalDays / 7} weeks ago",
            _ => then.ToString("d MMM yyyy", CultureInfo.InvariantCulture),
        };
    }
}
