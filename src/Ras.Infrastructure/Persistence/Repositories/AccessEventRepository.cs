using Microsoft.EntityFrameworkCore;
using Ras.Domain.Events.Models;
using Ras.Domain.Events.Repositories;

namespace Ras.Infrastructure.Persistence.Repositories;

internal sealed class AccessEventRepository(AppDbContext dbContext) : IAccessEventRepository
{
    public void Add(AccessEvent accessEvent) => dbContext.Events.Add(accessEvent);

    public async Task<IReadOnlyList<AccessEventDetails>> GetEventHistoryPageAsync(
        Guid tenantId, EventHistoryFilter filter, (DateTimeOffset OccurredAt, Guid Id)? after, int limit, CancellationToken ct)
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

        if (after is { } position)
        {
            var afterAt = position.OccurredAt.ToUniversalTime();
            var afterId = position.Id;
            events = events.Where(accessEvent =>
                EF.Functions.LessThan(ValueTuple.Create(accessEvent.OccurredAt, accessEvent.Id), ValueTuple.Create(afterAt, afterId)));
        }

        return await events
            .Join(dbContext.Doors.IgnoreQueryFilters(),          // deleted doors ignored 
                accessEvent => accessEvent.DoorId,
                door => door.Id,
                (accessEvent, door) => new { accessEvent, door })
            .Join(dbContext.AppUsers,
                row => row.accessEvent.UserId,
                user => user.Id,
                (row, user) => new { row.accessEvent, row.door, user })
            .OrderByDescending(row => row.accessEvent.OccurredAt)
            .ThenByDescending(row => row.accessEvent.Id)
            .Select(row => new AccessEventDetails(
                row.accessEvent.Id, row.accessEvent.OccurredAt, row.accessEvent.Outcome,
                row.door.Id, row.door.Name, row.user.Id, row.user.FirstName, row.user.LastName))
            .Take(limit)
            .ToListAsync(ct);
    }
}
