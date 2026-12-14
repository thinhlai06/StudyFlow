using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Today;

namespace StudyFlow.Web.Modules.Today;

public static class TodayModule
{
    /// <summary>Dang ky muc menu va use case cua module Today.</summary>
    public static IServiceCollection AddTodayModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<GetTodayPage>();
        return services.AddSingleton(new NavItem("today", "Hôm nay", "house", "/", 10));
    }
}
