using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ras.Api.Models;
using Ras.Application.Common.Exceptions;
using Ras.Application.Features.Doors.Models;
using Ras.Domain.Doors.Models;
using Ras.Domain.Events.Models;
using Ras.Domain.Tenants.Models;
using Ras.Infrastructure.Persistence;
using Ras.Infrastructure.Persistence.Errors;
using Ras.IntegrationTests.Common;
using Xunit;

namespace Ras.IntegrationTests.Features.Doors;

// Each open test uses its own door, and only looks at events recorded since it started.
// Tests of one class run one at a time: the door Delete grants to Management never shows in GetMine.
public class DoorsTests(RasApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public Task Open_GrantedDoor_Returns200AndSavesGrantedEvent() =>
        AssertOpenAsync("employee@salto-demo.com", "Main entrance", HttpStatusCode.OK, EventOutcome.Granted);

    [Fact]
    public Task Open_DoorNotGranted_Returns403AndSavesDeniedEvent() =>
        AssertOpenAsync("employee@salto-demo.com", "Storage room", HttpStatusCode.Forbidden, EventOutcome.Denied);

    // The server room's lock is offline; the factory sets a 1 s lock timeout.
    [Fact]
    public Task Open_LockUnreachable_Returns503AndSavesFailedEvent() =>
        AssertOpenAsync("manager@salto-demo.com", "Server room", HttpStatusCode.ServiceUnavailable, EventOutcome.Failed);

    [Fact]
    public async Task Open_DoorOfAnotherTenant_Returns404WithoutEvent()
    {
        var now = DateTimeOffset.UtcNow;
        var otherTenant = Tenant.Create($"Other tenant {Guid.CreateVersion7()}", now);
        var theirDoor = Door.Create(otherTenant.Id, "Their entrance", now, "lock-theirs-01");
        await factory.QueryDbAsync(db =>
        {
            db.AddRange(otherTenant, theirDoor);
            return db.SaveChangesAsync(Ct);
        });

        var response = await OpenAsync("manager@salto-demo.com", theirDoor.Id);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.False(await factory.QueryDbAsync(db => db.Events.AnyAsync(accessEvent => accessEvent.DoorId == theirDoor.Id, Ct)));
    }

    [Theory]
    [InlineData("manager@salto-demo.com", new[] { "Main entrance", "Server room", "Storage room" })]
    [InlineData("admin@salto-demo.com", new string[0])]
    public async Task GetMine_ReturnsGrantedDoorsByName(string email, string[] expected)
    {
        using var client = await factory.CreateClientAs(email);

        var doors = await client.GetFromJsonAsync<List<MyDoorDto>>("/api/v1/doors/mine", Ct);

        Assert.Equal(expected, doors!.Select(door => door.Name));
    }

    [Fact]
    public async Task GetMine_WithoutToken_Returns401()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/doors/mine", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_AsAdmin_ReturnsTheTenantDoors()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");

        var doors = await admin.GetFromJsonAsync<List<DoorDto>>("/api/v1/doors", Ct);

        Assert.Subset(doors!.Select(door => door.Name).ToHashSet(), new HashSet<string> { "Main entrance", "Server room", "Storage room" });
    }

    [Fact]
    public async Task GetAll_AsEmployee_Returns403()
    {
        using var employee = await factory.CreateClientAs("employee@salto-demo.com");

        var response = await employee.GetAsync("/api/v1/doors", Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_AsAdmin_Returns201AndTheDoorIsListed()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");

        var created = await CreateDoorAsync(admin);

        var doors = await admin.GetFromJsonAsync<List<DoorDto>>("/api/v1/doors", Ct);
        Assert.Contains(doors!, door => door.Id == created.Id);
    }

    [Fact]
    public async Task Create_AsEmployee_Returns403()
    {
        using var employee = await factory.CreateClientAs("employee@salto-demo.com");

        var response = await employee.PostAsJsonAsync("/api/v1/doors", new CreateDoorRequest($"Door {Guid.CreateVersion7()}", null), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_DuplicateName_Returns409()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var created = await CreateDoorAsync(admin);

        var response = await admin.PostAsJsonAsync("/api/v1/doors", new CreateDoorRequest(created.Name, null), Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Update_Returns204AndTheNewNameAndLockAreListed()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var created = await CreateDoorAsync(admin);
        var request = new UpdateDoorRequest($"Door {Guid.CreateVersion7()}", $"lock-{Guid.CreateVersion7()}");

        var response = await admin.PutAsJsonAsync($"/api/v1/doors/{created.Id}", request, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var doors = await admin.GetFromJsonAsync<List<DoorDto>>("/api/v1/doors", Ct);
        var updated = doors!.Single(door => door.Id == created.Id);
        Assert.Equal((request.Name, request.LockId), (updated.Name, updated.LockId));
    }

    // The door's own name and lock don't count as taken.
    [Fact]
    public async Task Update_SentBackUnchanged_Returns204()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var created = await CreateDoorAsync(admin);
        var request = new UpdateDoorRequest(created.Name, $"lock-{Guid.CreateVersion7()}");
        await admin.PutAsJsonAsync($"/api/v1/doors/{created.Id}", request, Ct);

        var response = await admin.PutAsJsonAsync($"/api/v1/doors/{created.Id}", request, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Update_ToAnotherDoorsName_Returns409()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var first = await CreateDoorAsync(admin);
        var second = await CreateDoorAsync(admin);

        var response = await admin.PutAsJsonAsync($"/api/v1/doors/{second.Id}", new UpdateDoorRequest(first.Name, null), Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Update_LockInstalledOnAnotherDoor_Returns409()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var first = await CreateDoorAsync(admin);
        var second = await CreateDoorAsync(admin);
        var lockId = $"lock-{Guid.CreateVersion7()}";
        await admin.PutAsJsonAsync($"/api/v1/doors/{first.Id}", new UpdateDoorRequest(first.Name, lockId), Ct);

        var response = await admin.PutAsJsonAsync($"/api/v1/doors/{second.Id}", new UpdateDoorRequest(second.Name, lockId), Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Delete_Returns204_HidesTheDoorAndKeepsItsEvents()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var created = await CreateDoorAsync(admin);
        await admin.PutAsJsonAsync($"/api/v1/doors/{created.Id}", new UpdateDoorRequest(created.Name, $"lock-{Guid.CreateVersion7()}"), Ct);
        // Granted to the manager's role (no API for that yet) and opened once: it is in /mine and has an event.
        await factory.QueryDbAsync(async db =>
        {
            var management = await db.AppRoles.Include(role => role.Doors).SingleAsync(role => role.Name == "Management", Ct);
            management.AttachDoor(await db.Doors.SingleAsync(door => door.Id == created.Id, Ct));
            return await db.SaveChangesAsync(Ct);
        });
        Assert.Equal(HttpStatusCode.OK, (await OpenAsync("manager@salto-demo.com", created.Id)).StatusCode);

        var response = await admin.DeleteAsync($"/api/v1/doors/{created.Id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var doors = await admin.GetFromJsonAsync<List<DoorDto>>("/api/v1/doors", Ct);
        Assert.DoesNotContain(doors!, door => door.Id == created.Id);
        using var manager = await factory.CreateClientAs("manager@salto-demo.com");
        var mine = await manager.GetFromJsonAsync<List<MyDoorDto>>("/api/v1/doors/mine", Ct);
        Assert.DoesNotContain(mine!, door => door.Id == created.Id);
        Assert.True(await factory.QueryDbAsync(db => db.Events.AnyAsync(accessEvent => accessEvent.DoorId == created.Id, Ct)));
    }

    // Whichever request wins, the others get the clean 409: from the handler's check, or from the unique index if they
    // passed the check together.
    [Fact]
    public async Task Create_SameNameInParallel_OneIs201AndTheOthers409()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var request = new CreateDoorRequest($"Door {Guid.CreateVersion7()}", null);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => admin.PostAsJsonAsync("/api/v1/doors", request, Ct)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        foreach (var response in responses.Where(response => response.StatusCode != HttpStatusCode.Created))
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
            Assert.Equal("Door.NameTaken", problem.GetProperty("code").GetString());
        }
    }

    [Fact]
    public async Task Update_SameDoorInTwoContexts_SecondSaveThrowsConcurrencyConflict()
    {
        using var admin = await factory.CreateClientAs("admin@salto-demo.com");
        var created = await CreateDoorAsync(admin);
        using var firstScope = factory.Services.CreateScope();
        using var secondScope = factory.Services.CreateScope();
        var first = firstScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var second = secondScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var firstDoor = await first.Doors.SingleAsync(door => door.Id == created.Id, Ct);
        var secondDoor = await second.Doors.SingleAsync(door => door.Id == created.Id, Ct);
        firstDoor.Update($"Door {Guid.CreateVersion7()}", null, DateTimeOffset.UtcNow);
        await first.SaveChangesAsync(Ct);

        secondDoor.Update($"Door {Guid.CreateVersion7()}", null, DateTimeOffset.UtcNow);
        var conflict = await Assert.ThrowsAsync<ConflictException>(() => second.SaveChangesAsync(Ct));

        Assert.Equal(ConcurrencyErrors.Conflict, conflict.Error);
    }

    // A door with a unique name and no lock.
    private static async Task<DoorDto> CreateDoorAsync(HttpClient admin)
    {
        var response = await admin.PostAsJsonAsync("/api/v1/doors", new CreateDoorRequest($"Door {Guid.CreateVersion7()}", null), Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<DoorDto>(Ct))!;
        Assert.Equal($"/api/v1/doors/{created.Id}", response.Headers.Location?.ToString());
        return created;
    }

    private async Task AssertOpenAsync(string email, string doorName, HttpStatusCode status, EventOutcome outcome)
    {
        var doorId = await factory.QueryDbAsync(db => db.Doors.Where(door => door.Name == doorName).Select(door => door.Id).SingleAsync(Ct));
        // 1 ms of margin: PostgreSQL keeps microseconds, .NET has 100 ns ticks.
        var since = DateTimeOffset.UtcNow.AddMilliseconds(-1);

        var response = await OpenAsync(email, doorId);

        Assert.Equal(status, response.StatusCode);
        Assert.True(await factory.QueryDbAsync(db => db.Events.AnyAsync(
            accessEvent => accessEvent.DoorId == doorId && accessEvent.Outcome == outcome && accessEvent.OccurredAt >= since, Ct)));
    }

    private async Task<HttpResponseMessage> OpenAsync(string email, Guid doorId)
    {
        using var client = await factory.CreateClientAs(email);
        return await client.PostAsync($"/api/v1/doors/{doorId}/open", null, Ct);
    }
}
