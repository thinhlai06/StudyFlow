using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.WebEncoders;
using StudyFlow.Application.Modules.Platform;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Web.Components;

namespace StudyFlow.Web.Modules.Platform;

public static class PlatformModule
{
    /// <summary>
    /// Dang ky muc menu Cai dat, cach tim view theo module (Modules/&lt;Ten&gt;/Views), bo ma hoa HTML giu nguyen chu Viet,
    /// khong gian an danh (bo loc, ICurrentOwner that thay NoCurrentOwner), use case cai dat va bo chuyen ngoai le thanh ProblemDetails.
    /// </summary>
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

        services.AddTransient<IStartupFilter, VersionHeaderStartupFilter>();
        services.AddScoped<OwnerAccessor>();
        services.Replace(ServiceDescriptor.Scoped<ICurrentOwner, CookieCurrentOwner>());
        services.AddScoped<IOwnerResolver, ResolveOwner>();
        services.AddScoped<GetSettings>();
        services.AddScoped<UpdateSettings>();
        services.AddScoped<IOwnerSettings, OwnerSettings>();
        services.AddScoped<BackupService>();
        services.Configure<MvcOptions>(options =>
        {
            options.Filters.Add<OwnerResourceFilter>();
            options.Filters.Add<ApiExceptionFilter>();
        });
        services.Configure<ApiBehaviorOptions>(options =>
        {
            // Tieu de tieng Viet cho loi do framework tu sinh (JSON hong, sai kieu, khong khop route).
            SetTitle(options, StatusCodes.Status400BadRequest, "Dữ liệu không hợp lệ");
            SetTitle(options, StatusCodes.Status401Unauthorized, "Chưa có không gian");
            SetTitle(options, StatusCodes.Status404NotFound, "Không tìm thấy");
            SetTitle(options, StatusCodes.Status409Conflict, "Xung đột dữ liệu");
            SetTitle(options, StatusCodes.Status415UnsupportedMediaType, "Định dạng không được hỗ trợ");
            SetTitle(options, StatusCodes.Status422UnprocessableEntity, "Vượt giới hạn");
        });

        return services.AddSingleton(new NavItem("platform", "Cài đặt", "gear", "/cai-dat", 80));
    }

    private static void SetTitle(ApiBehaviorOptions options, int status, string title)
    {
        if (options.ClientErrorMapping.TryGetValue(status, out var mapping))
        {
            mapping.Title = title;
        }
    }
}
