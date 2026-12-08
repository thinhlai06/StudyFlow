namespace StudyFlow.Domain.Modules.Platform;

/// <summary>Gia tri cookie khong gian an danh: Owners.Id dang 32 ky tu hex (Guid "N"), do server sinh bang RandomNumberGenerator (R1).</summary>
public static class OwnerCookie
{
    public static bool TryParse(string? value, out Guid ownerId)
    {
        throw new NotImplementedException();
    }

    public static string Format(Guid ownerId)
    {
        throw new NotImplementedException();
    }

    public static Guid NewId()
    {
        throw new NotImplementedException();
    }
}
