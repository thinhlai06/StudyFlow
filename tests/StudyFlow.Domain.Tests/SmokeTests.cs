namespace StudyFlow.Domain.Tests;

public class SmokeTests
{
    [Fact]
    public void DomainAssembly_IsReferenced()
    {
        Assert.Equal("StudyFlow.Domain", AssemblyReference.Assembly.GetName().Name);
    }
}
