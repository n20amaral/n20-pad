using Microsoft.Extensions.Hosting;
using Pad.Core;

namespace Pad.Web.Data;

public sealed class PostgresPadChanges(string connectionString, ILogger<PostgresPadChanges> logger)
    : BackgroundService, IPadChanges
{
    private readonly string _connectionString = connectionString;
    private readonly ILogger _logger = logger;

    /// <summary>Completes once LISTEN is active (again, after a reconnect).</summary>
    public Task WhenListening => throw new NotImplementedException();

    public IDisposable Subscribe(PadName name, Func<Task> onChanged) => throw new NotImplementedException();

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => throw new NotImplementedException();
}
