using Microsoft.EntityFrameworkCore;
using Pad.Core;

namespace Pad.Web.Data;

public sealed class EfPadStore(PadDbContext db, TimeProvider time) : IPadStore
{
    public async Task<PadContent?> GetAsync(PadName name, CancellationToken ct = default)
    {
        var row = await db.Pads.AsNoTracking().SingleOrDefaultAsync(p => p.Name == name.Value, ct);
        return row is null ? null : new PadContent(row.Text, row.UpdatedAt);
    }

    public async Task SaveAsync(PadName name, string text, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(text))
        {
            await db.Pads.Where(p => p.Name == name.Value).ExecuteDeleteAsync(ct);
            return;
        }

        // One atomic upsert: two replicas creating the same pad at once cannot collide.
        var now = time.GetUtcNow();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO pads (name, text, updated_at) VALUES ({name.Value}, {text}, {now})
            ON CONFLICT (name) DO UPDATE SET text = EXCLUDED.text, updated_at = EXCLUDED.updated_at
            """, ct);
    }
}
