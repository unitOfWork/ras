using Ras.Domain.Users.Models;

namespace Ras.Domain.Users.Repositories;

/// <summary>
/// Loads <see cref="User"/> aggregates. Methods are added per use case.
/// </summary>
public interface IUserRepository
{
    // Not tenant-scoped, on purpose: login/refresh only; no tenant is known yet and
    // the id comes from credentials the caller just proved.
    Task<User?> GetByCredentialsIdAsync(Guid credentialsId, CancellationToken ct);

    // Tenant-scoped: a user of another tenant is simply not found (404).
    Task<User?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct);

    void Add(User user);
}
