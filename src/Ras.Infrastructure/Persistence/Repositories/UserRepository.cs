using Microsoft.EntityFrameworkCore;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;

namespace Ras.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    // Read-only: login only checks the user's status, so nothing is tracked and app roles are not loaded.
    public Task<User?> GetByCredentialsIdAsync(Guid credentialsId, CancellationToken ct) =>
        dbContext.Set<User>().AsNoTracking().SingleOrDefaultAsync(user => user.Id == credentialsId, ct);

    // The whole aggregate, tracked, so a command can change and save it.
    public Task<User?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct) =>
        dbContext.Set<User>().Include(user => user.AppRoles).SingleOrDefaultAsync(user => user.TenantId == tenantId && user.Id == id, ct);

    public void Add(User user) => dbContext.Set<User>().Add(user);
}
