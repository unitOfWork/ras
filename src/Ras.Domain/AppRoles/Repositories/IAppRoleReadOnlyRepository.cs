using Ras.Domain.AppRoles.Models;

namespace Ras.Domain.AppRoles.Repositories;

/// <summary>
/// Queries only: nothing is tracked, so nothing can be saved through it.
/// </summary>
public interface IAppRoleReadOnlyRepository
{
    // Tenant-scoped, with each role's doors: ids from another tenant are simply not returned.
    Task<IReadOnlyList<AppRole>> GetByIdsAsync(Guid tenantId, IReadOnlyCollection<Guid> ids, CancellationToken ct);

    // The tenant's roles with their doors, ordered by name.
    Task<IReadOnlyList<AppRole>> GetAllAsync(Guid tenantId, CancellationToken ct);

    Task<bool> NameExistsAsync(Guid tenantId, string name, CancellationToken ct);
}
