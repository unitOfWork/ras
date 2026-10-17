using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Ras.Api.Models;
using Ras.Application.Features.AppRoles.Models;
using Ras.Application.Features.Doors.Models;
using Ras.Domain.Doors.Models;
using Ras.Domain.Events.Models;
using Ras.Domain.Tenants.Models;
using Ras.Domain.Users.Models;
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
    public async Task Create_WithoutDoorIds_Returns201WithNoDoors()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");

        var response = await admin.PostAsJsonAsync("/api/v1/app-roles", new { name = UniqueName() }, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<AppRoleDto>(Ct);
        Assert.Empty(created!.DoorIds);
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

    [Fact]
    public async Task AttachDoor_MemberCanThenOpenIt()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var doorId = await CreateDoorAsync(admin, lockId: $"lock-{Guid.CreateVersion7()}");
        var roleId = await CreateRoleAsync(admin, []);
        await AttachToEmployeeAsync(roleId);

        var response = await admin.PutAsync($"/api/v1/app-roles/{roleId}/doors/{doorId}", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var employee = await factory.CreateClientAs("employee@salto-demo.com");
        var opened = await employee.PostAsync($"/api/v1/doors/{doorId}/open", null, Ct);
        Assert.Equal(HttpStatusCode.OK, opened.StatusCode);
    }

    [Fact]
    public async Task DetachDoor_MemberCanNoLongerOpenItAndTheAttemptIsDenied()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var doorId = await CreateDoorAsync(admin, lockId: $"lock-{Guid.CreateVersion7()}");
        var roleId = await CreateRoleAsync(admin, [doorId]);
        await AttachToEmployeeAsync(roleId);
        using var employee = await factory.CreateClientAs("employee@salto-demo.com");
        Assert.Equal(HttpStatusCode.OK, (await employee.PostAsync($"/api/v1/doors/{doorId}/open", null, Ct)).StatusCode);

        var response = await admin.DeleteAsync($"/api/v1/app-roles/{roleId}/doors/{doorId}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var opened = await employee.PostAsync($"/api/v1/doors/{doorId}/open", null, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, opened.StatusCode);
        Assert.True(await factory.QueryDbAsync(db => db.Events.AnyAsync(
            accessEvent => accessEvent.DoorId == doorId && accessEvent.Outcome == EventOutcome.Denied, Ct)));
    }

    private static string UniqueName() => $"Role {Guid.CreateVersion7()}";

    private static async Task<Guid> CreateDoorAsync(HttpClient admin, string? lockId = null)
    {
        var response = await admin.PostAsJsonAsync("/api/v1/doors", new CreateDoorRequest($"Door {Guid.CreateVersion7()}", lockId), Ct);
        return (await response.Content.ReadFromJsonAsync<DoorDto>(Ct))!.Id;
    }

    private static async Task<Guid> CreateRoleAsync(HttpClient admin, IReadOnlyList<Guid> doorIds)
    {
        var response = await admin.PostAsJsonAsync("/api/v1/app-roles", new CreateAppRoleRequest(UniqueName(), null, doorIds), Ct);
        return (await response.Content.ReadFromJsonAsync<AppRoleDto>(Ct))!.Id;
    }

    // Attached directly in the database, so these tests don't depend on the users API. The role only grants doors created by the test, so other tests don't see it.
    private Task<int> AttachToEmployeeAsync(Guid roleId) => factory.QueryDbAsync(async db =>
    {
        var employeeId = await db.Users.Where(credentials => credentials.NormalizedEmail == "EMPLOYEE@SALTO-DEMO.COM").Select(credentials => credentials.Id).SingleAsync(Ct);
        var employee = await db.Set<User>().Include(user => user.AppRoles).SingleAsync(user => user.Id == employeeId, Ct);
        employee.AttachRole(await db.AppRoles.SingleAsync(role => role.Id == roleId, Ct));
        return await db.SaveChangesAsync(Ct);
    });
}
