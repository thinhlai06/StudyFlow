using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Hosting;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Platform;

namespace StudyFlow.Web.Modules.Platform;

/// <summary>
/// Gan khong gian an danh vao request (US-02). Chi yeu cau GET toi trang MVC moi duoc tao khong gian moi; /api/* hoac
/// phuong thuc khac thieu cookie hop le tra 401 ProblemDetails va khong tao gi. Chay truoc model binding; bo qua action co
/// <see cref="SkipOwnerResolutionAttribute"/>. File tinh va /health khong di qua MVC nen khong bao gio bi dung toi.
/// </summary>
public sealed class OwnerResourceFilter(
    IOwnerResolver resolver,
    OwnerAccessor accessor,
    ProblemDetailsFactory problemFactory,
    IWebHostEnvironment environment) : IAsyncResourceFilter
{
    public const string CookieName = "studyflow_owner";

    private static readonly TimeSpan CookieLifetime = TimeSpan.FromDays(365);

    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        if (context.ActionDescriptor.EndpointMetadata.OfType<SkipOwnerResolutionAttribute>().Any())
        {
            await next();
            return;
        }

        var http = context.HttpContext;
        var request = http.Request;
        var allowCreate = HttpMethods.IsGet(request.Method) && !request.Path.StartsWithSegments("/api");

        request.Cookies.TryGetValue(CookieName, out var cookieValue);
        var resolution = await resolver.ResolveAsync(cookieValue, allowCreate, http.RequestAborted);
        if (resolution is null)
        {
            var problem = problemFactory.CreateProblemDetails(
                http,
                StatusCodes.Status401Unauthorized,
                title: "Chưa có không gian",
                detail: "Chưa có không gian. Hãy mở trang chủ trước.");
            context.Result = new ObjectResult(problem)
            {
                StatusCode = StatusCodes.Status401Unauthorized,
                ContentTypes = { "application/problem+json" },
            };
            return;
        }

        accessor.Set(resolution.OwnerId, resolution.IsNew);
        if (resolution.IsNew || resolution.ShouldRefreshCookie)
        {
            http.Response.Cookies.Append(CookieName, OwnerCookie.Format(resolution.OwnerId), new CookieOptions
            {
                Path = "/",
                MaxAge = CookieLifetime,
                HttpOnly = true,
                Secure = !environment.IsDevelopment(),
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
            });
        }

        await next();
    }
}
