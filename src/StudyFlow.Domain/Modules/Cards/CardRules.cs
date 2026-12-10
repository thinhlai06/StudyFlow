namespace StudyFlow.Domain.Modules.Cards;

/// <summary>Hang so nghiep vu dung chung cua module Cards (US-21, US-22, US-24a).</summary>
public static class CardRules
{
    /// <summary>Nguong khoang hen (ngay) de the duoc coi la "thuoc" (mature). Dung chung voi SM-2 (US-24a).</summary>
    public const int MatureIntervalDays = 21;

    /// <summary>Tran so the moi khong gian (R9).</summary>
    public const int MaxCardsPerOwner = 5000;

    /// <summary>Do dai toi da cua mat truoc va mat sau (tinh sau khi cat khoang trang hai dau).</summary>
    public const int ContentMaxLength = 2000;

    /// <summary>Do dai toi da cua tu khoa tim kiem q.</summary>
    public const int SearchQueryMaxLength = 200;

    public const int DefaultPageSize = 50;

    public const int MaxPageSize = 200;
}
