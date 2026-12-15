using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Cards;

namespace StudyFlow.Web.Modules.Cards.Components;

/// <summary>US-24b AC 12: widget The can on hom nay cho trang /.</summary>
public sealed class DueCardsViewComponent(GetDueCardsSummary getDueCardsSummary) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var model = await getDueCardsSummary.HandleAsync(HttpContext.RequestAborted);
        return View("~/Modules/Cards/Views/Components/DueCards/Default.cshtml", model);
    }
}
