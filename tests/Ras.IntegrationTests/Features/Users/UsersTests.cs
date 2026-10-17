using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Ras.Api.Models;
using Ras.Application.Features.Identity.Models;
using Ras.Application.Features.Users.Models;
using Ras.Domain.Users.Models;
using Ras.IntegrationTests.Common;
using Xunit;

namespace Ras.IntegrationTests.Features.Users;

// Each test creates its own user: the seeded ones are shared with the other test classes.
public class UsersTests(RasApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_AsEmployee_Returns403()
    {
        using var employee = await factory.CreateClientAs("employee@salto-demo.com");

        var response = await employee.PostAsJsonAsync("/api/v1/users", NewUser(UniqueEmail()), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_Employee_Returns201AndTheUserCanLogIn()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var email = UniqueEmail();

        var response = await admin.PostAsJsonAsync("/api/v1/users", NewUser(email), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<UserDto>(Ct))!;
        Assert.Equal($"/api/v1/users/{created.Id}", response.Headers.Location?.ToString());
        using var newUser = await factory.CreateClientAs(email);
        var me = await newUser.GetFromJsonAsync<MeDto>("/api/v1/identity/me", Ct);
        Assert.Equal("Employee", me!.SystemRole);
    }

    [Fact]
    public async Task Create_DuplicateEmail_Returns409()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var request = NewUser(UniqueEmail());
        await admin.PostAsJsonAsync("/api/v1/users", request, Ct);

        var response = await admin.PostAsJsonAsync("/api/v1/users", request, Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Create_WeakPassword_Returns400UnderPassword()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");

        var response = await admin.PostAsJsonAsync("/api/v1/users", NewUser(UniqueEmail()) with { Password = "short" }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.Contains("password", problem!.Errors.Keys);
    }

    private static string UniqueEmail() => $"user-{Guid.CreateVersion7()}@salto-demo.com";

    // The demo password, so factory.LoginAsync / CreateClientAs work for the new user.
    private static CreateUserRequest NewUser(string email) => new(email, RasApiFactory.DemoPassword, "Test", "User", SystemRole.Employee);
}
