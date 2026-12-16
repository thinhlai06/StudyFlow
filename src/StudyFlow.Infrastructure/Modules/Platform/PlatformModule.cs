using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyFlow.Application.Modules.Platform;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Platform;

public static class PlatformModule
{
    public const string ConnectionStringName = "Default";

    /// <summary>Dang ky IClock, AppDbContext (Npgsql), IUnitOfWork, IOwnerRepository va bo tu migrate khi khoi dong.</summary>
    public static IServiceCollection AddPlatformModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.TryAddSingleton<IClock, SystemClock>();
        services.TryAddScoped<ICurrentOwner, NoCurrentOwner>();

        // Doc chuoi ket noi khi DbContext duoc dung lan dau, de app van khoi dong (va /health chay) khi chua cau hinh DB.
        services.AddDbContext<AppDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString(ConnectionStringName);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Thieu ConnectionStrings:Default. Dat bien moi truong ConnectionStrings__Default (xem docs/runbooks/local-dev.md).");
            }

            options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.GetName().Name));
        });
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IOwnerRepository, OwnerRepository>();
        services.AddScoped<IBackupStore, BackupStore>();
        services.AddHostedService<MigrationHostedService>();

        return services;
    }
}
