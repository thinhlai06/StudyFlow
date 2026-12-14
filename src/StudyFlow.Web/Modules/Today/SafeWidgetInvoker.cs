using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace StudyFlow.Web.Modules.Today;

/// <summary>
/// US-36 AC 3 va AC 4: goi ViewComponent theo ten trong khoi try/catch rieng.
/// Loi (ke ca widget chua cai) thi ghi log va tra null de an khoi; khong nuot OperationCanceledException.
/// </summary>
public static partial class SafeWidgetInvoker
{
    public static async Task<IHtmlContent?> TryInvokeAsync(
        IViewComponentHelper component,
        ILogger logger,
        string widgetName)
    {
        ArgumentNullException.ThrowIfNull(component);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentException.ThrowIfNullOrWhiteSpace(widgetName);

        try
        {
            var content = await component.InvokeAsync(widgetName, arguments: null);
            await using var writer = new StringWriter();
            content.WriteTo(writer, HtmlEncoder.Default);
            var rendered = writer.ToString();
            return string.IsNullOrWhiteSpace(rendered) ? null : new HtmlString(rendered);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogWidgetFailed(logger, ex, widgetName);
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Khong tai duoc widget '{WidgetName}' tren trang Hom nay; an khoi nay.")]
    private static partial void LogWidgetFailed(ILogger logger, Exception exception, string widgetName);
}
