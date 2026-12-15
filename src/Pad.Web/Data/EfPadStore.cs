using Microsoft.EntityFrameworkCore;
using Pad.Core;

namespace Pad.Web.Data;

/// <summary>
/// Pads in Postgres. A new DbContext per call: a Blazor Server circuit lives for minutes or hours,
/// and a DbContext must not be shared that long or used by two calls at once.
/// </summary>
public sealed class EfPadStore(IDbContextFactory<PadDbContext> contexts, TimeProvider time) : IPadStore
{
    public async Task<PadContent?> GetAsync(PadName name, CancellationToken ct = default)
    {
        await using var db = await contexts.CreateDbContextAsync(ct);
        var row = await db.Pads.AsNoTracking().SingleOrDefaultAsync(p => p.Name == name.Value, ct);
        return row is null ? null : new PadContent(row.Text, row.UpdatedAt);
    }

    public async Task SaveAsync(PadName name, string text, CancellationToken ct = default)
    {
        await using var db = await contexts.CreateDbContextAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        if (string.IsNullOrEmpty(text))
        {
            await db.Pads.Where(p => p.Name == name.Value).ExecuteDeleteAsync(ct);
        }
        else
        {
            // One atomic upsert: two replicas creating the same pad at once cannot collide.
            var now = time.GetUtcNow();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO pads (name, text, updated_at) VALUES ({name.Value}, {text}, {now})
                ON CONFLICT (name) DO UPDATE SET text = EXCLUDED.text, updated_at = EXCLUDED.updated_at
                """, ct);
        }

        // Tell every replica (PostgresPadChanges). NOTIFY is delivered only when the
        // transaction commits, so listeners never see a change that was rolled back.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_notify({PostgresPadChanges.Channel}, {name.Value})", ct);
        await transaction.CommitAsync(ct);
    }

    public async Task<int> DeleteNotSavedSinceAsync(DateTimeOffset cutoff, CancellationToken ct = default)
    {
        await using var db = await contexts.CreateDbContextAsync(ct);
        return await db.Pads.Where(p => p.UpdatedAt < cutoff).ExecuteDeleteAsync(ct);
    }

    public Task MarkOpenedAsync(PadName name, CancellationToken ct = default) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<RecentPad>> RecentlyOpenedAsync(int count, CancellationToken ct = default) =>
        throw new NotImplementedException();
}
