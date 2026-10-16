using Ras.Domain.AppRoles.Models;

namespace Ras.Domain.AppRoles.Repositories;

/// <summary>
/// Loads <see cref="AppRole"/> aggregates. Methods are added per use case.
/// </summary>
public interface IAppRoleRepository
{
    // Tenant-scoped, with each role's doors: ids from another tenant are simply not returned.
    Task<IReadOnlyList<AppRole>> GetByIdsAsync(Guid tenantId, IReadOnlyCollection<Guid> ids, CancellationToken ct);
}
