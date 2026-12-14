using Microsoft.EntityFrameworkCore;
using Pad.Core;

namespace Pad.Web.Data;

public sealed class PadDbContext(DbContextOptions<PadDbContext> options) : DbContext(options)
{
    public DbSet<PadRow> Pads => Set<PadRow>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<PadRow>(pad =>
        {
            pad.ToTable("pads");
            pad.HasKey(p => p.Name);
            pad.Property(p => p.Name).HasColumnName("name").HasMaxLength(PadName.MaxLength);
            pad.Property(p => p.Text).HasColumnName("text");
            pad.Property(p => p.UpdatedAt).HasColumnName("updated_at");
        });
    }
}

public sealed class PadRow
{
    public required string Name { get; set; }
    public required string Text { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
