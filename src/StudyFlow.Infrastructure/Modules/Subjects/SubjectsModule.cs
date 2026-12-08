using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Subjects;
using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Infrastructure.Modules.Subjects;

public static class SubjectsModule
{
    /// <summary>Dang ky kho luu mon (rieng cua module) va ISubjectLookup (port cong khai cho module khac).</summary>
    public static IServiceCollection AddSubjectsModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<ISubjectRepository, SubjectRepository>();
        services.AddScoped<ISubjectLookup, SubjectLookup>();
        return services;
    }
}
