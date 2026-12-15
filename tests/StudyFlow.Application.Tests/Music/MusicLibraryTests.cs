using StudyFlow.Application.Modules.Music;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Music;

namespace StudyFlow.Application.Tests.Music;

public sealed class MusicLibraryTests
{
    private const string VideoUrl = "https://youtu.be/dQw4w9WgXcQ";
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly FakeRepository items = new();

    [Fact]
    public async Task Ac01_Ac04_Ac05_UsesMetadataAndSupportsRenameAndDelete()
    {
        var metadata = new FakeMetadata(new YouTubeMetadata(YouTubeMetadataStatus.Found, "Tên từ oEmbed"));
        var useCase = new MusicLibrary(items, metadata);
        var first = await useCase.AddAsync(VideoUrl, null, Ct);
        var second = await useCase.AddAsync(VideoUrl, "Tên riêng", Ct);
        Assert.Equal("Tên từ oEmbed", first.Item.Title);
        Assert.Equal("Tên riêng", second.Item.Title);
        Assert.False(first.UsedFallbackTitle);
        Assert.Equal(new YouTubeSource("dQw4w9WgXcQ", null), metadata.LastSource);
        Assert.Equal(1, second.Item.SortOrder);
        var renamed = await useCase.RenameAsync(first.Item.Id, "  Tên đã sửa  ", Ct);
        Assert.Equal("Tên đã sửa", renamed.Title);
        await useCase.DeleteAsync(second.Item.Id, Ct);
        Assert.Equal(renamed, Assert.Single(await useCase.ListAsync(Ct)));
    }

    [Theory]
    [InlineData(null, "Playlist YouTube", true)]
    [InlineData("Tên của tôi", "Tên của tôi", false)]
    public async Task Ac01_MetadataOutageDoesNotPreventSaving(string? suppliedTitle, string expected, bool fallback)
    {
        var useCase = new MusicLibrary(items, new FakeMetadata(new YouTubeMetadata(YouTubeMetadataStatus.Unavailable)));
        var added = await useCase.AddAsync("https://youtube.com/playlist?list=PL1234567890", suppliedTitle, Ct);
        Assert.Equal(expected, added.Item.Title);
        Assert.Equal(fallback, added.UsedFallbackTitle);
    }

    [Theory]
    [InlineData(YouTubeMetadataStatus.EmbeddingDenied)]
    [InlineData(YouTubeMetadataStatus.Missing)]
    public async Task Ac03_RejectedMetadataCannotBeBypassedWithACustomTitle(YouTubeMetadataStatus status)
    {
        var useCase = new MusicLibrary(items, new FakeMetadata(new YouTubeMetadata(status)));
        var error = await Assert.ThrowsAsync<ValidationFailedException>(() => useCase.AddAsync(VideoUrl, "Tên riêng", Ct));
        Assert.Contains("url", error.Errors.Keys);
        Assert.Empty(await useCase.ListAsync(Ct));
    }

    [Fact]
    public async Task Ac02_Ac06_InvalidUrlAndFullLibraryDoNotRequestMetadata()
    {
        var metadata = new FakeMetadata(new YouTubeMetadata(YouTubeMetadataStatus.Found));
        var useCase = new MusicLibrary(items, metadata);
        await Assert.ThrowsAsync<ValidationFailedException>(() => useCase.AddAsync("https://example.org", null, Ct));
        items.ReportedCount = 50;
        await Assert.ThrowsAsync<LimitExceededException>(() => useCase.AddAsync(VideoUrl, null, Ct));
        Assert.Null(metadata.LastSource);
    }

    private sealed class FakeMetadata(YouTubeMetadata result) : IYouTubeMetadataClient
    {
        public YouTubeSource? LastSource { get; private set; }

        public Task<YouTubeMetadata> GetAsync(YouTubeSource source, CancellationToken ct)
        {
            LastSource = source;
            return Task.FromResult(result);
        }
    }

    private sealed class FakeRepository : IMusicRepository
    {
        private readonly List<MusicItem> records = [];
        public int? ReportedCount { get; set; }

        public Task<IReadOnlyList<MusicItem>> ListAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<MusicItem>>(records);
        public Task<MusicItem?> FindAsync(Guid id, CancellationToken ct) => Task.FromResult(records.Find(item => item.Id == id));
        public Task<int> CountAsync(CancellationToken ct) => Task.FromResult(ReportedCount ?? records.Count);

        public Task<bool> AppendWithinLimitAsync(MusicItem item, int limit, CancellationToken ct)
        {
            if (records.Count == limit) return Task.FromResult(false);
            item.PlaceAt(records.Count);
            records.Add(item);
            return Task.FromResult(true);
        }

        public Task SaveAsync(CancellationToken ct) => Task.CompletedTask;

        public Task DeleteAsync(MusicItem item, CancellationToken ct)
        {
            records.Remove(item);
            return Task.CompletedTask;
        }
    }
}
