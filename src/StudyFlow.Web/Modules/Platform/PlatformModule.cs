using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.WebEncoders;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Web.Components;

namespace StudyFlow.Web.Modules.Platform;

public static class PlatformModule
{
    /// <summary>Dang ky muc menu Cai dat, cach tim view theo module (Modules/&lt;Ten&gt;/Views) va bo ma hoa HTML giu nguyen chu Viet.</summary>
    public static IServiceCollection AddPlatformModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Mac dinh Razor ma hoa moi ky tu ngoai Latin co ban thanh &#x...; lam HTML tieng Viet kho doc va phinh to.
        services.Configure<WebEncoderOptions>(options => options.TextEncoderSettings = new TextEncoderSettings(
            UnicodeRanges.BasicLatin,
            UnicodeRanges.Latin1Supplement,
            UnicodeRanges.LatinExtendedA,
            UnicodeRanges.LatinExtendedB,
            UnicodeRanges.LatinExtendedAdditional,
            UnicodeRanges.CombiningDiacriticalMarks));
        services.Configure<RazorViewEngineOptions>(options => options.ViewLocationExpanders.Add(new ModuleViewLocationExpander()));
        return services.AddSingleton(new NavItem("platform", "Cài đặt", "gear", "/cai-dat", 80));
    }
}
