using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Tasks;

namespace StudyFlow.Web.Modules.Tasks;

public sealed class TodayTasksViewComponent(GetTodayTasks tasks) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync() =>
        View("~/Modules/Tasks/Views/Components/TodayTasks/Default.cshtml", await tasks.HandleAsync(HttpContext.RequestAborted));
}
