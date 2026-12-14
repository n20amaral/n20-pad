using Microsoft.Extensions.Options;
using Pad.Core;

namespace Pad.Web.Data;

public sealed class PadExpiry(IPadStore store, IOptions<PadOptions> options, TimeProvider time, ILogger<PadExpiry> logger)
    : BackgroundService
{
    private readonly object _unused = (store, options, time, logger);

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => throw new NotImplementedException();
}
