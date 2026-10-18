using Ras.Domain.Users.Models;

namespace Ras.Domain.Users.Repositories;

/// <summary>
/// User ReadOnly Repository - no change tracking enabled
/// </summary>
public interface IUserReadOnlyRepository
{
    Task<IReadOnlyList<UserDetails>> GetAllAsync(Guid tenantId, CancellationToken ct);
}
