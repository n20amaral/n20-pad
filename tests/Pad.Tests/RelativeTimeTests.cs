using Pad.Core;

namespace Pad.Tests;

public class RelativeTimeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, "just now")]
    [InlineData(59, "just now")]
    [InlineData(60, "1 min ago")]
    [InlineData(59 * 60, "59 min ago")]
    [InlineData(60 * 60, "1 h ago")]
    [InlineData(23 * 3600 + 3599, "23 h ago")]
    [InlineData(24 * 3600, "yesterday")]
    [InlineData(2 * 86400, "2 days ago")]
    [InlineData(13 * 86400, "13 days ago")]
    [InlineData(14 * 86400, "2 weeks ago")]
    [InlineData(55 * 86400, "7 weeks ago")]
    [InlineData(56 * 86400, "20 Oct 2026")]
    [InlineData(-30, "just now")] // a replica's clock a little ahead
    public void Says_how_long_ago(int secondsAgo, string expected)
    {
        Assert.Equal(expected, RelativeTime.Format(Now.AddSeconds(-secondsAgo), Now));
    }
}
