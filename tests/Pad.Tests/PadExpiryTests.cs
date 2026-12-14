using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Pad.Core;
using Pad.Web.Data;

namespace Pad.Tests;

public class PadExpiryTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private readonly FakePadStore _store = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero));

    private async Task<PadExpiry> Start(int expireAfterDays)
    {
        var expiry = new PadExpiry(_store, Options.Create(new PadOptions { ExpireAfterDays = expireAfterDays }),
            _time, NullLogger<PadExpiry>.Instance);
        await expiry.StartAsync(Ct);
        return expiry;
    }

    private int Runs() { lock (_store.DeleteCutoffs) return _store.DeleteCutoffs.Count; }

    [Fact]
    public async Task Deletes_pads_older_than_the_setting_at_startup_and_every_hour()
    {
        using var expiry = await Start(expireAfterDays: 30);
        await WaitFor(() => Runs() == 1);
        Assert.Equal(_time.GetUtcNow().AddDays(-30), _store.DeleteCutoffs[0]);

        _time.Advance(TimeSpan.FromHours(1));
        await WaitFor(() => Runs() == 2);
        Assert.Equal(_time.GetUtcNow().AddDays(-30), _store.DeleteCutoffs[1]);

        await expiry.StopAsync(Ct);
    }

    [Fact]
    public async Task Zero_days_keeps_pads_forever()
    {
        using var expiry = await Start(expireAfterDays: 0);
        _time.Advance(TimeSpan.FromHours(3));
        await Task.Delay(200, Ct);

        Assert.Equal(0, Runs());
        await expiry.StopAsync(Ct);
    }

    [Fact]
    public void The_app_runs_expiry_in_the_background()
    {
        using var factory = new PadFactory();
        Assert.Contains(factory.Services.GetServices<IHostedService>(), s => s is PadExpiry);
    }

    private static async Task WaitFor(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(50, Ct);
        Assert.True(condition());
    }
}
