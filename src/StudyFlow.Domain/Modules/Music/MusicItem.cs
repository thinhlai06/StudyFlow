using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Music;

/// <summary>Chi luu ID YouTube trich bang regex, khong luu URL do nguoi dung nhap (R10).</summary>
public sealed class MusicItem : BaseEntity
{
    public const int MaxTitleLength = 200;
    public const int MaxThumbnailLength = 300;

    private MusicItem()
    {
    }

    public MusicItem(string title, string? videoId, string? playlistId, string? playlistThumbnail = null)
    {
        if (playlistId is null ? !YouTubeLinkParser.IsVideoId(videoId)
            : videoId is not null || !YouTubeLinkParser.IsPlaylistId(playlistId))
            throw new ArgumentException("A music item requires exactly one valid YouTube source.");

        Rename(title);
        VideoId = videoId;
        PlaylistId = playlistId;
        ThumbUrl = videoId is not null ? $"https://i.ytimg.com/vi/{videoId}/hqdefault.jpg"
            : IsAllowedThumbnail(playlistThumbnail) ? playlistThumbnail : null;
    }

    public string? VideoId { get; private set; }

    public string? PlaylistId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? ThumbUrl { get; private set; }

    public int SortOrder { get; private set; }

    public void Rename(string title) =>
        Title = NormalizeTitle(title) ?? throw new ArgumentException("Invalid music title.", nameof(title));

    public void PlaceAt(int sortOrder) => SortOrder = sortOrder;

    public static string? NormalizeTitle(string? title)
    {
        var trimmed = title?.Trim();
        return trimmed is { Length: >= 1 and <= MaxTitleLength } && !title!.Any(char.IsControl) ? trimmed : null;
    }

    private static bool IsAllowedThumbnail(string? value) =>
        value is { Length: > 0 and <= MaxThumbnailLength }
        && !value.Any(char.IsControl)
        && Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri.Scheme == "https" && uri.IsDefaultPort && uri.UserInfo.Length == 0
        && uri.IdnHost is "i.ytimg.com" or "i9.ytimg.com";
}
