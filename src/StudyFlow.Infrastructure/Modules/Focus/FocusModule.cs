using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Focus;
using StudyFlow.Application.Modules.Focus.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Infrastructure.Modules.Focus;

public static class FocusModule
{
    public static IServiceCollection AddFocusModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<IStudyLogRepository, StudyLogRepository>();
        services.AddScoped<IStudyLogService, StudyLogService>();
        services.AddScoped<ISubjectUsageSource, FocusSubjectUsageSource>();
        return services;
    }
}
