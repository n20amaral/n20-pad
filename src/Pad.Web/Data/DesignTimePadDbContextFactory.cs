using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Pad.Web.Data;

/// <summary>Lets `dotnet ef migrations add` build the model without a database.</summary>
public sealed class DesignTimePadDbContextFactory : IDesignTimeDbContextFactory<PadDbContext>
{
    public PadDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PadDbContext>().UseNpgsql("Host=design-time-only").Options);
}
