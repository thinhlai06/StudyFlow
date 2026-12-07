using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Music;

/// <summary>Chi luu ID YouTube trich bang regex, khong luu URL do nguoi dung nhap (R10).</summary>
public sealed class MusicItem : BaseEntity
{
    private MusicItem()
    {
    }

    public MusicItem(string title, string? videoId, string? playlistId)
    {
        Title = title;
        VideoId = videoId;
        PlaylistId = playlistId;
    }

    public string? VideoId { get; private set; }

    public string? PlaylistId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? ThumbUrl { get; private set; }

    public int SortOrder { get; private set; }
}
