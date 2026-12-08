using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace StudyFlow.Integration.Tests;

public class HealthEndpointTests(StudyFlowWebFactory factory) : IClassFixture<StudyFlowWebFactory>
{
    [Fact]
    public async Task Health_ReturnsOkAndHealthy()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
