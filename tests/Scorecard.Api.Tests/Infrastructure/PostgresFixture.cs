using Microsoft.EntityFrameworkCore;
using Npgsql;
using Scorecard.Api.Persistence;
using Scorecard.Api.Tenancy;
using Testcontainers.PostgreSql;

namespace Scorecard.Api.Tests.Infrastructure;

/// <summary>
/// A fresh PostgreSQL 18 container per test run, migrations applied, stopped at the end (docs/testing.md,
/// Resource hygiene 5); Ryuk removes it after a crash. Only Category=Integration classes join this collection,
/// so the fast profile never starts Docker.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine").Build();

    /// <summary>The migrated application database.</summary>
    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync().ConfigureAwait(false);
        await using var context = new ScorecardDbContext(Options<ScorecardDbContext>(ConnectionString), new TenantContext());
        await context.Database.MigrateAsync().ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        await _container.StopAsync().ConfigureAwait(false);
        await _container.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>Connection string for a new, empty database in the same container (one per test class).</summary>
    public string NewDatabase(string prefix)
    {
        var builder = new NpgsqlConnectionStringBuilder(ConnectionString)
        {
            Database = $"{prefix}_{Guid.CreateVersion7():N}",
        };
        return builder.ConnectionString;
    }

    public static DbContextOptions<TContext> Options<TContext>(string connectionString)
        where TContext : DbContext =>
        new DbContextOptionsBuilder<TContext>()
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .Options;
}

/// <summary>The collection integration test classes join to share one container per run.</summary>
[CollectionDefinition(Name)]
public sealed class PostgresGroup : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres";
}
