using Ras.Domain.AppRoles.Models;

namespace Ras.Domain.AppRoles.Repositories;

/// <summary>
/// AppRole Repository - with change tracking enabled
/// </summary>
public interface IAppRoleRepository : IAppRoleReadOnlyRepository
{
    Task<AppRole?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct);
    void Add(AppRole role);
}
