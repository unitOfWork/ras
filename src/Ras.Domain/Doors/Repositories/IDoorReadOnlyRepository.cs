using Ras.Domain.Doors.Models;

namespace Ras.Domain.Doors.Repositories;

/// <summary>
/// Door ReadOnly Repository - no change tracking enabled
/// </summary>
public interface IDoorReadOnlyRepository
{
    Task<IReadOnlyList<Door>> GetOpenableByUserAsync(Guid tenantId, Guid userId, CancellationToken ct);
    Task<IReadOnlyList<Door>> GetAllAsync(Guid tenantId, CancellationToken ct);
    Task<bool> NameExistsAsync(Guid tenantId, string name, Guid? excludeDoorId, CancellationToken ct);
    Task<bool> LockIdExistsAsync(string lockId, Guid? excludeDoorId, CancellationToken ct);
}
