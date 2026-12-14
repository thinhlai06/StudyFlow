using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Infrastructure.Modules.Cards;

public static class CardsModule
{
    /// <summary>Dang ky kho bo the va nguon so lieu the theo mon cho module Subjects.</summary>
    public static IServiceCollection AddCardsModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IDeckRepository, DeckRepository>();
        services.AddScoped<ICardRepository, CardRepository>();
        services.AddScoped<IReviewLogRepository, ReviewLogRepository>();
        services.AddScoped<ISubjectUsageSource, CardsSubjectUsageSource>();
        return services;
    }
}
