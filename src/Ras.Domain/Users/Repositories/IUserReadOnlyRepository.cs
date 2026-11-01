using Ras.Domain.Users.Models;

namespace Ras.Domain.Users.Repositories;

/// <summary>
/// User ReadOnly Repository - no change tracking enabled
/// </summary>
public interface IUserReadOnlyRepository
{
    Task<IReadOnlyList<UserDetails>> GetPageAsync(Guid tenantId, (string LastName, string FirstName, Guid Id)? after, int limit, CancellationToken ct);
}
