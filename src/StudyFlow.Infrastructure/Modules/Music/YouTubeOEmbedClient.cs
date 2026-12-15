using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using StudyFlow.Application.Modules.Music;
using StudyFlow.Domain.Modules.Music;

namespace StudyFlow.Infrastructure.Modules.Music;

internal sealed class YouTubeOEmbedClient(IHttpClientFactory clients) : IYouTubeMetadataClient
{
    private static readonly YouTubeMetadata Unavailable = new(YouTubeMetadataStatus.Unavailable);

    public async Task<YouTubeMetadata> GetAsync(YouTubeSource source, CancellationToken ct)
    {
        var resource = source.VideoId is { } video
            ? $"https://www.youtube.com/watch?v={video}"
            : $"https://www.youtube.com/playlist?list={source.PlaylistId}";
        var endpoint = new Uri($"https://www.youtube.com/oembed?url={Uri.EscapeDataString(resource)}&format=json");

        using var client = clients.CreateClient(MusicModule.OEmbedClient);
        try
        {
            using var response = await client.GetAsync(endpoint, ct);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                return new YouTubeMetadata(YouTubeMetadataStatus.EmbeddingDenied);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new YouTubeMetadata(YouTubeMetadataStatus.Missing);
            if (response.StatusCode != HttpStatusCode.OK)
                return Unavailable;

            var data = await response.Content.ReadFromJsonAsync<OEmbedResponse>(ct);
            return data is null ? Unavailable : new YouTubeMetadata(YouTubeMetadataStatus.Found, data.Title, data.ThumbnailUrl);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Unavailable;
        }
        catch (HttpRequestException)
        {
            return Unavailable;
        }
        catch (JsonException)
        {
            return Unavailable;
        }
    }

    private sealed record OEmbedResponse(string? Title, [property: JsonPropertyName("thumbnail_url")] string? ThumbnailUrl);
}
