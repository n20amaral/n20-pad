using System.Collections.Concurrent;
using Npgsql;
using Pad.Core;

namespace Pad.Web.Data;

/// <summary>
/// Live sync between replicas with Postgres LISTEN/NOTIFY. <see cref="EfPadStore"/> sends
/// NOTIFY pad_changed with the pad name on every save; each replica keeps one connection
/// listening and calls the subscribers (open pad pages) for that name.
/// </summary>
public sealed class PostgresPadChanges(string connectionString, ILogger<PostgresPadChanges> logger)
    : BackgroundService, IPadChanges
{
    public const string Channel = "pad_changed";
    public const string ApplicationName = "n20-pad-changes";

    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

    private readonly ConcurrentDictionary<Guid, (string Name, Func<Task> OnChanged)> _subscribers = new();
    private TaskCompletionSource _listening = NewSignal();

    /// <summary>Completes once LISTEN is active (again, after a reconnect).</summary>
    public Task WhenListening => Volatile.Read(ref _listening).Task;

    public IDisposable Subscribe(PadName name, Func<Task> onChanged)
    {
        var id = Guid.NewGuid();
        _subscribers[id] = (name.Value, onChanged);
        return new Subscription(() => _subscribers.TryRemove(id, out _));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = new NpgsqlConnectionStringBuilder(connectionString)
        {
            ApplicationName = ApplicationName,
            Pooling = false,   // a dedicated connection, never handed back to a pool
            KeepAlive = 30,    // notice a dead primary even when no pad is being saved
        }.ConnectionString;
        var reconnecting = false;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = new NpgsqlConnection(settings);
                await connection.OpenAsync(stoppingToken);
                connection.Notification += (_, e) => Notify(e.Payload);
                await using (var listen = new NpgsqlCommand($"LISTEN {Channel}", connection))
                {
                    await listen.ExecuteNonQueryAsync(stoppingToken);
                }

                Volatile.Read(ref _listening).TrySetResult();
                if (reconnecting)
                {
                    // Saves made while we were disconnected were not heard: let every page reload.
                    NotifyAll();
                }

                while (true)
                {
                    await connection.WaitAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Lost the pad change listener connection; retrying in {Delay}", RetryDelay);
                if (Volatile.Read(ref _listening).Task.IsCompleted)
                {
                    Volatile.Write(ref _listening, NewSignal());
                }
                reconnecting = true;
                try
                {
                    await Task.Delay(RetryDelay, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private void Notify(string name)
    {
        foreach (var (_, subscriber) in _subscribers)
        {
            if (subscriber.Name == name)
            {
                _ = Invoke(subscriber.OnChanged);
            }
        }
    }

    private void NotifyAll()
    {
        foreach (var (_, subscriber) in _subscribers)
        {
            _ = Invoke(subscriber.OnChanged);
        }
    }

    private async Task Invoke(Func<Task> onChanged)
    {
        try
        {
            await onChanged();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "A pad change subscriber failed");
        }
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private sealed class Subscription(Action dispose) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0) dispose();
        }
    }
}
