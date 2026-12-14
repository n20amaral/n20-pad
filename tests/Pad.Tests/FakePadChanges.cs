using System.Collections.Concurrent;
using Pad.Core;

namespace Pad.Tests;

public sealed class FakePadChanges : IPadChanges
{
    private readonly ConcurrentDictionary<Guid, (string Name, Func<Task> OnChanged)> _subscribers = new();

    public int Count(string name) => _subscribers.Values.Count(s => s.Name == name);

    public IDisposable Subscribe(PadName name, Func<Task> onChanged)
    {
        var id = Guid.NewGuid();
        _subscribers[id] = (name.Value, onChanged);
        return new Unsubscribe(() => _subscribers.TryRemove(id, out _));
    }

    /// <summary>As if another device saved the pad.</summary>
    public Task Raise(string name) =>
        Task.WhenAll(_subscribers.Values.Where(s => s.Name == name).Select(s => s.OnChanged()));

    private sealed class Unsubscribe(Action action) : IDisposable
    {
        public void Dispose() => action();
    }
}
