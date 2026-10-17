using Ras.Domain.Doors.Models;

namespace Ras.Domain.Doors.Repositories;

/// <summary>
/// Loads <see cref="Door"/> aggregates. Methods are added per use case.
/// </summary>
public interface IDoorRepository : IDoorReadOnlyRepository
{
    // Tenant-scoped: a door of another tenant is simply not found (404). Deleted doors are returned; the domain rejects them.
    Task<Door?> GetByIdAsync(Guid tenantId, Guid doorId, CancellationToken ct);

    void Add(Door door);
}
