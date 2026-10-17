using Microsoft.EntityFrameworkCore;
using Ras.Application.Features.Events.Models;
using Ras.Application.Features.Events.Ports;
using Ras.Domain.Users.Models;

namespace Ras.Infrastructure.Persistence.Readers;

internal sealed class EventHistoryReader(AppDbContext dbContext) : IEventHistoryReader
{
    public async Task<IReadOnlyList<EventHistoryItem>> GetPageAsync(Guid tenantId, EventHistoryFilter filter, (DateTimeOffset OccurredAt, Guid Id)? after, int limit, CancellationToken ct)
    {
        var events = dbContext.Events.AsNoTracking().Where(accessEvent => accessEvent.TenantId == tenantId);

        if (filter.DoorId is { } doorId)
        {
            events = events.Where(accessEvent => accessEvent.DoorId == doorId);
        }

        if (filter.UserId is { } userId)
        {
            events = events.Where(accessEvent => accessEvent.UserId == userId);
        }

        if (filter.Outcome is { } outcome)
        {
            events = events.Where(accessEvent => accessEvent.Outcome == outcome);
        }

        // Npgsql writes only UTC DateTimeOffsets to timestamptz.
        if (filter.From is { } from)
        {
            var fromUtc = from.ToUniversalTime();
            events = events.Where(accessEvent => accessEvent.OccurredAt >= fromUtc);
        }

        if (filter.To is { } to)
        {
            var toUtc = to.ToUniversalTime();
            events = events.Where(accessEvent => accessEvent.OccurredAt < toUtc);
        }

        // A row comparison, (occurred_at, id) < (@t, @id), so the order and the cursor agree on ties of occurred_at.
        if (after is { } position)
        {
            var afterAt = position.OccurredAt.ToUniversalTime();
            var afterId = position.Id;
            events = events.Where(accessEvent =>
                EF.Functions.LessThan(ValueTuple.Create(accessEvent.OccurredAt, accessEvent.Id), ValueTuple.Create(afterAt, afterId)));
        }

        // Past the query filter on doors: a deleted door keeps its history.
        return await (
            from accessEvent in events
            join door in dbContext.Doors.IgnoreQueryFilters() on accessEvent.DoorId equals door.Id
            join user in dbContext.Set<User>() on accessEvent.UserId equals user.Id
            orderby accessEvent.OccurredAt descending, accessEvent.Id descending
            select new EventHistoryItem(
                accessEvent.Id, accessEvent.OccurredAt, accessEvent.Outcome.ToString(), door.Id, door.Name, user.Id, user.FirstName, user.LastName))
            .Take(limit)
            .ToListAsync(ct);
    }
}
