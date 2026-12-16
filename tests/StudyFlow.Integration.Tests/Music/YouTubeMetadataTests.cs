using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyFlow.Application.Modules.Music;
using StudyFlow.Domain.Modules.Music;

namespace StudyFlow.Integration.Tests.Music;

public sealed class YouTubeMetadataTests(StudyFlowWebFactory factory) : IClassFixture<StudyFlowWebFactory>
{
    [Theory]
    [InlineData(HttpStatusCode.OK, YouTubeMetadataStatus.Found)]
    [InlineData(HttpStatusCode.Unauthorized, YouTubeMetadataStatus.EmbeddingDenied)]
    [InlineData(HttpStatusCode.Forbidden, YouTubeMetadataStatus.EmbeddingDenied)]
    [InlineData(HttpStatusCode.NotFound, YouTubeMetadataStatus.Missing)]
    [InlineData(HttpStatusCode.TooManyRequests, YouTubeMetadataStatus.Unavailable)]
    [InlineData(HttpStatusCode.ServiceUnavailable, YouTubeMetadataStatus.Unavailable)]
    public async Task Ac01_Ac03_UsesFixedYouTubeEndpointAndMapsStatus(HttpStatusCode status, YouTubeMetadataStatus expected)
    {
        var handler = new RecordingHandler(status);
        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IHttpClientFactory>();
            services.AddSingleton<IHttpClientFactory>(new StubClientFactory(handler));
        }));
        using var scope = host.Services.CreateScope();
        var client = scope.ServiceProvider.GetRequiredService<IYouTubeMetadataClient>();
        var result = await client.GetAsync(new YouTubeSource(null, "PL1234567890"), CancellationToken.None);

        Assert.NotNull(handler.Requested);
        Assert.Equal("https://www.youtube.com/oembed", handler.Requested.GetLeftPart(UriPartial.Path));
        Assert.Equal("?url=https://www.youtube.com/playlist?list=PL1234567890&format=json",
            Uri.UnescapeDataString(handler.Requested.Query));
        Assert.Equal(expected, result.Status);
        if (result.Status == YouTubeMetadataStatus.Found)
        {
            Assert.Equal("Lofi", result.Title);
            Assert.Equal("https://i.ytimg.com/list.jpg", result.ThumbnailUrl);
        }
    }

    private sealed class StubClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class RecordingHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public Uri? Requested { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requested = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent("""{"title":"Lofi","thumbnail_url":"https://i.ytimg.com/list.jpg"}"""),
            });
        }
    }
}
