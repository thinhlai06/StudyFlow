using StudyFlow.Application.Modules.Platform;
using StudyFlow.Domain.Modules.Platform;

namespace StudyFlow.Application.Tests.Platform;

/// <summary>US-02 AC 1, 2, 3, 10: tim hoac tao khong gian theo cookie; Id moi do server sinh.</summary>
public class ResolveOwnerTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 3, 0, 0, DateTimeKind.Utc);

    private readonly FakeOwnerRepository owners = new();
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly FakeClock clock = new(Now);

    private ResolveOwner Sut() => new(owners, unitOfWork, clock);

    private Owner Existing(DateTime lastSeen)
    {
        var owner = new Owner(Guid.NewGuid(), lastSeen);
        owners.Add(owner);
        return owner;
    }

    [Fact]
    public async Task NoCookie_CreatesOwnerWithServerGeneratedId()
    {
        var result = await Sut().ResolveAsync(null, allowCreate: true, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.IsNew);
        Assert.True(result.ShouldRefreshCookie);
        var created = Assert.Single(owners.All);
        Assert.Equal(created.Id, result.OwnerId);
        Assert.NotEqual(Guid.Empty, result.OwnerId);
        Assert.Equal(Now, created.CreatedAt);
        Assert.Equal(1, unitOfWork.SaveCount);
    }

    [Fact]
    public async Task KnownCookie_ReusesOwnerWithoutCreatingAnother()
    {
        var owner = Existing(Now.AddMinutes(-5));

        var result = await Sut().ResolveAsync(OwnerCookie.Format(owner.Id), allowCreate: true, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(owner.Id, result.OwnerId);
        Assert.False(result.IsNew);
        Assert.Single(owners.All);
    }

    [Fact]
    public async Task UnknownWellFormedCookie_CreatesOwnerWithDifferentId()
    {
        var clientId = Guid.NewGuid();

        var result = await Sut().ResolveAsync(OwnerCookie.Format(clientId), allowCreate: true, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.IsNew);
        Assert.NotEqual(clientId, result.OwnerId);
        Assert.DoesNotContain(owners.All, o => o.Id == clientId);
    }

    [Theory]
    [InlineData("rac")]
    [InlineData("")]
    [InlineData("00000000000000000000000000000000")]
    public async Task GarbageCookie_CreatesNewOwner(string cookie)
    {
        var result = await Sut().ResolveAsync(cookie, allowCreate: true, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.IsNew);
        Assert.Single(owners.All);
    }

    [Fact]
    public async Task LastSeenAt_IsNotUpdatedWithinOneHour()
    {
        var owner = Existing(Now.AddMinutes(-59));

        var result = await Sut().ResolveAsync(OwnerCookie.Format(owner.Id), allowCreate: true, CancellationToken.None);

        Assert.NotNull(result);
        Assert.False(result.ShouldRefreshCookie);
        Assert.Equal(Now.AddMinutes(-59), owner.LastSeenAt);
        Assert.Equal(0, unitOfWork.SaveCount);
    }

    [Fact]
    public async Task LastSeenAt_IsUpdatedAndCookieRefreshedAfterOneHour()
    {
        var owner = Existing(Now.AddMinutes(-61));

        var result = await Sut().ResolveAsync(OwnerCookie.Format(owner.Id), allowCreate: true, CancellationToken.None);

        Assert.NotNull(result);
        Assert.False(result.IsNew);
        Assert.True(result.ShouldRefreshCookie);
        Assert.Equal(Now, owner.LastSeenAt);
        Assert.Equal(1, unitOfWork.SaveCount);
    }

    [Fact]
    public async Task AllowCreateFalse_ReturnsNullAndCreatesNothing_WhenCookieMissing()
    {
        var result = await Sut().ResolveAsync(null, allowCreate: false, CancellationToken.None);

        Assert.Null(result);
        Assert.Empty(owners.All);
        Assert.Equal(0, unitOfWork.SaveCount);
    }

    [Fact]
    public async Task AllowCreateFalse_ReturnsNullAndCreatesNothing_WhenCookieUnknown()
    {
        var result = await Sut().ResolveAsync(OwnerCookie.Format(Guid.NewGuid()), allowCreate: false, CancellationToken.None);

        Assert.Null(result);
        Assert.Empty(owners.All);
    }

    [Fact]
    public async Task AllowCreateFalse_StillResolvesKnownCookie()
    {
        var owner = Existing(Now.AddMinutes(-1));

        var result = await Sut().ResolveAsync(OwnerCookie.Format(owner.Id), allowCreate: false, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(owner.Id, result.OwnerId);
    }
}
