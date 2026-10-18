using Microsoft.EntityFrameworkCore;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;

namespace Ras.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByCredentialsIdAsync(Guid credentialsId, CancellationToken ct) =>
        dbContext.AppUsers.AsNoTracking().SingleOrDefaultAsync(user => user.Id == credentialsId, ct);

    public Task<User?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct) =>
        dbContext.AppUsers.Include(user => user.AppRoles).SingleOrDefaultAsync(user => user.TenantId == tenantId && user.Id == id, ct);

    public async Task<IReadOnlyList<UserDetails>> GetAllAsync(Guid tenantId, CancellationToken ct) =>
        await dbContext.AppUsers.AsNoTracking()
            .Where(user => user.TenantId == tenantId)
            .Join(dbContext.Users,                       // identiity credentials table
                user => user.Id,
                credentials => credentials.Id,
                (user, credentials) => new { user, credentials })
            .OrderBy(pair => pair.user.LastName).ThenBy(pair => pair.user.FirstName)
            .Select(pair => new UserDetails(
                pair.user.Id, pair.credentials.Email!, pair.user.FirstName, pair.user.LastName,
                pair.user.SystemRole, pair.user.Status,
                pair.user.AppRoles.Select(appRole => appRole.AppRoleId).ToList(), pair.user.CreatedAt))
            .ToListAsync(ct);
    public void Add(User user) => dbContext.AppUsers.Add(user);
}
