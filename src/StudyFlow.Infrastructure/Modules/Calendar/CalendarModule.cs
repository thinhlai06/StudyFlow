using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Calendar.Ports;

namespace StudyFlow.Infrastructure.Modules.Calendar;

public static class CalendarModule
{
    /// <summary>Dang ky kho doc su kien lich cho module Calendar.</summary>
    public static IServiceCollection AddCalendarModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<ICalendarEventRepository, CalendarEventRepository>();
        return services;
    }
}
