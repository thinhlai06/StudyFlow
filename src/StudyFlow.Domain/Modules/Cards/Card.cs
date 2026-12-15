using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Cards;

public sealed class Card : BaseEntity
{
    public const decimal InitialEase = 2.50m;

    private Card()
    {
    }

    public Card(Guid deckId, string front, string back, DateTime dueAt)
    {
        DeckId = deckId;
        Front = front;
        Back = back;
        DueAt = dueAt;
    }

    public Guid DeckId { get; private set; }

    public string Front { get; private set; } = string.Empty;

    public string Back { get; private set; } = string.Empty;

    public CardState State { get; private set; } = CardState.New;

    /// <summary>He so de (SM-2), toi thieu 1.30 (R6).</summary>
    public decimal Ease { get; private set; } = InitialEase;

    public int IntervalDays { get; private set; }

    public int Reps { get; private set; }

    public int Lapses { get; private set; }

    /// <summary>The moi: thoi diem tao.</summary>
    public DateTime DueAt { get; private set; }

    /// <summary>
    /// Khoi tao the moi voi cac gia tri mac dinh cua SM-2 (State = New, Ease = 2.50, IntervalDays = 0, Reps = 0, Lapses = 0)
    /// va DueAt bang thoi diem tao UTC (den han ngay). Dung chung voi US-24a.
    /// </summary>
    public static Card CreateNew(Guid deckId, string front, string back, DateTime createdAtUtc)
    {
        if (deckId == Guid.Empty)
        {
            throw new ArgumentException("Bộ thẻ không hợp lệ.", nameof(deckId));
        }

        if (createdAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Thời điểm tạo thẻ phải là UTC (DateTimeKind.Utc).", nameof(createdAtUtc));
        }

        var frontError = NormalizeContent(front, "Mặt trước", out var normalizedFront);
        if (frontError is not null)
        {
            throw new ArgumentException(frontError, nameof(front));
        }

        var backError = NormalizeContent(back, "Mặt sau", out var normalizedBack);
        if (backError is not null)
        {
            throw new ArgumentException(backError, nameof(back));
        }

        return new Card(deckId, normalizedFront, normalizedBack, createdAtUtc)
        {
            State = CardState.New,
            Ease = InitialEase,
            IntervalDays = 0,
            Reps = 0,
            Lapses = 0,
        };
    }

    /// <summary>Sua noi dung hai mat; giu nguyen toan bo lich on SM-2 (AC 7).</summary>
    public void ChangeContent(string front, string back)
    {
        var frontError = NormalizeContent(front, "Mặt trước", out var normalizedFront);
        if (frontError is not null)
        {
            throw new ArgumentException(frontError, nameof(front));
        }

        var backError = NormalizeContent(back, "Mặt sau", out var normalizedBack);
        if (backError is not null)
        {
            throw new ArgumentException(backError, nameof(back));
        }

        Front = normalizedFront;
        Back = normalizedBack;
    }

    public Sm2State ToSm2State() => new(State, Ease, IntervalDays, Reps, Lapses);

    /// <summary>Cap nhat cac cot lap lich SM-2 sau mot lan cham the (US-24b).</summary>
    public void ApplyReview(Sm2Result result)
    {
        State = result.State;
        Ease = result.Ease;
        IntervalDays = result.IntervalDays;
        Reps = result.Reps;
        Lapses = result.Lapses;
        DueAt = result.DueAtUtc;
    }

    /// <summary>
    /// Chuan hoa noi dung van ban thuan cua mat the: doi \r\n va \r thanh \n, cat khoang trang hai dau,
    /// chan rong, chan ky tu NUL va gioi han 2.000 ky tu. Giu nguyen xuong dong ben trong va ky tu HTML thuan.
    /// </summary>
    public static string? NormalizeContent(string? input, string fieldLabel, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            return $"{fieldLabel} không được để trống.";
        }

        var cleaned = input
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Trim();

        if (cleaned.Length == 0)
        {
            return $"{fieldLabel} không được để trống.";
        }

        if (cleaned.Contains('\0', StringComparison.Ordinal))
        {
            return $"{fieldLabel} chứa ký tự không hợp lệ.";
        }

        if (cleaned.Length > CardRules.ContentMaxLength)
        {
            return $"{fieldLabel} tối đa 2.000 ký tự.";
        }

        normalized = cleaned;
        return null;
    }
}
