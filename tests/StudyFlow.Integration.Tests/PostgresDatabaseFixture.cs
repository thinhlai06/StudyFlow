using Microsoft.EntityFrameworkCore;
using Npgsql;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Integration.Tests;

/// <summary>
/// Mot database Postgres rieng cho moi lop test, tao bang cach chay migration that (nen cung kiem tra migration).
/// Doc ConnectionStrings__Default (CI dat san; local dung Postgres cua docker compose). Khong luu chuoi ket noi trong repo.
/// </summary>
public sealed class PostgresDatabaseFixture : IAsyncLifetime
{
    private string adminConnectionString = string.Empty;
    private string databaseName = string.Empty;

    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        adminConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? throw new InvalidOperationException(
                "Dat bien moi truong ConnectionStrings__Default tro toi Postgres local (xem docs/runbooks/local-dev.md) de chay integration test.");

        databaseName = $"studyflow_it_{Guid.NewGuid():N}";
        await ExecuteAdminAsync($"CREATE DATABASE \"{databaseName}\"");

        ConnectionString = new NpgsqlConnectionStringBuilder(adminConnectionString) { Database = databaseName }.ConnectionString;

        await using var context = CreateContext(Guid.Empty);
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        await ExecuteAdminAsync($"DROP DATABASE IF EXISTS \"{databaseName}\" WITH (FORCE)");
    }

    public AppDbContext CreateContext(Guid ownerId, DateTime? nowUtc = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options;
        return new AppDbContext(options, new FixedOwner(ownerId), new FixedClock(nowUtc ?? DateTime.UtcNow));
    }

    private async Task ExecuteAdminAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(adminConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class FixedOwner(Guid ownerId) : ICurrentOwner
    {
        public Guid OwnerId => ownerId;
    }

    private sealed class FixedClock(DateTime utcNow) : IClock
    {
        public DateTime UtcNow => DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
    }
}
