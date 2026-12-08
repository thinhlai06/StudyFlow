using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Platform;

/// <summary>
/// Tu migrate khi khoi dong (US-02 AC 9), bat bang Database:MigrateOnStartup (mac dinh true). Chay truoc khi may chu nhan request.
/// Hai ban cung luc dua vao khoa migration cua EF Core. Loi (ke ca thieu chuoi ket noi) thi nem ra de tien trinh dung;
/// log chi ghi ngoai le (Npgsql khong dua mat khau vao thong bao), khong bao gio ghi chuoi ket noi.
/// </summary>
internal sealed partial class MigrationHostedService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<MigrationHostedService> logger) : IHostedService
{
    public const string SettingName = "Database:MigrateOnStartup";

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // Doc cau hinh luc chay (khong luc dang ky) de test va moi truong ghi de duoc.
        if (bool.TryParse(configuration[SettingName], out var enabled) && !enabled)
        {
            LogSkipped(logger);
            return;
        }

        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync(cancellationToken);
            LogApplied(logger);
        }
        catch (Exception ex)
        {
            LogFailed(logger, ex);
            throw;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Information, Message = "Database migration skipped (Database:MigrateOnStartup=false).")]
    private static partial void LogSkipped(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Database migration applied.")]
    private static partial void LogApplied(ILogger logger);

    [LoggerMessage(Level = LogLevel.Critical, Message = "Database migration failed, the application will stop.")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
