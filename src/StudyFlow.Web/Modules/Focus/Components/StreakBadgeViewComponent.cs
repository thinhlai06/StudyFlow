using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Focus;
using StudyFlow.Domain.Modules.Focus;

namespace StudyFlow.Web.Modules.Focus.Components;

public sealed record StreakBadgeViewModel(
    int Current,
    int Longest,
    int ThresholdMin,
    int MinutesLeft,
    bool TodayReached,
    IReadOnlyList<StreakDayStatus> Last7Days);

public sealed class StreakBadgeViewComponent(GetStreak getStreak) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var overview = await getStreak.ExecuteAsync(HttpContext.RequestAborted);
        var streak = overview.Streak;
        var model = new StreakBadgeViewModel(
            streak.Current,
            streak.Longest,
            streak.ThresholdMin,
            streak.MinutesLeft,
            streak.TodayReached,
            overview.Last7Days);

        return View("~/Modules/Focus/Views/Components/StreakBadge/Default.cshtml", model);
    }
}
