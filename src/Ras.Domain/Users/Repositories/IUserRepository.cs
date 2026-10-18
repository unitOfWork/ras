using Ras.Domain.Users.Models;

namespace Ras.Domain.Users.Repositories;

/// <summary>
/// User Repository - with change tracking enabled
/// </summary>
public interface IUserRepository : IUserReadOnlyRepository
{
    Task<User?> GetByCredentialsIdAsync(Guid credentialsId, CancellationToken ct);
    Task<User?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct);
    void Add(User user);
}
