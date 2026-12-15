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
        var deleted = await db.Pads.Where(p => p.UpdatedAt < cutoff).ExecuteDeleteAsync(ct);
        // Forget opens of pads that no longer exist, unless opened after the cutoff (being written now).
        await db.PadOpens
            .Where(o => o.OpenedAt < cutoff && !db.Pads.Any(p => p.Name == o.Name))
            .ExecuteDeleteAsync(ct);
        return deleted;
    }

    public async Task MarkOpenedAsync(PadName name, CancellationToken ct = default)
    {
        await using var db = await contexts.CreateDbContextAsync(ct);
        var now = time.GetUtcNow();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO pad_opens (name, opened_at) VALUES ({name.Value}, {now})
            ON CONFLICT (name) DO UPDATE SET opened_at = EXCLUDED.opened_at
            """, ct);
    }

    /// <summary>Longest first line shown; longer ones end in an ellipsis.</summary>
    public const int FirstLineLength = 80;

    public async Task<IReadOnlyList<RecentPad>> RecentlyOpenedAsync(int count, CancellationToken ct = default)
    {
        await using var db = await contexts.CreateDbContextAsync(ct);
        // Only the start of each text leaves the database; pads can be up to a megabyte.
        var rows = await db.PadOpens
            .OrderByDescending(o => o.OpenedAt)
            .Join(db.Pads, o => o.Name, p => p.Name,
                (o, p) => new { o.Name, o.OpenedAt, Start = p.Text.Substring(0, 4 * FirstLineLength) })
            .Take(count)
            .AsNoTracking()
            .ToListAsync(ct);
        return rows.Select(r => new RecentPad(r.Name, FirstLine(r.Start), r.OpenedAt)).ToList();
    }

    private static string FirstLine(string text)
    {
        var line = text.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0) ?? "";
        return line.Length <= FirstLineLength ? line : line[..(FirstLineLength - 1)] + "…";
    }
}
