using Pad.Core;

namespace Pad.Web.Data;

public sealed class EfPadStore(PadDbContext db, TimeProvider time) : IPadStore
{
    public Task<PadContent?> GetAsync(PadName name, CancellationToken ct = default) =>
        throw new NotImplementedException();

    public Task SaveAsync(PadName name, string text, CancellationToken ct = default) =>
        throw new NotImplementedException();
}
