using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Kiem tra dau vao hai mat the va gom loi theo truong camelCase.</summary>
internal static class CardInputRules
{
    public static (string Front, string Back) Validate(CardInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new Dictionary<string, string[]>();

        var frontError = Card.NormalizeContent(input.Front, "Mặt trước", out var front);
        if (frontError is not null)
        {
            errors["front"] = [frontError];
        }

        var backError = Card.NormalizeContent(input.Back, "Mặt sau", out var back);
        if (backError is not null)
        {
            errors["back"] = [backError];
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        return (front, back);
    }
}
