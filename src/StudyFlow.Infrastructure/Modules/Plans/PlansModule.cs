using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Plans.Ports;

namespace StudyFlow.Infrastructure.Modules.Plans;

public static class PlansModule
{
    public static IServiceCollection AddPlansModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<PlanRepository>();
        services.AddScoped<IPlanRepository>(sp => sp.GetRequiredService<PlanRepository>());
        services.AddScoped<IPlanLookup>(sp => sp.GetRequiredService<PlanRepository>());
        return services;
    }
}
