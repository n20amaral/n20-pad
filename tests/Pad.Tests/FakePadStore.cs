using System.Collections.Concurrent;
using Pad.Core;

namespace Pad.Tests;

public sealed class FakePadStore : IPadStore
{
    public ConcurrentDictionary<string, string> Pads { get; } = new();

    public Task<PadContent?> GetAsync(PadName name, CancellationToken ct = default) =>
        Task.FromResult(Pads.TryGetValue(name.Value, out var text)
            ? new PadContent(text, DateTimeOffset.UnixEpoch)
            : null);

    public Task SaveAsync(PadName name, string text, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(text)) Pads.TryRemove(name.Value, out _);
        else Pads[name.Value] = text;
        return Task.CompletedTask;
    }

    public List<DateTimeOffset> DeleteCutoffs { get; } = [];

    public Task<int> DeleteNotSavedSinceAsync(DateTimeOffset cutoff, CancellationToken ct = default)
    {
        lock (DeleteCutoffs) DeleteCutoffs.Add(cutoff);
        return Task.FromResult(0);
    }

    public List<string> Opened { get; } = [];

    public Task MarkOpenedAsync(PadName name, CancellationToken ct = default)
    {
        lock (Opened) Opened.Add(name.Value);
        return Task.CompletedTask;
    }

    public List<RecentPad> Recent { get; } = [];

    public Task<IReadOnlyList<RecentPad>> RecentlyOpenedAsync(int count, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RecentPad>>(Recent.Take(count).ToList());
}
