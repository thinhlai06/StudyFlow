using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Integration.Tests;

/// <summary>US-02 AC 9: tu migrate khi khoi dong; hai ban chay cung luc khong loi; migrate loi thi dung va log khong co chuoi ket noi.</summary>
public sealed class MigrationOnStartupTests
{
    private static int MigrationCount(string connectionString)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options;
        using var context = new AppDbContext(options, new NoOwner(), new NowClock());
        return context.Database.GetMigrations().Count();
    }

    [Fact]
    public async Task EmptyDatabase_IsMigratedWhenTheAppStarts()
    {
        await using var database = await EmptyPostgresDatabase.CreateAsync();
        using var factory = new StudyFlowWebFactory(database.ConnectionString, migrateOnStartup: true);

        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health");

        Assert.True(response.IsSuccessStatusCode);
        Assert.True(await database.TableExistsAsync("Owners"));
        Assert.True(await database.TableExistsAsync("Subjects"));
        Assert.Equal(MigrationCount(database.ConnectionString), await database.CountAsync("__EFMigrationsHistory"));
    }

    [Fact]
    public async Task TwoHostsStartingAtTheSameTime_BothComeUpAndMigrateOnce()
    {
        await using var database = await EmptyPostgresDatabase.CreateAsync();
        using var first = new StudyFlowWebFactory(database.ConnectionString, migrateOnStartup: true);
        using var second = new StudyFlowWebFactory(database.ConnectionString, migrateOnStartup: true);

        var clients = await Task.WhenAll(
            Task.Run(() => first.CreateClient()),
            Task.Run(() => second.CreateClient()));

        foreach (var client in clients)
        {
            using (client)
            {
                using var response = await client.GetAsync("/health");
                Assert.True(response.IsSuccessStatusCode);
            }
        }

        Assert.Equal(MigrationCount(database.ConnectionString), await database.CountAsync("__EFMigrationsHistory"));
        Assert.True(await database.TableExistsAsync("Owners"));
    }

    [Fact]
    public async Task MigrationDisabled_DoesNotCreateAnyTable()
    {
        await using var database = await EmptyPostgresDatabase.CreateAsync();
        using var factory = new StudyFlowWebFactory(database.ConnectionString, migrateOnStartup: false);

        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health");

        Assert.True(response.IsSuccessStatusCode);
        Assert.False(await database.TableExistsAsync("Owners"));
    }

    [Fact]
    public async Task MigrationFailure_StopsTheHost_AndLogsNoConnectionString()
    {
        const string secret = "sentinel-pw-7f3a91";
        var logs = new CapturingLoggerProvider();
        using var baseFactory = new StudyFlowWebFactory(
            $"Host=127.0.0.1;Port=1;Database=studyflow_missing;Username=postgres;Password={secret};Timeout=2;Command Timeout=2",
            migrateOnStartup: true);
        using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureLogging(logging => logging.AddProvider(logs)));

        var ex = await Record.ExceptionAsync(() => Task.Run(() => factory.CreateClient()));

        Assert.NotNull(ex);
        Assert.DoesNotContain(secret, ex.ToString(), StringComparison.Ordinal);
        Assert.NotEmpty(logs.Lines);
        Assert.DoesNotContain(logs.Lines, line => line.Contains(secret, StringComparison.Ordinal));
        Assert.Contains(logs.Lines, line => line.Contains("migrat", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task MissingConnectionString_StopsTheHostWhenMigrationIsEnabled()
    {
        using var factory = new StudyFlowWebFactory(connectionString: string.Empty, migrateOnStartup: true);

        var ex = await Record.ExceptionAsync(() => Task.Run(() => factory.CreateClient()));

        Assert.NotNull(ex);
        Assert.Contains("ConnectionStrings", ex.ToString(), StringComparison.Ordinal);
    }

    private sealed class NoOwner : ICurrentOwner
    {
        public Guid OwnerId => Guid.Empty;
    }

    private sealed class NowClock : IClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }
}
