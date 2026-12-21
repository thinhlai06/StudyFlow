using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Modules.Cards;

public static class CardsModule
{
    /// <summary>Dang ky muc menu va cac use case cua module Cards.</summary>
    public static IServiceCollection AddCardsModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<ListDecks>();
        services.AddScoped<GetDeck>();
        services.AddScoped<CreateDeck>();
        services.AddScoped<UpdateDeck>();
        services.AddScoped<DeleteDeck>();
        services.AddScoped<ListCards>();
        services.AddScoped<GetCard>();
        services.AddScoped<CreateCard>();
        services.AddScoped<UpdateCard>();
        services.AddScoped<DeleteCard>();
        services.AddScoped<PreviewCardImport>();
        services.AddScoped<ImportCards>();
        services.AddScoped<GetReviewQueueQuery>();
        services.AddScoped<AnswerCard>();
        services.AddScoped<CompleteReviewSession>();
        services.AddScoped<GetDueCardsSummary>();
        services.AddScoped<GetReviewHeatmapQuery>();

        return services.AddSingleton(new NavItem("cards", "Thẻ", "card-text", "/the", 50));
    }
}
