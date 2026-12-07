using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Modules.Focus;

public static class FocusModule
{
    /// <summary>Dang ky muc menu cua module. Layout chung doc cac NavItem nay.</summary>
    public static IServiceCollection AddFocusModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddSingleton(new NavItem("focus", "Tập trung", "stopwatch", "/tap-trung", 60));
    }
}
