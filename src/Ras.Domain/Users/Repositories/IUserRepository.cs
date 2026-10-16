using Ras.Domain.Users.Models;

namespace Ras.Domain.Users.Repositories;

/// <summary>
/// Loads and stores <see cref="User"/> aggregates. Methods are added per use case.
/// </summary>
public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
