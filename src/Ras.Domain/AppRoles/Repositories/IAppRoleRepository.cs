using Ras.Domain.AppRoles.Models;

namespace Ras.Domain.AppRoles.Repositories;

/// <summary>
/// Loads <see cref="AppRole"/> aggregates. Methods are added per use case.
/// </summary>
public interface IAppRoleRepository : IAppRoleReadOnlyRepository
{
    // Tenant-scoped, tracked, with its doors: a command can attach or detach doors and save.
    Task<AppRole?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct);

    void Add(AppRole role);
}
