using Ras.Domain.Events.Models;

namespace Ras.Domain.Events.Repositories;

/// <summary>
/// AccessEvent ReadOnly Repository - no change tracking enabled
/// </summary>
public interface IAccessEventReadOnlyRepository
{
    Task<IReadOnlyList<AccessEventDetails>> GetEventHistoryPageAsync(
        Guid tenantId, EventHistoryFilter filter, (DateTimeOffset OccurredAt, Guid Id)? after, int limit, CancellationToken ct);
}
