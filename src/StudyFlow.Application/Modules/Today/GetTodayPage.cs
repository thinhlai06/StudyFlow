using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Today;

namespace StudyFlow.Application.Modules.Today;

/// <summary>US-36 AC 1 va AC 7: doc ten hien thi, mui gio tu IOwnerSettings va tinh loi chao, ngay hoc hien tai.</summary>
public sealed class GetTodayPage(IOwnerSettings ownerSettings, IClock clock)
{
    public async Task<TodayHeaderInfo> HandleAsync(CancellationToken cancellationToken)
    {
        var settings = await ownerSettings.GetAsync(cancellationToken);
        return TodayGreeting.Build(clock.UtcNow, settings.TimeZone, settings.DisplayName);
    }
}
