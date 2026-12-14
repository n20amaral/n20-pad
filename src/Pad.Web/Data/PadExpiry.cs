using Microsoft.Extensions.Options;
using Pad.Core;

namespace Pad.Web.Data;

/// <summary>
/// Deletes pads not saved for Pad:ExpireAfterDays days (the public instance), at startup and
/// then hourly. Every replica runs it; the delete is idempotent, so that is harmless.
/// </summary>
public sealed class PadExpiry(IPadStore store, IOptions<PadOptions> options, TimeProvider time, ILogger<PadExpiry> logger)
    : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var days = options.Value.ExpireAfterDays;
        if (days <= 0)
        {
            return; // keep pads forever
        }

        using var timer = new PeriodicTimer(Interval, time);
        do
        {
            try
            {
                var deleted = await store.DeleteNotSavedSinceAsync(time.GetUtcNow().AddDays(-days), stoppingToken);
                if (deleted > 0)
                {
                    logger.LogInformation("Deleted {Count} pads not saved in {Days} days", deleted, days);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Pad expiry failed; trying again in {Interval}", Interval);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
