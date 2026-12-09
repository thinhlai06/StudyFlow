using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace StudyFlow.Web.Modules.Platform;

/// <summary>
/// Gan header X-StudyFlow-Version (doc tu APP_VERSION, mac dinh "dev") cho moi phan hoi HTTP (US-03 P1).
/// Dang ky trong AddPlatformModule() de khong sua Program.cs va ap dung cho ca /health, file tinh, loi 401.
/// </summary>
public sealed class VersionHeaderStartupFilter(IConfiguration configuration) : IStartupFilter
{
    public const string HeaderName = "X-StudyFlow-Version";
    private const string DefaultVersion = "dev";

    private readonly string version = ResolveVersion(configuration);

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        ArgumentNullException.ThrowIfNull(next);

        return app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                context.Response.Headers[HeaderName] = version;
                return nextMiddleware();
            });
            next(app);
        };
    }

    private static string ResolveVersion(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var raw = configuration["APP_VERSION"];
        return string.IsNullOrWhiteSpace(raw) ? DefaultVersion : raw.Trim();
    }
}
