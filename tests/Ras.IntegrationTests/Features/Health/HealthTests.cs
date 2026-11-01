using System.Net;
using Ras.IntegrationTests.Common;
using Xunit;

namespace Ras.IntegrationTests.Features.Health;

public class HealthTests(RasApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Anonymous: the platform probes without a token. Ready reaches the test database.
    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Probe_WithoutToken_Returns200(string path)
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(path, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
