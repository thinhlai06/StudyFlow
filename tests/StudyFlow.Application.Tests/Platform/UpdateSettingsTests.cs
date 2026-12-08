using StudyFlow.Application.Modules.Platform;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Platform;

namespace StudyFlow.Application.Tests.Platform;

/// <summary>US-02 AC 11: GET va PATCH cai dat; chi truong co mat moi doi; loi theo tung truong camelCase.</summary>
public class UpdateSettingsTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 3, 0, 0, DateTimeKind.Utc);

    private readonly FakeOwnerRepository owners = new();
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly Owner owner = new(Guid.NewGuid(), Now);

    public UpdateSettingsTests() => owners.Add(owner);

    private UpdateSettings Update() => new(new FakeCurrentOwner(owner.Id), owners, unitOfWork);

    private GetSettings Get() => new(new FakeCurrentOwner(owner.Id), owners);

    [Fact]
    public async Task Get_ReturnsDefaults()
    {
        var dto = await Get().HandleAsync(CancellationToken.None);

        Assert.Null(dto.DisplayName);
        Assert.Equal("Asia/Ho_Chi_Minh", dto.TimeZone);
        Assert.Equal(60, dto.DailyGoalMin);
        Assert.Equal(10, dto.StreakThresholdMin);
    }

    [Fact]
    public async Task Get_WhenOwnerMissing_ThrowsNotFound()
    {
        var sut = new GetSettings(new FakeCurrentOwner(Guid.NewGuid()), owners);

        await Assert.ThrowsAsync<NotFoundException>(() => sut.HandleAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Update_ChangesOnlyFieldsThatArePresent()
    {
        var request = new UpdateOwnerSettingsRequest(DisplayName: FieldValue.Of<string?>("Lan"), DailyGoalMin: FieldValue.Of(90));

        var dto = await Update().HandleAsync(request, CancellationToken.None);

        Assert.Equal("Lan", dto.DisplayName);
        Assert.Equal(90, dto.DailyGoalMin);
        Assert.Equal("Asia/Ho_Chi_Minh", dto.TimeZone);
        Assert.Equal(10, dto.StreakThresholdMin);
        Assert.Equal(1, unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Update_BlankDisplayNameClearsTheName(string? value)
    {
        owner.ChangeDisplayName("Lan");

        var dto = await Update().HandleAsync(
            new UpdateOwnerSettingsRequest(DisplayName: FieldValue.Of<string?>(value)), CancellationToken.None);

        Assert.Null(dto.DisplayName);
        Assert.Null(owner.DisplayName);
    }

    [Fact]
    public async Task Update_TrimsDisplayName()
    {
        var dto = await Update().HandleAsync(
            new UpdateOwnerSettingsRequest(DisplayName: FieldValue.Of<string?>("  Lan  ")), CancellationToken.None);

        Assert.Equal("Lan", dto.DisplayName);
    }

    [Fact]
    public async Task Update_SavesValidTimeZone()
    {
        var dto = await Update().HandleAsync(
            new UpdateOwnerSettingsRequest(TimeZone: FieldValue.Of<string?>("Asia/Tokyo")), CancellationToken.None);

        Assert.Equal("Asia/Tokyo", dto.TimeZone);
    }

    [Fact]
    public async Task Update_InvalidTimeZone_ThrowsValidationErrorOnTimeZone_AndKeepsDefault()
    {
        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() => Update().HandleAsync(
            new UpdateOwnerSettingsRequest(TimeZone: FieldValue.Of<string?>("Not/AZone")), CancellationToken.None));

        Assert.Contains("timeZone", ex.Errors.Keys);
        Assert.Equal("Asia/Ho_Chi_Minh", owner.TimeZone);
        Assert.Equal(0, unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Update_NullTimeZone_ThrowsValidationError()
    {
        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() => Update().HandleAsync(
            new UpdateOwnerSettingsRequest(TimeZone: FieldValue.Of<string?>(null)), CancellationToken.None));

        Assert.Contains("timeZone", ex.Errors.Keys);
    }

    [Fact]
    public async Task Update_CollectsErrorsOfEveryInvalidField_AndChangesNothing()
    {
        var request = new UpdateOwnerSettingsRequest(
            DisplayName: FieldValue.Of<string?>("Lan"),
            DailyGoalMin: FieldValue.Of(9),
            StreakThresholdMin: FieldValue.Of(121));

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() => Update().HandleAsync(request, CancellationToken.None));

        Assert.Equal(["dailyGoalMin", "streakThresholdMin"], ex.Errors.Keys.Order().ToArray());
        Assert.Null(owner.DisplayName);
        Assert.Equal(60, owner.DailyGoalMin);
        Assert.Equal(0, unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Update_TooLongDisplayName_ThrowsValidationErrorOnDisplayName()
    {
        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() => Update().HandleAsync(
            new UpdateOwnerSettingsRequest(DisplayName: FieldValue.Of<string?>(new string('a', 51))), CancellationToken.None));

        Assert.Contains("displayName", ex.Errors.Keys);
    }

    [Fact]
    public async Task Update_WithNoFields_ThrowsValidationError()
    {
        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            Update().HandleAsync(new UpdateOwnerSettingsRequest(), CancellationToken.None));

        Assert.Contains(string.Empty, ex.Errors.Keys);
        Assert.Equal(0, unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Update_WhenOwnerMissing_ThrowsNotFound()
    {
        var sut = new UpdateSettings(new FakeCurrentOwner(Guid.NewGuid()), owners, unitOfWork);

        await Assert.ThrowsAsync<NotFoundException>(() => sut.HandleAsync(
            new UpdateOwnerSettingsRequest(DailyGoalMin: FieldValue.Of(90)), CancellationToken.None));
    }
}
