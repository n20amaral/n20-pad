using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Pad.Core;
using Pad.Web.Data;

namespace Pad.Tests;

/// <summary>Live sync between replicas: a save on one is heard by the others through Postgres.</summary>
public class PadChangesTests(PostgresDatabase database) : IClassFixture<PostgresDatabase>, IAsyncDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);
    private readonly List<PostgresPadChanges> _listeners = [];

    private async Task<PostgresPadChanges> StartReplica()
    {
        var listener = new PostgresPadChanges(database.ConnectionString, NullLogger<PostgresPadChanges>.Instance);
        _listeners.Add(listener);
        await listener.StartAsync(Ct);
        await listener.WhenListening.WaitAsync(Wait, Ct);
        return listener;
    }

    private EfPadStore Store() => new(database.Contexts, TimeProvider.System);

    private static PadName UniqueName()
    {
        PadName.TryParse("live/" + Guid.NewGuid().ToString("N"), out var name);
        return name!;
    }

    private static (Func<Task> callback, Task heard) Probe()
    {
        var heard = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        return (() => { heard.TrySetResult(); return Task.CompletedTask; }, heard.Task);
    }

    [Fact]
    public async Task A_save_on_one_replica_is_heard_by_another()
    {
        var replicaB = await StartReplica();
        var name = UniqueName();
        var (callback, heard) = Probe();
        using var _ = replicaB.Subscribe(name, callback);

        await Store().SaveAsync(name, "from replica A", Ct);

        await heard.WaitAsync(Wait, Ct);
    }

    [Fact]
    public async Task Deleting_a_pad_is_heard_too()
    {
        var replica = await StartReplica();
        var name = UniqueName();
        await Store().SaveAsync(name, "something", Ct);
        var (callback, heard) = Probe();
        using var _ = replica.Subscribe(name, callback);

        await Store().SaveAsync(name, "", Ct);

        await heard.WaitAsync(Wait, Ct);
    }

    [Fact]
    public async Task Saves_of_other_pads_and_disposed_subscriptions_are_not_heard()
    {
        var replica = await StartReplica();
        var watched = UniqueName();
        var other = UniqueName();
        var calls = 0;
        var subscription = replica.Subscribe(watched, () => { Interlocked.Increment(ref calls); return Task.CompletedTask; });
        var (marker, markerHeard) = Probe();
        using var _ = replica.Subscribe(other, marker);

        await Store().SaveAsync(other, "not the watched pad", Ct);
        await markerHeard.WaitAsync(Wait, Ct);
        subscription.Dispose();
        await Store().SaveAsync(watched, "after dispose", Ct);
        await Task.Delay(500, Ct);

        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task Listening_resumes_after_the_database_connection_drops()
    {
        // Like a CloudNativePG failover: the primary goes away and comes back as another pod.
        var replica = await StartReplica();
        var name = UniqueName();

        await using (var admin = new NpgsqlConnection(database.ConnectionString))
        {
            await admin.OpenAsync(Ct);
            await using var kill = new NpgsqlCommand(
                "SELECT pg_terminate_backend(pid) FROM pg_stat_activity " +
                "WHERE application_name = 'n20-pad-changes' AND datname = current_database()", admin);
            await kill.ExecuteNonQueryAsync(Ct);
        }
        await Task.Delay(200, Ct);
        await replica.WhenListening.WaitAsync(Wait, Ct);

        var (callback, heard) = Probe();
        using var _ = replica.Subscribe(name, callback);
        await Store().SaveAsync(name, "after failover", Ct);

        await heard.WaitAsync(Wait, Ct);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var listener in _listeners)
        {
            await listener.StopAsync(CancellationToken.None);
            listener.Dispose();
        }
        GC.SuppressFinalize(this);
    }
}
