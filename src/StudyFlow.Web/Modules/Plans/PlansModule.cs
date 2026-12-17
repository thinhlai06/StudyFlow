using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Modules.Plans;

public static class PlansModule
{
    /// <summary>Dang ky muc menu cua module. Layout chung doc cac NavItem nay.</summary>
    public static IServiceCollection AddPlansModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddSingleton(new NavItem("plans", "Kế hoạch", "flag", "/plan", 30));
    }
}
