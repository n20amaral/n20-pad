using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Pad.Core;

namespace Pad.Web.Data;

public sealed class PadDbContext(DbContextOptions<PadDbContext> options)
    : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<PadRow> Pads => Set<PadRow>();

    /// <summary>ASP.NET Data Protection keys, shared by all replicas.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<PadRow>(pad =>
        {
            pad.ToTable("pads");
            pad.HasKey(p => p.Name);
            pad.Property(p => p.Name).HasColumnName("name").HasMaxLength(PadName.MaxLength);
            pad.Property(p => p.Text).HasColumnName("text");
            pad.Property(p => p.UpdatedAt).HasColumnName("updated_at");
            pad.HasIndex(p => p.UpdatedAt); // expiry deletes by age
        });

        model.Entity<DataProtectionKey>(key =>
        {
            key.ToTable("data_protection_keys");
            key.Property(k => k.Id).HasColumnName("id");
            key.Property(k => k.FriendlyName).HasColumnName("friendly_name");
            key.Property(k => k.Xml).HasColumnName("xml");
        });
    }
}

public sealed class PadRow
{
    public required string Name { get; set; }
    public required string Text { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
