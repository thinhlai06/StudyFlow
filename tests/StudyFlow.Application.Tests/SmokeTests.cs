namespace StudyFlow.Application.Tests;

public class SmokeTests
{
    [Fact]
    public void ApplicationAssembly_IsReferenced()
    {
        Assert.Equal("StudyFlow.Application", AssemblyReference.Assembly.GetName().Name);
    }
}
