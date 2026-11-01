using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Ras.Api.Models;
using Ras.Application.Common.Models;
using Ras.Application.Features.AppRoles.Models;
using Ras.Application.Features.Doors.Models;
using Ras.Application.Features.Users.Models;
using Ras.Domain.Tenants.Models;
using Ras.Domain.Users.Models;
using Ras.Infrastructure.Identity.Credentials;
using Ras.IntegrationTests.Common;
using Xunit;

namespace Ras.IntegrationTests.Features.Users;

// Each test creates its own user: the seeded ones are shared with the other test classes.
public class UsersTests(RasApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetAll_AsEmployee_Returns403()
    {
        using var employee = await factory.CreateClientAs("employee@salto-demo.com");

        var response = await employee.GetAsync("/api/v1/users", Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // Eli Employee, Finn Former, Mia Manager: by last name. Other tests add users, so only these are checked.
    [Fact]
    public async Task GetAll_AsAdmin_ListsTheCompanysUsersByNameWithEmailsDeactivatedIncluded()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");

        var users = (await admin.GetFromJsonAsync<PagedResult<UserDto>>("/api/v1/users?limit=100", Ct))!.Items.ToList();

        var employee = users.FindIndex(user => user.Email == "employee@salto-demo.com");
        var former = users.FindIndex(user => user.Email == "former@salto-demo.com");
        var manager = users.FindIndex(user => user.Email == "manager@salto-demo.com");
        Assert.True(employee >= 0 && employee < former && former < manager);
        Assert.Equal("Deactivated", users[former].Status);
    }

    [Fact]
    public async Task GetAll_PagedWithNextCursor_ByNameWithoutOverlap()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");

        var first = (await admin.GetFromJsonAsync<PagedResult<UserDto>>("/api/v1/users?limit=2", Ct))!;
        var second = (await admin.GetFromJsonAsync<PagedResult<UserDto>>($"/api/v1/users?limit=2&cursor={first.NextCursor}", Ct))!;

        var items = first.Items.Concat(second.Items).ToList();
        Assert.Equal(4, items.Count);
        Assert.Equal(items.OrderBy(user => user.LastName, StringComparer.Ordinal).ThenBy(user => user.FirstName, StringComparer.Ordinal).Select(user => user.Id), items.Select(user => user.Id));
        Assert.Equal(items.Count, items.Select(user => user.Id).Distinct().Count());
    }

    [Fact]
    public async Task GetAll_NeverListsAUserOfAnotherCompany()
    {
        // With credentials, so only the tenant filter can keep them out.
        var now = DateTimeOffset.UtcNow;
        var tenant = Tenant.Create($"Other tenant {Guid.CreateVersion7()}", now);
        var theirUser = User.Create(tenant.Id, "Olga", "Other", SystemRole.Employee, now);
        var email = UniqueEmail();
        var credentials = new UserCredentials
        {
            Id = theirUser.Id,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            SecurityStamp = Guid.NewGuid().ToString(),
        };
        await factory.QueryDbAsync(db =>
        {
            db.AddRange(tenant, theirUser, credentials);
            return db.SaveChangesAsync(Ct);
        });
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");

        var users = await admin.GetFromJsonAsync<PagedResult<UserDto>>("/api/v1/users?limit=100", Ct);

        Assert.DoesNotContain(users!.Items, user => user.Id == theirUser.Id);
    }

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
        var profile = await newUser.GetFromJsonAsync<MyProfileDto>("/api/v1/users/me", Ct);
        Assert.Equal("Employee", profile!.SystemRole);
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

    [Fact]
    public async Task AttachRole_UserCanThenOpenTheRolesDoor()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var (userId, email) = await CreateUserAsync(admin);
        var doorId = await CreateDoorAsync(admin);
        var roleId = await CreateRoleAsync(admin, doorId);

        var response = await admin.PutAsync($"/api/v1/users/{userId}/app-roles/{roleId}", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var user = await factory.CreateClientAs(email);
        var opened = await user.PostAsync($"/api/v1/doors/{doorId}/open", null, Ct);
        Assert.Equal(HttpStatusCode.OK, opened.StatusCode);
    }

    [Fact]
    public async Task DetachRole_TheSameTokenCanNoLongerOpenTheDoor()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var (userId, email) = await CreateUserAsync(admin);
        var doorId = await CreateDoorAsync(admin);
        var roleId = await CreateRoleAsync(admin, doorId);
        await admin.PutAsync($"/api/v1/users/{userId}/app-roles/{roleId}", null, Ct);
        // One login: every request below uses this same access token.
        using var user = await factory.CreateClientAs(email);
        Assert.Equal(HttpStatusCode.OK, (await user.PostAsync($"/api/v1/doors/{doorId}/open", null, Ct)).StatusCode);

        var response = await admin.DeleteAsync($"/api/v1/users/{userId}/app-roles/{roleId}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var opened = await user.PostAsync($"/api/v1/doors/{doorId}/open", null, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, opened.StatusCode);
    }

    [Fact]
    public async Task Deactivate_UserCanNoLongerLogInNorOpenWithTheOldToken()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var (userId, email) = await CreateUserAsync(admin);
        var doorId = await CreateDoorAsync(admin);
        await admin.PutAsync($"/api/v1/users/{userId}/app-roles/{await CreateRoleAsync(admin, doorId)}", null, Ct);
        // Logged in before the deactivation.
        using var user = await factory.CreateClientAs(email);

        var response = await admin.PostAsync($"/api/v1/users/{userId}/deactivate", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var anonymous = factory.CreateClient();
        var login = await anonymous.PostAsJsonAsync("/api/v1/identity/login", new LoginRequest(email, RasApiFactory.DemoPassword), Ct);
        Assert.Equal(HttpStatusCode.Forbidden, login.StatusCode);
        var opened = await user.PostAsync($"/api/v1/doors/{doorId}/open", null, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, opened.StatusCode);
    }

    // Checked before anything changes, so the seeded admin stays active.
    [Fact]
    public async Task Deactivate_Yourself_Returns409()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var profile = await admin.GetFromJsonAsync<MyProfileDto>("/api/v1/users/me", Ct);

        var response = await admin.PostAsync($"/api/v1/users/{profile!.Id}/deactivate", null, Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private static async Task<(Guid Id, string Email)> CreateUserAsync(HttpClient admin)
    {
        var email = UniqueEmail();
        var response = await admin.PostAsJsonAsync("/api/v1/users", NewUser(email), Ct);
        return ((await response.Content.ReadFromJsonAsync<UserDto>(Ct))!.Id, email);
    }

    // With a lock, so it can be opened.
    private static async Task<Guid> CreateDoorAsync(HttpClient admin)
    {
        var request = new CreateDoorRequest($"Door {Guid.CreateVersion7()}", $"lock-{Guid.CreateVersion7()}");
        var response = await admin.PostAsJsonAsync("/api/v1/doors", request, Ct);
        return (await response.Content.ReadFromJsonAsync<DoorDto>(Ct))!.Id;
    }

    private static async Task<Guid> CreateRoleAsync(HttpClient admin, Guid doorId)
    {
        var response = await admin.PostAsJsonAsync("/api/v1/app-roles", new CreateAppRoleRequest($"Role {Guid.CreateVersion7()}", null, [doorId]), Ct);
        return (await response.Content.ReadFromJsonAsync<AppRoleDto>(Ct))!.Id;
    }

    private static string UniqueEmail() => $"user-{Guid.CreateVersion7()}@salto-demo.com";

    // The demo password, so factory.LoginAsync / CreateClientAs work for the new user.
    private static CreateUserRequest NewUser(string email) => new(email, RasApiFactory.DemoPassword, "Test", "User", SystemRole.Employee);
}
