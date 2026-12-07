using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Modules.Calendar;

public static class CalendarModule
{
    /// <summary>Dang ky muc menu cua module. Layout chung doc cac NavItem nay.</summary>
    public static IServiceCollection AddCalendarModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddSingleton(new NavItem("calendar", "Lịch", "calendar3", "/lich", 20));
    }
}
