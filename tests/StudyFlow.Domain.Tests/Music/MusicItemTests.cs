using StudyFlow.Domain.Modules.Music;

namespace StudyFlow.Domain.Tests.Music;

public sealed class MusicItemTests
{
    [Theory]
    [InlineData(" ", "dQw4w9WgXcQ", null)]
    [InlineData("Tên", "abc", null)]
    [InlineData("Tên", null, null)]
    [InlineData("Tên", "dQw4w9WgXcQ", "PL1234567890")]
    [InlineData("Tên\nkhác", "dQw4w9WgXcQ", null)]
    public void Ac01_Ac04_EnforcesTitleAndOneValidSource(string title, string? videoId, string? playlistId) =>
        Assert.ThrowsAny<ArgumentException>(() => new MusicItem(title, videoId, playlistId));

    [Fact]
    public void Ac04_TrimsTitle() =>
        Assert.Equal("Lofi", new MusicItem("  Lofi  ", "dQw4w9WgXcQ", null).Title);

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=5", "dQw4w9WgXcQ", null)]
    [InlineData("https://youtu.be/dQw4w9WgXcQ?si=abc", "dQw4w9WgXcQ", null)]
    [InlineData("https://m.youtube.com/shorts/dQw4w9WgXcQ", "dQw4w9WgXcQ", null)]
    [InlineData("https://www.youtube.com/live/dQw4w9WgXcQ", "dQw4w9WgXcQ", null)]
    [InlineData("https://www.youtube.com/embed/dQw4w9WgXcQ", "dQw4w9WgXcQ", null)]
    [InlineData("https://music.youtube.com/watch?v=dQw4w9WgXcQ&list=RD1234567890", "dQw4w9WgXcQ", null)]
    [InlineData("http://youtube.com/playlist?list=PL1234567890&v=dQw4w9WgXcQ", null, "PL1234567890")]
    public void Ac01_ParsesOnlyTheIdForTheUrlType(string url, string? video, string? playlist) =>
        Assert.Equal(new YouTubeSource(video, playlist), YouTubeLinkParser.Parse(url));

    [Theory]
    [InlineData("")]
    [InlineData("http://localhost:8080/watch?v=dQw4w9WgXcQ")]
    [InlineData("http://169.254.169.254/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://youtube.com.example.net/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://youtube.com/watch?v=abc")]
    [InlineData("https://youtube.com/playlist?list=abc")]
    [InlineData("https://youtube.com/watch?source=?v=dQw4w9WgXcQ")]
    [InlineData("https://youtube.com/playlist?source=?list=PL1234567890")]
    [InlineData("ftp://youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("not a URL")]
    public void Ac02_RejectsUrlsOutsideTheContract(string url) => Assert.Null(YouTubeLinkParser.Parse(url));

    [Theory]
    [InlineData("https://i.ytimg.com/playlist.jpg", true)]
    [InlineData("https://i9.ytimg.com/playlist.jpg", true)]
    [InlineData("http://i.ytimg.com/playlist.jpg", false)]
    [InlineData("https://images.example.net/playlist.jpg", false)]
    public void Ac01_PlaylistThumbnailUsesTheApprovedHosts(string url, bool accepted) =>
        Assert.Equal(accepted ? url : null, new MusicItem("Playlist", null, "PL1234567890", url).ThumbUrl);
}
