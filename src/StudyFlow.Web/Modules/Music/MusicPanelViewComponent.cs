using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Web.Modules.Music;

public sealed class MusicPanelViewComponent : ViewComponent
{
    public IViewComponentResult Invoke() => View("~/Modules/Music/Views/Components/MusicPanel/Default.cshtml");
}
