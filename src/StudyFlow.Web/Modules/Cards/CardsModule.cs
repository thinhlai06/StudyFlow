using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Modules.Cards;

public static class CardsModule
{
    /// <summary>Dang ky muc menu cua module. Layout chung doc cac NavItem nay.</summary>
    public static IServiceCollection AddCardsModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddSingleton(new NavItem("cards", "Thẻ", "card-text", "/the", 50));
    }
}
