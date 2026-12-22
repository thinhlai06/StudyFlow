using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Web.Modules.Platform;

/// <summary>
/// Banner nhac sao luu thong minh tren trang Hom nay (US-06 AC 9).
/// Khong truy van DB trong SSR; backup-nudge.js tu kiem tra nguong va moc 7 ngay o client.
/// </summary>
public sealed class BackupNudgeViewComponent : ViewComponent
{
    public IViewComponentResult Invoke() =>
        View("~/Modules/Platform/Views/Components/BackupNudge/Default.cshtml");
}
