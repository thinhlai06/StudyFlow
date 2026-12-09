namespace StudyFlow.Architecture.Tests.Modules.Focus;

public class StudyLogPortTests
{
    [Theory]
    [InlineData("IStudyLogService")]
    [InlineData("StudyLogKind")]
    [InlineData("StudyGroupBy")]
    [InlineData("RecordStudyLogRequest")]
    [InlineData("StudyLogEntry")]
    [InlineData("RecordStudyLogResult")]
    [InlineData("StudyMinutes")]
    [InlineData("StudySummaryResult")]
    public void Ac11_StudyLogContractTypesArePublicFocusPorts(string name)
    {
        var fullName = $"StudyFlow.Application.Modules.Focus.Ports.{name}";
        var type = Application_.Assembly.GetType(fullName);

        Assert.NotNull(type);
        Assert.True(type.IsPublic, $"{fullName} must be public.");
    }
}
