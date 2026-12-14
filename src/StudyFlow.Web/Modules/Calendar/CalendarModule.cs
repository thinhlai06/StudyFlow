using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Calendar;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Modules.Calendar;

public static class CalendarModule
{
    /// <summary>Dang ky muc menu cua module va cac use case cua Calendar.</summary>
    public static IServiceCollection AddCalendarModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<ListCalendarOccurrences>();
        services.AddScoped<GetTodayEvents>();
        services.AddScoped<GetEvent>();
        services.AddScoped<CreateEvent>();
        services.AddScoped<UpdateEvent>();
        services.AddScoped<DeleteEvent>();

        return services.AddSingleton(new NavItem("calendar", "Lịch", "calendar3", "/lich", 20));
    }
}
