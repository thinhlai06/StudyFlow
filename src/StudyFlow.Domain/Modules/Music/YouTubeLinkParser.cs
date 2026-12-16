using System.Text.RegularExpressions;

namespace StudyFlow.Domain.Modules.Music;

public sealed record YouTubeSource(string? VideoId, string? PlaylistId);

public static partial class YouTubeLinkParser
{
    public const int MaxLinkLength = 300;

    public static YouTubeSource? Parse(string? value)
    {
        var link = value?.Trim();
        if (link is null or { Length: 0 or > MaxLinkLength }
            || value!.Any(char.IsControl)
            || !Uri.TryCreate(link, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https")
            || uri.UserInfo.Length != 0 || !uri.IsDefaultPort)
            return null;

        var path = uri.AbsolutePath;
        if (uri.IdnHost == "youtu.be")
        {
            var match = ShortPath().Match(path);
            return match.Success ? Video(match.Groups[1].Value) : null;
        }
        if (uri.IdnHost is not ("youtube.com" or "www.youtube.com" or "m.youtube.com" or "music.youtube.com"))
            return null;

        if (path == "/playlist")
        {
            var id = ExtractQuery(PlaylistQuery(), uri.Query);
            return IsPlaylistId(id) ? new YouTubeSource(null, id) : null;
        }
        if (path == "/watch")
            return Video(ExtractQuery(VideoQuery(), uri.Query));

        var video = VideoPath().Match(path);
        return video.Success ? Video(video.Groups[1].Value) : null;
    }

    public static bool IsVideoId(string? id) => id is not null && VideoId().IsMatch(id);
    public static bool IsPlaylistId(string? id) => id is not null && PlaylistId().IsMatch(id);

    private static YouTubeSource? Video(string? id) => IsVideoId(id) ? new YouTubeSource(id, null) : null;

    private static string? ExtractQuery(Regex pattern, string query)
    {
        var match = pattern.Match(query);
        return match.Success ? Uri.UnescapeDataString(match.Groups[1].Value) : null;
    }

    [GeneratedRegex(@"(?:\A\?|&)v=([^&]*)")]
    private static partial Regex VideoQuery();

    [GeneratedRegex(@"(?:\A\?|&)list=([^&]*)")]
    private static partial Regex PlaylistQuery();

    [GeneratedRegex(@"\A/(?:shorts|live|embed)/([A-Za-z0-9_-]{11})/?\z")]
    private static partial Regex VideoPath();

    [GeneratedRegex(@"\A/([A-Za-z0-9_-]{11})/?\z")]
    private static partial Regex ShortPath();

    [GeneratedRegex(@"\A[A-Za-z0-9_-]{11}\z")]
    private static partial Regex VideoId();

    [GeneratedRegex(@"\A[A-Za-z0-9_-]{10,64}\z")]
    private static partial Regex PlaylistId();
}
