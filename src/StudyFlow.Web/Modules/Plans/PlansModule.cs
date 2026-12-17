using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Plans;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Modules.Plans;

public static class PlansModule
{
    /// <summary>Dang ky use case va muc menu cua module Plans.</summary>
    public static IServiceCollection AddPlansModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<ListPlans>();
        services.AddScoped<GetPlan>();
        services.AddScoped<CreatePlan>();
        services.AddScoped<UpdatePlan>();
        services.AddScoped<DeletePlan>();
        return services.AddSingleton(new NavItem("plans", "Kế hoạch", "flag", "/plan", 30));
    }
}
