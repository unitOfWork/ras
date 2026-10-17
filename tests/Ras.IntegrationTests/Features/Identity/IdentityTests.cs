using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Ras.Api.Models;
using Ras.IntegrationTests.Common;
using Xunit;

namespace Ras.IntegrationTests.Features.Identity;

public class IdentityTests(RasApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Login_ValidCredentials_Returns200WithAccessToken()
    {
        var response = await LoginAsync("employee@salto-demo.com", RasApiFactory.DemoPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var tokens = await response.Content.ReadFromJsonAsync<AccessTokenResponse>(Ct);
        Assert.False(string.IsNullOrEmpty(tokens?.AccessToken));
    }

    // One failed attempt, far from the lockout (5): the admin still logs in for the other tests.
    [Theory]
    [InlineData("admin@salto-demo.com", "Wrong123!", HttpStatusCode.Unauthorized)]
    [InlineData("former@salto-demo.com", RasApiFactory.DemoPassword, HttpStatusCode.Forbidden)]
    public async Task Login_Rejected_ReturnsStatus(string email, string password, HttpStatusCode expected)
    {
        var response = await LoginAsync(email, password);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_ValidRefreshToken_Returns200()
    {
        var tokens = await factory.LoginAsync("manager@salto-demo.com");
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/identity/refresh", new RefreshRequest(tokens.RefreshToken), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<HttpResponseMessage> LoginAsync(string email, string password)
    {
        using var client = factory.CreateClient();
        return await client.PostAsJsonAsync("/api/v1/identity/login", new LoginRequest(email, password), Ct);
    }
}
