using Ras.Domain.AppRoles.Models;

namespace Ras.Domain.AppRoles.Repositories;

/// <summary>
/// AppRole ReadOnly Repository - no change tracking enabled
/// </summary>
public interface IAppRoleReadOnlyRepository
{
    Task<IReadOnlyList<AppRole>> GetByIdsAsync(Guid tenantId, IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<IReadOnlyList<AppRole>> GetAllAsync(Guid tenantId, CancellationToken ct);
    Task<bool> NameExistsAsync(Guid tenantId, string name, CancellationToken ct);
}
