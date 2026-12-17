using StudyFlow.Domain.Modules.Plans;

namespace StudyFlow.Domain.Tests.Plans;

public sealed class PlanTests
{
    private static readonly DateOnly Start = new(2026, 12, 10);
    private static readonly DateOnly End = new(2026, 12, 20);

    [Fact]
    public void Create_ValidInput_TrimsTextAndNormalizesColorToUppercase()
    {
        var subjectId = Guid.NewGuid();
        var plan = Plan.Create("  Ôn thi Toán  ", "  Làm 4 đề mẫu\nXem lại chương 3  ", Start, End, "#2563eb", subjectId);

        Assert.NotEqual(Guid.Empty, plan.Id);
        Assert.Equal("Ôn thi Toán", plan.Name);
        Assert.Equal("Làm 4 đề mẫu\nXem lại chương 3", plan.Goal);
        Assert.Equal(Start, plan.StartDate);
        Assert.Equal(End, plan.EndDate);
        Assert.Equal("#2563EB", plan.ColorHex);
        Assert.Equal(subjectId, plan.SubjectId);
    }

    [Fact]
    public void Create_WhitespaceGoal_NormalizesToNull_AndSameDayRangeSucceeds()
    {
        var plan = Plan.Create("Ôn nhanh", "   \t  ", Start, Start, "#059669");

        Assert.Null(plan.Goal);
        Assert.Equal(Start, plan.StartDate);
        Assert.Equal(Start, plan.EndDate);
        Assert.Null(plan.SubjectId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Tên\0lỗi")]
    [InlineData("Tên\nlỗi")]
    public void Create_InvalidName_ThrowsArgumentException(string badName)
    {
        Assert.Throws<ArgumentException>(() => Plan.Create(badName, null, Start, End, "#2563EB"));
    }

    [Fact]
    public void Create_NameOver100Chars_ThrowsArgumentException()
    {
        var tooLong = new string('a', Plan.NameMaxLength + 1);
        Assert.Throws<ArgumentException>(() => Plan.Create(tooLong, null, Start, End, "#2563EB"));
    }

    [Fact]
    public void Create_GoalOver500CharsOrWithNul_ThrowsArgumentException()
    {
        var tooLong = new string('g', Plan.GoalMaxLength + 1);
        Assert.Throws<ArgumentException>(() => Plan.Create("Toán", tooLong, Start, End, "#2563EB"));
        Assert.Throws<ArgumentException>(() => Plan.Create("Toán", "Mục tiêu\0lỗi", Start, End, "#2563EB"));
    }

    [Fact]
    public void Create_EndDateBeforeStartDate_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Plan.Create("Toán", null, End, Start, "#2563EB"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("2563EB")]
    [InlineData("#123456")]
    [InlineData("#ZZZZZZ")]
    [InlineData(" #2563EB")]
    public void Create_ColorOutsidePalette_ThrowsArgumentException(string badColor)
    {
        Assert.Throws<ArgumentException>(() => Plan.Create("Toán", null, Start, End, badColor));
    }

    [Fact]
    public void Update_ChangesFieldsWhenValid_AndDoesNotMutateWhenInvalid()
    {
        var plan = Plan.Create("Ban đầu", "Cũ", Start, End, "#2563EB");

        Assert.Throws<ArgumentException>(() => plan.Update("", "Mới", Start, End, "#DC2626", null));
        Assert.Equal("Ban đầu", plan.Name);
        Assert.Equal("Cũ", plan.Goal);

        var newSubject = Guid.NewGuid();
        plan.Update("  Mới  ", "   ", Start.AddDays(1), End.AddDays(2), "#dc2626", newSubject);

        Assert.Equal("Mới", plan.Name);
        Assert.Null(plan.Goal);
        Assert.Equal(Start.AddDays(1), plan.StartDate);
        Assert.Equal(End.AddDays(2), plan.EndDate);
        Assert.Equal("#DC2626", plan.ColorHex);
        Assert.Equal(newSubject, plan.SubjectId);
    }

    [Theory]
    [InlineData(2026, 12, 15, 0, 0, 0, 5, false)]
    [InlineData(2026, 12, 15, 3, 4, 75, 5, false)]
    [InlineData(2026, 12, 20, 2, 4, 50, 0, false)]
    [InlineData(2026, 12, 21, 0, 0, 0, -1, true)]
    [InlineData(2026, 12, 21, 3, 4, 75, -1, true)]
    [InlineData(2026, 12, 21, 4, 4, 100, -1, false)]
    [InlineData(2026, 12, 15, 1, 3, 33, 5, false)]
    [InlineData(2026, 12, 15, 2, 3, 67, 5, false)]
    [InlineData(2026, 12, 15, 1, 2, 50, 5, false)]
    public void ComputeMetrics_CalculatesDaysLeftPercentAndOverduePerSpec(
        int year, int month, int day,
        int done, int total,
        int expectedPercent, int expectedDaysLeft, bool expectedOverdue)
    {
        var plan = Plan.Create("Ôn thi", null, Start, End, "#2563EB");
        var today = new DateOnly(year, month, day);

        var metrics = plan.ComputeMetrics(today, done, total);

        Assert.Equal(done, metrics.Done);
        Assert.Equal(total, metrics.Total);
        Assert.Equal(expectedPercent, metrics.Percent);
        Assert.Equal(expectedDaysLeft, metrics.DaysLeft);
        Assert.Equal(expectedOverdue, metrics.Overdue);
    }
}
