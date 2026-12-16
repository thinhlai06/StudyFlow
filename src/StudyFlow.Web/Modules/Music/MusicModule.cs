using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Music;

namespace StudyFlow.Web.Modules.Music;

public static class MusicModule
{
    public static IServiceCollection AddMusicModule(this IServiceCollection services) => services.AddScoped<MusicLibrary>();
}
