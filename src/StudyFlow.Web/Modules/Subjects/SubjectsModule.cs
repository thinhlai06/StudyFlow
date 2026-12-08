using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects;

namespace StudyFlow.Web.Modules.Subjects;

public static class SubjectsModule
{
    /// <summary>Dang ky muc menu cua module (layout chung doc cac NavItem nay) va cac use case cua Subjects.</summary>
    public static IServiceCollection AddSubjectsModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<ListSubjects>();
        services.AddScoped<GetSubject>();
        services.AddScoped<CreateSubject>();
        services.AddScoped<UpdateSubject>();
        services.AddScoped<DeleteSubject>();

        return services.AddSingleton(new NavItem("subjects", "Môn học", "journal-text", "/mon-hoc", 70));
    }
}
