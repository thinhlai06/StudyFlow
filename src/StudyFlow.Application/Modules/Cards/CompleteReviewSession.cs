using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Focus.Ports;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Ghi mot phien StudyLog loai Review qua IStudyLogService, idempotent theo sessionKey (US-24b AC 8).</summary>
public sealed class CompleteReviewSession(
    IDeckRepository decks,
    IStudyLogService studyLogService,
    IClock clock)
{
    public async Task HandleAsync(CompleteReviewSessionInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new Dictionary<string, string[]>();
        var sessionKey = input.SessionKey?.Trim();
        if (string.IsNullOrEmpty(sessionKey) || sessionKey.Length < 8 || sessionKey.Length > 100)
        {
            errors["sessionKey"] = ["Khóa phiên phải dài từ 8 đến 100 ký tự."];
        }

        if (input.Minutes is < 1 or > 240)
        {
            errors["minutes"] = ["Số phút phải từ 1 đến 240."];
        }

        if (input.CardsReviewed < 0)
        {
            errors["cardsReviewed"] = ["Số thẻ đã ôn không được âm."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        Guid? subjectId = null;
        if (input.DeckId is { } deckId && deckId != Guid.Empty)
        {
            var deck = await decks.FindAsync(deckId, cancellationToken);
            subjectId = deck?.SubjectId;
        }

        await studyLogService.RecordAsync(
            new RecordStudyLogRequest(StudyLogKind.Review, input.Minutes, clock.UtcNow, sessionKey!, subjectId),
            cancellationToken);
    }
}
