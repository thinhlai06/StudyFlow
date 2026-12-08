using System.Globalization;
using System.Security.Cryptography;

namespace StudyFlow.Domain.Modules.Platform;

/// <summary>Gia tri cookie khong gian an danh: Owners.Id dang 32 ky tu hex (Guid "N"), do server sinh bang RandomNumberGenerator (R1).</summary>
public static class OwnerCookie
{
    private const int HexLength = 32;

    /// <summary>Gia tri chua dung dinh dang 32 hex, hoac bang Guid.Empty, coi nhu khong co cookie.</summary>
    public static bool TryParse(string? value, out Guid ownerId)
    {
        ownerId = Guid.Empty;
        if (value is null || value.Length != HexLength || !value.All(char.IsAsciiHexDigit))
        {
            return false;
        }

        if (!Guid.TryParseExact(value, "N", out var parsed) || parsed == Guid.Empty)
        {
            return false;
        }

        ownerId = parsed;
        return true;
    }

    public static string Format(Guid ownerId) => ownerId.ToString("N", CultureInfo.InvariantCulture);

    /// <summary>Id 128-bit ngau nhien an toan mat ma; khong bao gio la Guid.Empty.</summary>
    public static Guid NewId()
    {
        Span<byte> bytes = stackalloc byte[16];
        while (true)
        {
            RandomNumberGenerator.Fill(bytes);
            var id = new Guid(bytes);
            if (id != Guid.Empty)
            {
                return id;
            }
        }
    }
}
