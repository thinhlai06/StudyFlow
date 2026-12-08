using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Web.Modules.Platform;

namespace StudyFlow.Integration.Tests;

/// <summary>Controller thu: nem moi ngoai le dung chung de kiem bo chuyen thanh ProblemDetails. Bo qua khong gian de khong can database.</summary>
[ApiController]
[SkipOwnerResolution]
[Route("api/test-problems")]
public sealed class ProblemThrowingController : ControllerBase
{
    [HttpGet("{kind}")]
    public IActionResult Throw(string kind) => kind switch
    {
        "not-found" => throw new NotFoundException("Không tìm thấy thứ bạn cần."),
        "conflict" => throw new ConflictException("Môn này đã có."),
        "limit" => throw new LimitExceededException("Đã đạt tối đa 5.000 thẻ."),
        "validation" => throw new ValidationFailedException(new Dictionary<string, string[]> { ["name"] = ["Tên không được để trống."] }),
        _ => throw new InvalidOperationException("boom-secret-detail"),
    };
}

/// <summary>Bon ngoai le dung chung ra dung ma, application/problem+json, co traceId, khong lo stack trace.</summary>
public sealed class ProblemDetailsMappingTests(StudyFlowWebFactory factory) : IClassFixture<StudyFlowWebFactory>
{
    private HttpClient NewClient() => factory
        .WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddControllers().AddApplicationPart(typeof(ProblemThrowingController).Assembly)))
        .CreateClient();

    [Theory]
    [InlineData("not-found", HttpStatusCode.NotFound, "Không tìm thấy thứ bạn cần.")]
    [InlineData("conflict", HttpStatusCode.Conflict, "Môn này đã có.")]
    [InlineData("limit", (HttpStatusCode)422, "Đã đạt tối đa 5.000 thẻ.")]
    [InlineData("validation", HttpStatusCode.BadRequest, null)]
    public async Task SharedException_IsMappedToProblemDetails(string kind, HttpStatusCode expected, string? detail)
    {
        using var client = NewClient();

        using var response = await client.GetAsync($"/api/test-problems/{kind}");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = JsonDocument.Parse(body).RootElement;
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
        Assert.True(problem.TryGetProperty("traceId", out var traceId));
        Assert.False(string.IsNullOrWhiteSpace(traceId.GetString()));
        if (detail is not null)
        {
            Assert.Equal(detail, problem.GetProperty("detail").GetString());
        }
        else
        {
            Assert.Equal("Tên không được để trống.", problem.GetProperty("errors").GetProperty("name")[0].GetString());
        }

        Assert.DoesNotContain("   at ", body, StringComparison.Ordinal);
        Assert.DoesNotContain("StudyFlow.Web", body, StringComparison.Ordinal);
    }
}
