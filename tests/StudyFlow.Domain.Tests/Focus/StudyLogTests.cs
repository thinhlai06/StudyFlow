using StudyFlow.Domain.Modules.Focus;

namespace StudyFlow.Domain.Tests.Focus;

public sealed class StudyLogTests
{
    private static readonly DateTime EndedAt = new(2026, 1, 4, 16, 59, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(0)]
    [InlineData(241)]
    public void Ac03_RejectsMinutesOutsideAllowedRange(short minutes)
    {
        Assert.ThrowsAny<ArgumentException>(() => new StudyLog(StudyLogType.Focus, minutes, EndedAt, "valid-key"));
    }

    [Theory]
    [InlineData(7)]
    [InlineData(101)]
    public void Ac03_RejectsSessionKeysOutsideAllowedLength(int length)
    {
        var key = new string('a', length);
        Assert.ThrowsAny<ArgumentException>(() => new StudyLog(StudyLogType.Focus, 25, EndedAt, key));
    }

    [Theory]
    [InlineData(1, 8)]
    [InlineData(240, 100)]
    public void Ac03_AcceptsInclusiveLimits(short minutes, int keyLength)
    {
        var key = new string('a', keyLength);
        var log = new StudyLog(StudyLogType.Focus, minutes, EndedAt, key);
        Assert.Equal(minutes, log.Minutes);
        Assert.Equal(key, log.SessionKey);
    }
}
