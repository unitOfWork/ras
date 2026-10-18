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

    // users ⋈ user_credentials (1:1 on id); every user has credentials, so the inner join drops no one.
    public async Task<IReadOnlyList<UserDetails>> GetAllAsync(Guid tenantId, CancellationToken ct) =>
        await (
            from user in dbContext.Set<User>().AsNoTracking()
            join credentials in dbContext.Users on user.Id equals credentials.Id
            where user.TenantId == tenantId
            orderby user.LastName, user.FirstName
            select new UserDetails(
                user.Id, credentials.Email!, user.FirstName, user.LastName, user.SystemRole, user.Status,
                user.AppRoles.Select(appRole => appRole.AppRoleId).ToList(), user.CreatedAt))
            .ToListAsync(ct);

    public void Add(User user) => dbContext.Set<User>().Add(user);
}
