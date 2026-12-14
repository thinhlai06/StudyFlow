using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Calendar;

namespace StudyFlow.Web.Modules.Calendar.Components;

/// <summary>US-36: widget Lich hom nay khong tham so, tra view theo duong dan day du.</summary>
public sealed class TodayEventsViewComponent(GetTodayEvents getTodayEvents) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var model = await getTodayEvents.HandleAsync(HttpContext.RequestAborted);
        return View("~/Modules/Calendar/Views/Components/TodayEvents/Default.cshtml", model);
    }
}
