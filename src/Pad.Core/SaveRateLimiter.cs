using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace Pad.Core;

/// <summary>
/// At most Pad:SavesPerMinute saves per client per minute (fixed one-minute windows), so one
/// visitor of the public instance can't flood the database. Counted per replica.
/// </summary>
public sealed class SaveRateLimiter(IOptions<PadOptions> options, TimeProvider time)
{
    private readonly ConcurrentDictionary<string, Window> _windows = new();

    public bool TryAcquire(string client)
    {
        var limit = options.Value.SavesPerMinute;
        if (limit <= 0)
        {
            return true;
        }

        var minute = time.GetUtcNow().ToUnixTimeSeconds() / 60;
        var window = _windows.AddOrUpdate(
            client,
            _ => new Window(minute, 1),
            (_, w) => w.Minute == minute ? w with { Count = w.Count + 1 } : new Window(minute, 1));

        if (_windows.Count > 10_000)
        {
            foreach (var (key, w) in _windows)
            {
                if (w.Minute < minute) _windows.TryRemove(key, out _);
            }
        }

        return window.Count <= limit;
    }

    private sealed record Window(long Minute, int Count);
}
