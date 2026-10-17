using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Ras.Api.Models;
using Ras.IntegrationTests.Common;
using Xunit;

namespace Ras.IntegrationTests.Features.Identity;

public class IdentityTests(RasApiFactory factory)
{
    [Fact]
    public async Task Login_ValidCredentials_Returns200WithAccessToken()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/identity/login", new LoginRequest("employee@salto-demo.com", RasApiFactory.DemoPassword), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var tokens = await response.Content.ReadFromJsonAsync<AccessTokenResponse>(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrEmpty(tokens?.AccessToken));
    }
}
