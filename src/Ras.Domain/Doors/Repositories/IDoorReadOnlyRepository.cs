using Ras.Domain.Doors.Models;

namespace Ras.Domain.Doors.Repositories;

/// <summary>
/// Queries only: nothing is tracked, so nothing can be saved through it.
/// </summary>
public interface IDoorReadOnlyRepository
{
    // The tenant's live (not deleted) doors granted by at least one of the user's app roles, ordered by name.
    Task<IReadOnlyList<Door>> GetOpenableByUserAsync(Guid tenantId, Guid userId, CancellationToken ct);

    // The tenant's live doors, ordered by name.
    Task<IReadOnlyList<Door>> GetAllAsync(Guid tenantId, CancellationToken ct);
}
