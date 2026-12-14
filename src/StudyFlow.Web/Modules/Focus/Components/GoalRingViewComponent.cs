using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Focus;

namespace StudyFlow.Web.Modules.Focus.Components;

public sealed record GoalRingViewModel(
    int MinutesToday,
    int DailyGoalMin,
    int RemainingMinutes,
    int Percent,
    bool GoalReached);

public sealed class GoalRingViewComponent(GetStreak getStreak) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var overview = await getStreak.ExecuteAsync(HttpContext.RequestAborted);
        var minutesToday = overview.Streak.MinutesToday;
        var dailyGoalMin = overview.DailyGoalMin;
        var remaining = Math.Max(0, dailyGoalMin - minutesToday);
        var goalReached = minutesToday >= dailyGoalMin;
        var percent = dailyGoalMin > 0
            ? Math.Clamp((int)Math.Round(minutesToday * 100.0 / dailyGoalMin, MidpointRounding.AwayFromZero), 0, 100)
            : 100;

        var model = new GoalRingViewModel(minutesToday, dailyGoalMin, remaining, percent, goalReached);
        return View("~/Modules/Focus/Views/Components/GoalRing/Default.cshtml", model);
    }
}
