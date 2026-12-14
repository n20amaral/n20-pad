using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Pad.Core;

namespace Pad.Tests;

public class SaveRateLimiterTests
{
    private readonly FakeTimeProvider _time = new();

    private SaveRateLimiter Limiter(int perMinute) =>
        new(Options.Create(new PadOptions { SavesPerMinute = perMinute }), _time);

    [Fact]
    public void Allows_the_configured_number_of_saves_per_minute_per_client()
    {
        var limiter = Limiter(3);

        Assert.True(limiter.TryAcquire("1.2.3.4"));
        Assert.True(limiter.TryAcquire("1.2.3.4"));
        Assert.True(limiter.TryAcquire("1.2.3.4"));
        Assert.False(limiter.TryAcquire("1.2.3.4"));
        Assert.True(limiter.TryAcquire("5.6.7.8")); // other clients are not affected
    }

    [Fact]
    public void A_new_minute_allows_saves_again()
    {
        var limiter = Limiter(1);
        Assert.True(limiter.TryAcquire("1.2.3.4"));
        Assert.False(limiter.TryAcquire("1.2.3.4"));

        _time.Advance(TimeSpan.FromMinutes(1));

        Assert.True(limiter.TryAcquire("1.2.3.4"));
    }

    [Fact]
    public void Zero_means_no_limit()
    {
        var limiter = Limiter(0);

        Assert.All(Enumerable.Range(0, 1000), _ => Assert.True(limiter.TryAcquire("1.2.3.4")));
    }
}
