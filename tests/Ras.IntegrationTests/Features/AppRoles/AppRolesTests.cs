using System.Net;
using System.Net.Http.Json;
using Ras.Api.Models;
using Ras.Application.Features.AppRoles.Models;
using Ras.Application.Features.Doors.Models;
using Ras.Domain.Doors.Models;
using Ras.Domain.Tenants.Models;
using Ras.IntegrationTests.Common;
using Xunit;

namespace Ras.IntegrationTests.Features.AppRoles;

// Each test creates its own roles and doors: the seeded ones are shared with DoorsTests.
public class AppRolesTests(RasApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetAll_AsAdmin_ReturnsTheTenantRoles()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");

        var roles = await admin.GetFromJsonAsync<List<AppRoleDto>>("/api/v1/app-roles", Ct);

        Assert.Subset(roles!.Select(role => role.Name).ToHashSet(), new HashSet<string> { "Management", "Staff" });
    }

    [Fact]
    public async Task GetAll_AsEmployee_Returns403()
    {
        using var employee = await factory.CreateClientAs("employee@salto-demo.com");

        var response = await employee.GetAsync("/api/v1/app-roles", Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_AsEmployee_Returns403()
    {
        using var employee = await factory.CreateClientAs("employee@salto-demo.com");

        var response = await employee.PostAsJsonAsync("/api/v1/app-roles", new CreateAppRoleRequest(UniqueName(), null, []), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithADoor_Returns201AndTheRoleIsListedWithIt()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var doorId = await CreateDoorAsync(admin);

        var response = await admin.PostAsJsonAsync("/api/v1/app-roles", new CreateAppRoleRequest(UniqueName(), null, [doorId]), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<AppRoleDto>(Ct))!;
        Assert.Equal($"/api/v1/app-roles/{created.Id}", response.Headers.Location?.ToString());
        var roles = await admin.GetFromJsonAsync<List<AppRoleDto>>("/api/v1/app-roles", Ct);
        Assert.Equal([doorId], roles!.Single(role => role.Id == created.Id).DoorIds);
    }

    [Fact]
    public async Task Create_DuplicateName_Returns409()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var request = new CreateAppRoleRequest(UniqueName(), null, []);
        await admin.PostAsJsonAsync("/api/v1/app-roles", request, Ct);

        var response = await admin.PostAsJsonAsync("/api/v1/app-roles", request, Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithAnotherCompanysDoor_Returns404AndSavesNothing()
    {
        var now = DateTimeOffset.UtcNow;
        var otherTenant = Tenant.Create($"Other tenant {Guid.CreateVersion7()}", now);
        var theirDoor = Door.Create(otherTenant.Id, "Their entrance", now);
        await factory.QueryDbAsync(db =>
        {
            db.AddRange(otherTenant, theirDoor);
            return db.SaveChangesAsync(Ct);
        });
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var name = UniqueName();

        var response = await admin.PostAsJsonAsync("/api/v1/app-roles", new CreateAppRoleRequest(name, null, [theirDoor.Id]), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var roles = await admin.GetFromJsonAsync<List<AppRoleDto>>("/api/v1/app-roles", Ct);
        Assert.DoesNotContain(roles!, role => role.Name == name);
    }

    private static string UniqueName() => $"Role {Guid.CreateVersion7()}";

    private static async Task<Guid> CreateDoorAsync(HttpClient admin)
    {
        var response = await admin.PostAsJsonAsync("/api/v1/doors", new CreateDoorRequest($"Door {Guid.CreateVersion7()}", null), Ct);
        return (await response.Content.ReadFromJsonAsync<DoorDto>(Ct))!.Id;
    }
}
