using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Tasks;

namespace StudyFlow.Web.Modules.Tasks;

public static class TasksModule
{
    /// <summary>Dang ky muc menu cua module. Layout chung doc cac NavItem nay.</summary>
    public static IServiceCollection AddTasksModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<TaskLists>();
        services.AddScoped<StudyTasks>();
        services.AddScoped<GetTodayTasks>();
        return services.AddSingleton(new NavItem("tasks", "Việc", "check2-square", "/viec", 40));
    }
}
