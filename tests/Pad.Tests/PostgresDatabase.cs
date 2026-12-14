using Microsoft.EntityFrameworkCore;
using Npgsql;
using Pad.Web.Data;

namespace Pad.Tests;

/// <summary>
/// A fresh, migrated database per test class on the Postgres server named by the
/// PAD_TEST_POSTGRES connection string (CI runs Postgres as a service container).
/// </summary>
public sealed class PostgresDatabase : IAsyncLifetime
{
    private readonly string _server = Environment.GetEnvironmentVariable("PAD_TEST_POSTGRES")
        ?? throw new InvalidOperationException(
            "Set PAD_TEST_POSTGRES to a Postgres connection string, e.g. " +
            "\"Host=localhost;Username=postgres;Password=postgres\".");

    private readonly string _name = "pad_test_" + Guid.NewGuid().ToString("N");

    public string ConnectionString =>
        new NpgsqlConnectionStringBuilder(_server) { Database = _name }.ConnectionString;

    public PadDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<PadDbContext>().UseNpgsql(ConnectionString).Options);

    public IDbContextFactory<PadDbContext> Contexts => new ContextFactory(this);

    private sealed class ContextFactory(PostgresDatabase database) : IDbContextFactory<PadDbContext>
    {
        public PadDbContext CreateDbContext() => database.CreateContext();
    }

    public async ValueTask InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public async ValueTask DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        await using var conn = new NpgsqlConnection(_server);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_name}\" WITH (FORCE)", conn);
        await cmd.ExecuteNonQueryAsync();
    }
}
