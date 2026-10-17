using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Ras.Application.Common.Models;
using Ras.Application.Features.Events.Models;
using Ras.Domain.Doors.Models;
using Ras.Domain.Events.Models;
using Ras.Domain.Tenants.Models;
using Ras.Domain.Users.Models;
using Ras.IntegrationTests.Common;
using Xunit;

namespace Ras.IntegrationTests.Features.Events;

// Other tests keep adding events to the demo tenant: only lists filtered on a door created here are compared exactly.
// Events are inserted directly, to choose their times.
public class EventsTests(RasApiFactory factory)
{
    private const string AdminEmail = "admin@salto-demo.com";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetHistory_AsEmployee_Returns403()
    {
        using var employee = await factory.CreateClientAs("employee@salto-demo.com");

        var response = await employee.GetAsync("/api/v1/events", Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetHistory_NeverListsAnotherTenantsEvents()
    {
        var theirEvent = await ArrangeOtherTenantEventAsync();
        using var admin = await factory.CreateClientAs(AdminEmail);

        var page = await GetPageAsync(admin, $"from={Time(theirEvent.OccurredAt.AddSeconds(-1))}&to={Time(theirEvent.OccurredAt.AddSeconds(1))}&limit=100");

        Assert.DoesNotContain(page.Items, item => item.Id == theirEvent.Id);
    }

    [Fact]
    public async Task GetHistory_PagedWithNextCursor_NewestFirstWithoutOverlap()
    {
        using var admin = await factory.CreateClientAs(AdminEmail);

        var first = await GetPageAsync(admin, "limit=2");
        var second = await GetPageAsync(admin, $"limit=2&cursor={first.NextCursor}");

        var items = first.Items.Concat(second.Items).ToList();
        Assert.Equal(4, items.Count);
        Assert.Equal(items.OrderByDescending(item => item.OccurredAt).Select(item => item.OccurredAt), items.Select(item => item.OccurredAt));
        Assert.Equal(items.Count, items.Select(item => item.Id).Distinct().Count());
    }

    [Fact]
    public async Task GetHistory_ByDoor_ReturnsOnlyItsEventsNewestFirst()
    {
        var (door, events) = await ArrangeDoorAsync(EventOutcome.Granted, EventOutcome.Denied, EventOutcome.Granted);
        using var admin = await factory.CreateClientAs(AdminEmail);

        var page = await GetPageAsync(admin, $"doorId={door.Id}");

        Assert.Equal(events.AsEnumerable().Reverse().Select(accessEvent => accessEvent.Id), page.Items.Select(item => item.Id));
        Assert.Null(page.NextCursor);
    }

    [Fact]
    public async Task GetHistory_ByDoorPagedWithNextCursor_ContinuesWhereThePreviousPageEnded()
    {
        var (door, events) = await ArrangeDoorAsync(EventOutcome.Granted, EventOutcome.Granted, EventOutcome.Granted);
        using var admin = await factory.CreateClientAs(AdminEmail);

        var first = await GetPageAsync(admin, $"doorId={door.Id}&limit=2");
        var second = await GetPageAsync(admin, $"doorId={door.Id}&limit=2&cursor={first.NextCursor}");

        Assert.Equal([events[2].Id, events[1].Id], first.Items.Select(item => item.Id));
        Assert.Equal([events[0].Id], second.Items.Select(item => item.Id));
        Assert.Null(second.NextCursor);
    }

    [Fact]
    public async Task GetHistory_DeletedDoor_StillListsItsEventsWithTheDoorName()
    {
        var (door, _) = await ArrangeDoorAsync(EventOutcome.Granted);
        using var admin = await factory.CreateClientAs(AdminEmail);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/doors/{door.Id}", Ct)).StatusCode);

        var page = await GetPageAsync(admin, $"doorId={door.Id}");

        Assert.Equal(door.Name, Assert.Single(page.Items).DoorName);
    }

    [Fact]
    public async Task GetHistory_ByOutcome_ReturnsOnlyThatOutcome()
    {
        var (door, events) = await ArrangeDoorAsync(EventOutcome.Granted, EventOutcome.Failed, EventOutcome.Denied);
        using var admin = await factory.CreateClientAs(AdminEmail);

        var mine = await GetPageAsync(admin, $"doorId={door.Id}&outcome=failed");
        var all = await GetPageAsync(admin, "outcome=Failed");

        Assert.Equal(events[1].Id, Assert.Single(mine.Items).Id);
        Assert.All(all.Items, item => Assert.Equal("Failed", item.Outcome));
    }

    [Fact]
    public async Task GetHistory_FromTo_IncludesFromAndExcludesTo()
    {
        var (_, events) = await ArrangeDoorAsync(EventOutcome.Granted, EventOutcome.Granted, EventOutcome.Granted);
        using var admin = await factory.CreateClientAs(AdminEmail);

        var page = await GetPageAsync(admin, $"from={Time(events[0].OccurredAt)}&to={Time(events[2].OccurredAt)}&limit=100");

        Assert.Contains(page.Items, item => item.Id == events[0].Id);
        Assert.Contains(page.Items, item => item.Id == events[1].Id);
        Assert.DoesNotContain(page.Items, item => item.Id == events[2].Id);
    }

    [Fact]
    public async Task GetHistory_ToBeforeFrom_Returns400UnderTo()
    {
        var now = DateTimeOffset.UtcNow;

        await AssertValidationErrorAsync($"from={Time(now)}&to={Time(now.AddHours(-1))}", "to");
    }

    [Fact]
    public async Task GetHistory_GarbageCursor_Returns400UnderCursor() =>
        await AssertValidationErrorAsync("cursor=not-a-cursor", "cursor");

    [Fact]
    public async Task GetHistory_DoorOfAnotherTenant_Returns200WithEmptyList()
    {
        var theirEvent = await ArrangeOtherTenantEventAsync();
        using var admin = await factory.CreateClientAs(AdminEmail);

        var page = await GetPageAsync(admin, $"doorId={theirEvent.DoorId}");

        Assert.Empty(page.Items);
    }

    private async Task AssertValidationErrorAsync(string query, string key)
    {
        using var admin = await factory.CreateClientAs(AdminEmail);

        var response = await admin.GetAsync($"/api/v1/events?{query}", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.True(problem.GetProperty("errors").TryGetProperty(key, out _));
    }

    private static async Task<PagedResult<EventHistoryItem>> GetPageAsync(HttpClient admin, string query) =>
        (await admin.GetFromJsonAsync<PagedResult<EventHistoryItem>>($"/api/v1/events?{query}", Ct))!;

    // ISO 8601 with its "+00:00" offset, escaped for the query string.
    private static string Time(DateTimeOffset time) => Uri.EscapeDataString(time.ToString("O", CultureInfo.InvariantCulture));

    // A demo-tenant door with one event per outcome, by the employee, one second apart (oldest first), an hour ago in whole
    // seconds: distinct times that PostgreSQL stores exactly.
    private Task<(Door Door, AccessEvent[] Events)> ArrangeDoorAsync(params EventOutcome[] outcomes) => factory.QueryDbAsync(async db =>
    {
        var employeeId = await db.Users.Where(credentials => credentials.NormalizedEmail == "EMPLOYEE@SALTO-DEMO.COM").Select(credentials => credentials.Id).SingleAsync(Ct);
        var tenantId = await db.Set<User>().Where(user => user.Id == employeeId).Select(user => user.TenantId).SingleAsync(Ct);
        var now = DateTimeOffset.UtcNow;
        var start = new DateTimeOffset(now.Ticks - (now.Ticks % TimeSpan.TicksPerSecond), TimeSpan.Zero).AddHours(-1);

        var door = Door.Create(tenantId, $"Door {Guid.CreateVersion7()}", now);
        var events = outcomes.Select((outcome, index) => Create(outcome, tenantId, door.Id, employeeId, start.AddSeconds(index))).ToArray();
        db.Add(door);
        db.AddRange(events);
        await db.SaveChangesAsync(Ct);
        return (door, events);
    });

    private Task<AccessEvent> ArrangeOtherTenantEventAsync() => factory.QueryDbAsync(async db =>
    {
        var now = DateTimeOffset.UtcNow;
        var tenant = Tenant.Create($"Other tenant {Guid.CreateVersion7()}", now);
        var door = Door.Create(tenant.Id, "Their entrance", now);
        var user = User.Create(tenant.Id, "Olga", "Other", SystemRole.Employee, now);
        var accessEvent = AccessEvent.Granted(tenant.Id, door.Id, user.Id, now);
        db.AddRange(tenant, door, user, accessEvent);
        await db.SaveChangesAsync(Ct);
        return accessEvent;
    });

    private static AccessEvent Create(EventOutcome outcome, Guid tenantId, Guid doorId, Guid userId, DateTimeOffset occurredAt) => outcome switch
    {
        EventOutcome.Granted => AccessEvent.Granted(tenantId, doorId, userId, occurredAt),
        EventOutcome.Denied => AccessEvent.Denied(tenantId, doorId, userId, occurredAt),
        _ => AccessEvent.Failed(tenantId, doorId, userId, occurredAt),
    };
}
