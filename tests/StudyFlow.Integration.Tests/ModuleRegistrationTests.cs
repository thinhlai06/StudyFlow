using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Infrastructure.Modules;

namespace StudyFlow.Integration.Tests;

public class ModuleRegistrationTests
{
    [Fact]
    public void AddStudyFlowModules_CallsEveryAddXxxModuleOnce()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();

        services.AddStudyFlowModules(configuration, typeof(ModuleRegistrationTests).Assembly);

        Assert.NotNull(services.BuildServiceProvider().GetService<FakeAlphaMarker>());
        Assert.NotNull(services.BuildServiceProvider().GetService<FakeBetaMarker>());
        Assert.Single(services, d => d.ServiceType == typeof(FakeAlphaMarker));
    }

    [Fact]
    public void AddStudyFlowModules_IgnoresMethodsThatAreNotModuleRegistrations()
    {
        var services = new ServiceCollection();

        services.AddStudyFlowModules(new ConfigurationBuilder().Build(), typeof(ModuleRegistrationTests).Assembly);

        Assert.DoesNotContain(services, d => d.ServiceType == typeof(NotAModuleMarker));
    }
}

public sealed class FakeAlphaMarker;
public sealed class FakeBetaMarker;
public sealed class NotAModuleMarker;

public static class FakeAlphaRegistration
{
    // Chu ky (IServiceCollection).
    public static IServiceCollection AddFakeAlphaModule(this IServiceCollection services) =>
        services.AddSingleton<FakeAlphaMarker>();
}

public static class FakeBetaRegistration
{
    // Chu ky (IServiceCollection, IConfiguration).
    public static IServiceCollection AddFakeBetaModule(this IServiceCollection services, IConfiguration configuration) =>
        services.AddSingleton<FakeBetaMarker>();

    // Ten khong khop mau AddXxxModule: phai bi bo qua.
    public static IServiceCollection AddNotAModuleThing(this IServiceCollection services) =>
        services.AddSingleton<NotAModuleMarker>();
}
