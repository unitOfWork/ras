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

    // Live doors only: a deleted door frees its name.
    Task<bool> NameExistsAsync(Guid tenantId, string name, Guid? excludeDoorId, CancellationToken ct);

    // Every tenant, deleted doors included: a lock is installed on at most one door.
    Task<bool> LockIdExistsAsync(string lockId, Guid? excludeDoorId, CancellationToken ct);
}
