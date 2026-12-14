using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Focus;

namespace StudyFlow.Web.Modules.Focus;

public static class StreakModule
{
    public static IServiceCollection AddStreakModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddScoped<GetStreak>();
    }
}
