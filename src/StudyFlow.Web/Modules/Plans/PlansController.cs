using Microsoft.AspNetCore.Mvc;
using StudyFlow.Domain.Modules.Plans;

namespace StudyFlow.Web.Modules.Plans;

public sealed record PlanColorOption(string Hex, string Name);

public sealed record PlansPageModel(IReadOnlyList<PlanColorOption> Colors);

[Route("plan")]
public sealed class PlansController : Controller
{
    private static readonly IReadOnlyDictionary<string, string> ColorNames = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["#2563EB"] = "Xanh dương",
        ["#DB2777"] = "Hồng",
        ["#059669"] = "Xanh lá",
        ["#D97706"] = "Cam",
        ["#7C3AED"] = "Tím",
        ["#DC2626"] = "Đỏ",
        ["#0891B2"] = "Xanh ngọc",
        ["#65A30D"] = "Xanh cốm",
    };

    private static readonly PlansPageModel PageModel = new(
        PlanPalette.Colors.Select(hex => new PlanColorOption(hex, ColorNames.GetValueOrDefault(hex, hex))).ToArray());

    [HttpGet("")]
    public IActionResult Index() => View(PageModel);
}
