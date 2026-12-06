using System.Reflection;
using NetArchTest.Rules;

namespace StudyFlow.Architecture.Tests;

/// <summary>
/// Ep luat phu thuoc hexagonal: Domain &lt;- Application &lt;- Infrastructure; Web chi noi Infrastructure o Program.cs.
/// Vi pham thi test do va build/PR bi chan.
/// </summary>
public class ArchitectureTests
{
    private static readonly Assembly Domain = Domain_.Assembly;
    private static readonly Assembly Application = Application_.Assembly;
    private static readonly Assembly Infrastructure = Infrastructure_.Assembly;
    private static readonly Assembly Web = typeof(Program).Assembly;

    private static readonly string[] DomainForbidden =
    [
        "StudyFlow.Application", "StudyFlow.Infrastructure", "StudyFlow.Web",
        "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Npgsql",
        "Microsoft.Extensions.DependencyInjection", "Microsoft.Extensions.Hosting",
    ];

    private static readonly string[] ApplicationForbidden =
    [
        "StudyFlow.Infrastructure", "StudyFlow.Web",
        "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Npgsql",
    ];

    // Web duoc dung ASP.NET Core, nhung chi Program.cs duoc dung Infrastructure va EF Core.
    private static readonly string[] WebForbiddenOutsideProgram =
    [
        "StudyFlow.Infrastructure", "Microsoft.EntityFrameworkCore", "Npgsql",
    ];

    [Fact]
    public void Domain_DoesNotDependOnOtherLayersOrFrameworks()
    {
        var result = Types.InAssembly(Domain).ShouldNot().HaveDependencyOnAny(DomainForbidden).GetResult();

        AssertPasses(result, "Domain khong duoc phu thuoc project khac hay framework");
    }

    [Fact]
    public void Domain_DoesNotReferenceOtherAssembliesOfTheSolution()
    {
        var referenced = Domain.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty);

        Assert.DoesNotContain(referenced, name => name.StartsWith("StudyFlow.", StringComparison.Ordinal));
    }

    [Fact]
    public void Application_DependsOnlyOnDomain()
    {
        var result = Types.InAssembly(Application).ShouldNot().HaveDependencyOnAny(ApplicationForbidden).GetResult();

        AssertPasses(result, "Application chi duoc phu thuoc Domain");
    }

    [Fact]
    public void Infrastructure_DoesNotDependOnWeb()
    {
        var result = Types.InAssembly(Infrastructure).ShouldNot().HaveDependencyOn("StudyFlow.Web").GetResult();

        AssertPasses(result, "Infrastructure khong duoc phu thuoc Web");
    }

    [Fact]
    public void Web_DoesNotUseEfCoreOrInfrastructure_OutsideCompositionRoot()
    {
        var result = Types.InAssembly(Web)
            .That().DoNotHaveName("Program")
            .ShouldNot().HaveDependencyOnAny(WebForbiddenOutsideProgram)
            .GetResult();

        AssertPasses(result, "Chi Program.cs duoc dung Infrastructure/EF Core");
    }

    [Fact]
    public void Modules_DoNotReferenceOtherModules_ExceptThroughPorts()
    {
        var result = Types.InAssemblies([Domain, Application, Infrastructure, Web])
            .Should().MeetCustomRule(new ModuleBoundaryRule())
            .GetResult();

        AssertPasses(result, "Module chi duoc dung module khac qua namespace ...Modules.<Ten>.Ports");
    }

    private static void AssertPasses(TestResult result, string rule)
    {
        var failing = result.FailingTypeNames is null ? string.Empty : string.Join(Environment.NewLine, result.FailingTypeNames);
        Assert.True(result.IsSuccessful, $"{rule}. Kieu vi pham:{Environment.NewLine}{failing}");
    }
}
