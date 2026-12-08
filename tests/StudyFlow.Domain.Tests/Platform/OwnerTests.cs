using StudyFlow.Domain.Modules.Platform;

namespace StudyFlow.Domain.Tests.Platform;

/// <summary>US-02 AC 11: cai dat dung khoang gia tri; ten toi da 50 ky tu; mui gio IANA hop le.</summary>
public class OwnerTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 3, 0, 0, DateTimeKind.Utc);

    private static Owner NewOwner() => new(Guid.NewGuid(), Now);

    [Fact]
    public void NewOwner_HasDocumentedDefaults()
    {
        var owner = NewOwner();

        Assert.Equal("Asia/Ho_Chi_Minh", owner.TimeZone);
        Assert.Equal(60, owner.DailyGoalMin);
        Assert.Equal(10, owner.StreakThresholdMin);
        Assert.Null(owner.DisplayName);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(60)]
    [InlineData(720)]
    public void ChangeDailyGoal_AcceptsValuesInRange(int minutes)
    {
        var owner = NewOwner();

        owner.ChangeDailyGoal(minutes);

        Assert.Equal(minutes, owner.DailyGoalMin);
    }

    [Theory]
    [InlineData(9)]
    [InlineData(721)]
    [InlineData(0)]
    [InlineData(-1)]
    public void ChangeDailyGoal_RejectsValuesOutOfRange(int minutes)
    {
        var owner = NewOwner();

        Assert.Throws<ArgumentOutOfRangeException>(() => owner.ChangeDailyGoal(minutes));
        Assert.Equal(60, owner.DailyGoalMin);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(120)]
    public void ChangeStreakThreshold_AcceptsValuesInRange(int minutes)
    {
        var owner = NewOwner();

        owner.ChangeStreakThreshold(minutes);

        Assert.Equal(minutes, owner.StreakThresholdMin);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(121)]
    [InlineData(-5)]
    public void ChangeStreakThreshold_RejectsValuesOutOfRange(int minutes)
    {
        var owner = NewOwner();

        Assert.Throws<ArgumentOutOfRangeException>(() => owner.ChangeStreakThreshold(minutes));
        Assert.Equal(10, owner.StreakThresholdMin);
    }

    [Fact]
    public void ChangeDisplayName_TrimsAndAcceptsFiftyCharacters()
    {
        var owner = NewOwner();
        var fifty = new string('a', 50);

        owner.ChangeDisplayName($"  {fifty}  ");

        Assert.Equal(fifty, owner.DisplayName);
    }

    [Fact]
    public void ChangeDisplayName_RejectsFiftyOneCharacters()
    {
        var owner = NewOwner();

        Assert.Throws<ArgumentException>(() => owner.ChangeDisplayName(new string('a', 51)));
        Assert.Null(owner.DisplayName);
    }

    [Theory]
    [InlineData("a\0b")]
    [InlineData("a\nb")]
    [InlineData("a\tb")]
    public void ChangeDisplayName_RejectsControlCharacters(string value)
    {
        var owner = NewOwner();

        Assert.Throws<ArgumentException>(() => owner.ChangeDisplayName(value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ChangeDisplayName_BlankClearsTheName(string? value)
    {
        var owner = NewOwner();
        owner.ChangeDisplayName("Lan");

        owner.ChangeDisplayName(value);

        Assert.Null(owner.DisplayName);
    }

    [Fact]
    public void ChangeDisplayName_KeepsVietnameseText()
    {
        var owner = NewOwner();

        owner.ChangeDisplayName("Nguyễn Văn Ánh");

        Assert.Equal("Nguyễn Văn Ánh", owner.DisplayName);
    }

    [Theory]
    [InlineData("Asia/Tokyo")]
    [InlineData("Asia/Ho_Chi_Minh")]
    [InlineData("UTC")]
    public void ChangeTimeZone_AcceptsIanaNames(string timeZone)
    {
        var owner = NewOwner();

        owner.ChangeTimeZone(timeZone);

        Assert.Equal(timeZone, owner.TimeZone);
    }

    [Theory]
    [InlineData("Not/AZone")]
    [InlineData("")]
    [InlineData("   ")]
    public void ChangeTimeZone_RejectsUnknownNames(string timeZone)
    {
        var owner = NewOwner();

        Assert.Throws<ArgumentException>(() => owner.ChangeTimeZone(timeZone));
        Assert.Equal("Asia/Ho_Chi_Minh", owner.TimeZone);
    }

    [Fact]
    public void ChangeTimeZone_RejectsNamesLongerThan64Characters()
    {
        var owner = NewOwner();

        Assert.Throws<ArgumentException>(() => owner.ChangeTimeZone(new string('a', 65)));
    }

    [Fact]
    public void MarkSeen_MovesLastSeenAtForward()
    {
        var owner = NewOwner();
        var later = Now.AddHours(2);

        owner.MarkSeen(later);

        Assert.Equal(later, owner.LastSeenAt);
        Assert.Equal(Now, owner.CreatedAt);
    }
}
