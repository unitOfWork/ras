using Ras.Application.Features.Events.Models;

namespace Ras.Application.Features.Events.Ports;

/// <summary>
/// Reads the event history straight into its response shape: a read model, not an aggregate, so it is not a domain repository.
/// </summary>
public interface IEventHistoryReader
{
    /// <summary>
    /// Up to <paramref name="limit"/> events of the tenant, newest first (occurred_at, then id), strictly older than
    /// <paramref name="after"/> when given. Events of deleted doors are included.
    /// </summary>
    Task<IReadOnlyList<EventHistoryItem>> GetPageAsync(Guid tenantId, EventHistoryFilter filter, (DateTimeOffset OccurredAt, Guid Id)? after, int limit, CancellationToken ct);
}
