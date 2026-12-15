using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Music;

namespace StudyFlow.Infrastructure.Modules.Music;

public static class MusicModule
{
    internal const string OEmbedClient = "YouTubeOEmbed";

    public static IServiceCollection AddMusicModule(this IServiceCollection services)
    {
        services.AddScoped<IMusicRepository, MusicRepository>();
        services.AddScoped<IYouTubeMetadataClient, YouTubeOEmbedClient>();
        services.AddHttpClient(OEmbedClient, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(5);
            client.MaxResponseContentBufferSize = 64 * 1024;
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
        });
        return services;
    }
}
