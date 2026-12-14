using System.Globalization;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Kiem tra dau vao, moc ngay hoc va thu tu ten dung chung cho cac use case cua module Cards.</summary>
internal static class DeckRules
{
    private static readonly CompareInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN").CompareInfo;

    /// <summary>Thu tu danh sach: theo ten, khong phan biet hoa thuong, van hoa vi-VN (giong mon hoc).</summary>
    public static IComparer<string> NameOrder { get; } = Comparer<string>.Create(
        (a, b) => Vietnamese.Compare(a, b, CompareOptions.IgnoreCase));

    public static async Task<(string Name, string? Description, Guid? SubjectId, short NewPerDay, short ReviewPerDay)> ValidateAsync(
        DeckInput input,
        ISubjectLookup subjects,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(subjects);

        var errors = new Dictionary<string, string[]>();

        var nameError = Deck.NormalizeName(input.Name, out var name);
        if (nameError is not null)
        {
            errors["name"] = [nameError];
        }

        var descriptionError = Deck.NormalizeDescription(input.Description, out var description);
        if (descriptionError is not null)
        {
            errors["description"] = [descriptionError];
        }

        var newPerDayValue = input.NewPerDay ?? Deck.DefaultNewPerDay;
        var newLimitError = Deck.ValidateNewPerDay(newPerDayValue, out var newPerDay);
        if (newLimitError is not null)
        {
            errors["newPerDay"] = [newLimitError];
        }

        var reviewPerDayValue = input.ReviewPerDay ?? Deck.DefaultReviewPerDay;
        var reviewLimitError = Deck.ValidateReviewPerDay(reviewPerDayValue, out var reviewPerDay);
        if (reviewLimitError is not null)
        {
            errors["reviewPerDay"] = [reviewLimitError];
        }

        if (input.SubjectId is { } subjectId && !await subjects.ExistsAsync(subjectId, cancellationToken))
        {
            errors["subjectId"] = ["Môn học không tồn tại trong không gian này."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        return (name, description, input.SubjectId, newPerDay, reviewPerDay);
    }

    public static async Task<(TimeZoneInfo Zone, DateTime TodayStartUtc, DateTime NextDayStartUtc)> GetLearningDayBoundsAsync(
        IClock clock,
        IOwnerSettings ownerSettings,
        CancellationToken cancellationToken)
    {
        var settings = await ownerSettings.GetAsync(cancellationToken);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(settings.TimeZone);
        var today = LearningDay.From(clock.UtcNow, zone);
        return (zone, today.StartUtc(zone), new LearningDay(today.Date.AddDays(1)).StartUtc(zone));
    }

    public static async Task<DateTime> NextLearningDayStartUtcAsync(
        IClock clock,
        IOwnerSettings ownerSettings,
        CancellationToken cancellationToken)
    {
        var (_, _, nextDayStartUtc) = await GetLearningDayBoundsAsync(clock, ownerSettings, cancellationToken);
        return nextDayStartUtc;
    }
}
