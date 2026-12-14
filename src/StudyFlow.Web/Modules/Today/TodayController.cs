using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Today;
using StudyFlow.Domain.Modules.Today;

namespace StudyFlow.Web.Modules.Today;

/// <summary>US-36: trang Hom nay ghep cac widget cua cac module theo ten, co lap loi tung khoi.</summary>
[Route("")]
public sealed partial class TodayController(
    IServiceProvider serviceProvider,
    IClock clock,
    EndpointDataSource endpointDataSource,
    ILogger<TodayController> logger) : Controller
{
    private const string DefaultTimeZoneId = "Asia/Ho_Chi_Minh";

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        TodayHeaderInfo header;
        try
        {
            var getTodayPage = serviceProvider.GetRequiredService<GetTodayPage>();
            header = await getTodayPage.HandleAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogHeaderFallback(logger, ex);
            header = TodayGreeting.Build(clock.UtcNow, DefaultTimeZoneId, displayName: null);
        }

        var reviewHref = HasReviewEntryRoute() ? "/the/on" : "/the";
        return View(new TodayViewModel(header.Greeting, header.DateText, reviewHref));
    }

    private bool HasReviewEntryRoute() =>
        endpointDataSource.Endpoints
            .OfType<RouteEndpoint>()
            .Any(e => string.Equals(e.RoutePattern.RawText?.Trim('/'), "the/on", StringComparison.OrdinalIgnoreCase));

    [LoggerMessage(Level = LogLevel.Warning, Message = "Khong doc duoc cai dat khong gian cho dau trang Hom nay; dung loi chao mac dinh.")]
    private static partial void LogHeaderFallback(ILogger logger, Exception exception);
}
