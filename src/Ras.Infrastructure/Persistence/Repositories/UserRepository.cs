using Microsoft.EntityFrameworkCore;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;

namespace Ras.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    // Read-only: login only checks the user's status, so nothing is tracked and app roles are not loaded.
    public Task<User?> GetByCredentialsIdAsync(Guid credentialsId, CancellationToken ct) =>
        dbContext.Set<User>().AsNoTracking().SingleOrDefaultAsync(user => user.Id == credentialsId, ct);
}
