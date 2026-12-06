using Mono.Cecil;
using StudyFlow.Application.Modules.FixtureAlpha;
using StudyFlow.Application.Modules.FixtureBeta;
using StudyFlow.Application.Modules.FixtureBeta.Ports;

namespace StudyFlow.Architecture.Tests;

/// <summary>
/// Chung minh luat ranh gioi module KHONG rong: hien chua co module that nen luat tren code that
/// chua co gi de bat. Cac kieu mau (fixture) duoi day duoc tao de co vi pham co y, kiem tra luat bat dung.
/// </summary>
public class ModuleBoundaryRuleTests
{
    [Fact]
    public void ReferencingAnotherModulesInternalType_IsAViolation()
    {
        var violations = ModuleBoundaryRule.FindViolations(Load(typeof(ReachesIntoBetaInternals)));

        var violation = Assert.Single(violations);
        Assert.Contains("BetaInternal", violation, StringComparison.Ordinal);
    }

    [Fact]
    public void ReferencingAnotherModulesPublicPort_IsAllowed()
    {
        Assert.Empty(ModuleBoundaryRule.FindViolations(Load(typeof(UsesBetaPort))));
    }

    [Fact]
    public void ReferencingTypeInsideSameModule_IsAllowed()
    {
        Assert.Empty(ModuleBoundaryRule.FindViolations(Load(typeof(UsesOwnHelper))));
    }

    [Fact]
    public void ViolationHiddenInsideLambdaOrGenericArgument_IsStillFound()
    {
        Assert.NotEmpty(ModuleBoundaryRule.FindViolations(Load(typeof(HidesViolationInGenericAndLambda))));
    }

    private static TypeDefinition Load(Type type)
    {
        var assembly = AssemblyDefinition.ReadAssembly(type.Assembly.Location);
        return assembly.MainModule.GetType(type.FullName!.Replace('+', '/'));
    }
}
