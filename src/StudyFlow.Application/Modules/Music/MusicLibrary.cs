using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Music;

namespace StudyFlow.Application.Modules.Music;

public enum YouTubeMetadataStatus { Unavailable, Found, EmbeddingDenied, Missing }

public sealed record YouTubeMetadata(YouTubeMetadataStatus Status, string? Title = null, string? ThumbnailUrl = null);

public interface IYouTubeMetadataClient
{
    Task<YouTubeMetadata> GetAsync(YouTubeSource source, CancellationToken ct);
}

public interface IMusicRepository
{
    Task<IReadOnlyList<MusicItem>> ListAsync(CancellationToken ct);
    Task<MusicItem?> FindAsync(Guid id, CancellationToken ct);
    Task<int> CountAsync(CancellationToken ct);
    Task<bool> AppendWithinLimitAsync(MusicItem item, int limit, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    Task DeleteAsync(MusicItem item, CancellationToken ct);
}

public sealed record MusicItemDto(Guid Id, string? VideoId, string? PlaylistId, string Title, string? ThumbUrl, int SortOrder)
{
    public static MusicItemDto From(MusicItem item) =>
        new(item.Id, item.VideoId, item.PlaylistId, item.Title, item.ThumbUrl, item.SortOrder);
}

public sealed record AddedMusic(MusicItemDto Item, bool UsedFallbackTitle);

public sealed class MusicLibrary(IMusicRepository items, IYouTubeMetadataClient metadata)
{
    public const int Limit = 50;

    public async Task<IReadOnlyList<MusicItemDto>> ListAsync(CancellationToken ct) =>
        (await items.ListAsync(ct)).Select(MusicItemDto.From).ToArray();

    public async Task<AddedMusic> AddAsync(string? url, string? title, CancellationToken ct)
    {
        var source = YouTubeLinkParser.Parse(url)
            ?? throw new ValidationFailedException("url", "Nhập liên kết video hoặc playlist YouTube hợp lệ.");
        var ownTitle = title is null || (string.IsNullOrWhiteSpace(title) && !title.Any(char.IsControl))
            ? null : RequireTitle(title);
        if (await items.CountAsync(ct) >= Limit)
            throw LibraryFull();

        var result = await metadata.GetAsync(source, ct);
        if (result.Status == YouTubeMetadataStatus.EmbeddingDenied)
            throw new ValidationFailedException("url", "Video hoặc playlist này không cho phép nhúng.");
        if (result.Status == YouTubeMetadataStatus.Missing)
            throw new ValidationFailedException("url", "Không tìm thấy video hoặc playlist YouTube. Nội dung có thể đã bị xóa hoặc để riêng tư.");

        var resolvedTitle = ownTitle ?? MusicItem.NormalizeTitle(result.Title);
        var titleFallback = resolvedTitle is null;
        var item = new MusicItem(resolvedTitle ?? (source.VideoId is null ? "Playlist YouTube" : "Video YouTube"),
            source.VideoId, source.PlaylistId, result.ThumbnailUrl);
        if (!await items.AppendWithinLimitAsync(item, Limit, ct))
            throw LibraryFull();

        return new AddedMusic(MusicItemDto.From(item), titleFallback);
    }

    public async Task<MusicItemDto> RenameAsync(Guid id, string? title, CancellationToken ct)
    {
        var item = await FindAsync(id, ct);
        item.Rename(RequireTitle(title));
        await items.SaveAsync(ct);
        return MusicItemDto.From(item);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct) => await items.DeleteAsync(await FindAsync(id, ct), ct);

    private async Task<MusicItem> FindAsync(Guid id, CancellationToken ct) =>
        await items.FindAsync(id, ct) ?? throw new NotFoundException("Không tìm thấy mục nhạc.");

    private static string RequireTitle(string? title) =>
        MusicItem.NormalizeTitle(title) ?? throw new ValidationFailedException("title", "Nhập tên hợp lệ từ 1 đến 200 ký tự.");

    private static LimitExceededException LibraryFull() =>
        new("Thư viện chỉ chứa tối đa 50 mục. Hãy xóa bớt mục trước khi thêm.");
}
