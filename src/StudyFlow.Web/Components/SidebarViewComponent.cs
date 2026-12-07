using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Components;

public sealed record SidebarEntry(NavItem Item, bool IsCurrent);

/// <summary>Menu ben trai sinh tu cac <see cref="NavItem"/> ma moi module dang ky. Layout chung khong liet ke module nao.</summary>
public sealed class SidebarViewComponent(IEnumerable<NavItem> items) : ViewComponent
{
    public IViewComponentResult Invoke()
    {
        var path = HttpContext.Request.Path.Value ?? "/";
        var entries = items
            .OrderBy(i => i.Order)
            .ThenBy(i => i.Label, StringComparer.Ordinal)
            .Select(i => new SidebarEntry(i, IsCurrent(i, path)))
            .ToList();

        return View(entries);
    }

    private static bool IsCurrent(NavItem item, string path) =>
        item.Path == "/"
            ? path == "/"
            : path.Equals(item.Path, StringComparison.OrdinalIgnoreCase)
              || path.StartsWith(item.Path + "/", StringComparison.OrdinalIgnoreCase);
}
