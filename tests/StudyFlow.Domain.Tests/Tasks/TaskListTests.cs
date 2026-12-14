using StudyFlow.Domain.Modules.Tasks;

namespace StudyFlow.Domain.Tests.Tasks;

public sealed class TaskListTests
{
    [Fact]
    public void Ac04_NormalizesNameAndUppercasesHexColor()
    {
        var list = new TaskList("  Ca\u0301c \t việc  ", "#abcdef");

        Assert.Equal("Các việc", list.Name);
        Assert.Equal("#ABCDEF", list.ColorHex);
    }

    [Theory]
    [InlineData(" ", "#2563EB")]
    [InlineData("Tên", "#xyz123")]
    public void Ac04_RejectsInvalidDomainValues(string name, string color) =>
        Assert.Throws<ArgumentException>(() => new TaskList(name, color));
}
