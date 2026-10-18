using Ras.Domain.Doors.Models;

namespace Ras.Domain.Doors.Repositories;

/// <summary>
/// Door Repository - with change tracking enabled
/// </summary>
public interface IDoorRepository : IDoorReadOnlyRepository
{
    Task<Door?> GetByIdAsync(Guid tenantId, Guid doorId, CancellationToken ct);
    Task<IReadOnlyList<Door>> GetByIdsAsync(Guid tenantId, IReadOnlyCollection<Guid> ids, CancellationToken ct);
    void Add(Door door);
}
