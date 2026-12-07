using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace StudyFlow.Infrastructure.Modules;

/// <summary>
/// Tu quet va goi moi extension method co ten <c>AddXxxModule</c> tren <see cref="IServiceCollection"/> trong cac assembly
/// duoc chi dinh. Moi module tu dang ky DI cua minh; Program.cs khong phai sua khi them module.
/// Chu ky hop le: <c>(IServiceCollection)</c> hoac <c>(IServiceCollection, IConfiguration)</c>.
/// </summary>
public static partial class ModuleRegistration
{
    [GeneratedRegex(@"^Add[A-Z][A-Za-z0-9]*Module$")]
    private static partial Regex ModuleMethodName();

    public static IServiceCollection AddStudyFlowModules(
        this IServiceCollection services,
        IConfiguration configuration,
        params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(assemblies);

        var registrations = assemblies
            .Distinct()
            .SelectMany(a => a.GetExportedTypes())
            .Where(t => t is { IsAbstract: true, IsSealed: true, IsGenericType: false }) // static class
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Where(IsModuleRegistration)
            .OrderBy(m => m.DeclaringType!.FullName, StringComparer.Ordinal)
            .ThenBy(m => m.Name, StringComparer.Ordinal);

        foreach (var method in registrations)
        {
            var parameters = method.GetParameters().Length == 1
                ? new object[] { services }
                : [services, configuration];
            method.Invoke(null, parameters);
        }

        return services;
    }

    private static bool IsModuleRegistration(MethodInfo method)
    {
        if (!ModuleMethodName().IsMatch(method.Name) || method.ReturnType != typeof(IServiceCollection))
        {
            return false;
        }

        var parameters = method.GetParameters();
        return parameters.Length switch
        {
            1 => parameters[0].ParameterType == typeof(IServiceCollection),
            2 => parameters[0].ParameterType == typeof(IServiceCollection)
                 && parameters[1].ParameterType == typeof(IConfiguration),
            _ => false,
        };
    }
}
