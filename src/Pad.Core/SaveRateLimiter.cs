using Microsoft.Extensions.Options;

namespace Pad.Core;

public sealed class SaveRateLimiter(IOptions<PadOptions> options, TimeProvider time)
{
    public bool TryAcquire(string client) => throw new NotImplementedException(options.Value.ToString() + time);
}
