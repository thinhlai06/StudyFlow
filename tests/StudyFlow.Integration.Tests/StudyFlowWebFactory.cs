using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Integration.Tests;

/// <summary>
/// Host thu chung cho Integration.Tests. Khong tham so: khong can database (tat migrate, IOwnerResolver gia), dung cho
/// test giao dien va loi. Co chuoi ket noi: dung database that va owner that. Cau hinh dat bang nguon bo nho duoc nap sau
/// cung nen thang bien moi truong ConnectionStrings__Default cua may chay test.
/// </summary>
public class StudyFlowWebFactory : WebApplicationFactory<Program>
{
    public static readonly Guid FakeOwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    static StudyFlowWebFactory()
    {
        // Tranh cham gioi han inotify (128) tren Linux CI khi nhieu host test chay song song voi asp-append-version="true".
        Environment.SetEnvironmentVariable("DOTNET_USE_POLLING_FILE_WATCHER", "1");
    }

    private readonly string? connectionString;
    private readonly bool migrateOnStartup;
    private readonly string? environment;

    public StudyFlowWebFactory()
    {
    }

    internal StudyFlowWebFactory(string connectionString, bool migrateOnStartup = false, string? environment = null)
    {
        this.connectionString = connectionString;
        this.migrateOnStartup = migrateOnStartup;
        this.environment = environment;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        if (environment is not null)
        {
            builder.UseEnvironment(environment);
        }

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            var values = new Dictionary<string, string?>
            {
                ["Database:MigrateOnStartup"] = migrateOnStartup ? "true" : "false",
            };
            if (connectionString is not null)
            {
                values["ConnectionStrings:Default"] = connectionString;
            }

            configuration.AddInMemoryCollection(values);
        });

        if (connectionString is null)
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IOwnerResolver>();
                services.AddScoped<IOwnerResolver, FakeOwnerResolver>();
            });
        }
    }

    private sealed class FakeOwnerResolver : IOwnerResolver
    {
        public Task<OwnerResolution?> ResolveAsync(string? cookieValue, bool allowCreate, CancellationToken cancellationToken) =>
            Task.FromResult<OwnerResolution?>(new OwnerResolution(FakeOwnerId, IsNew: false, ShouldRefreshCookie: false));
    }
}
