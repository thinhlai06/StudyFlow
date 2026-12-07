using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Infrastructure.Modules.Platform;

namespace StudyFlow.Infrastructure.Persistence;

/// <summary>
/// Chi cho "dotnet ef". Lenh them migration khong ket noi DB nen chuoi mac dinh khong co mat khau la du;
/// lenh "database update" doc ConnectionStrings__Default tu moi truong.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Host=localhost;Database=studyflow_design";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.GetName().Name))
            .Options;

        return new AppDbContext(options, new NoCurrentOwner(), new SystemClock());
    }
}
