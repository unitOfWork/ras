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

    public async Task<IReadOnlyList<UserDetails>> GetPageAsync(
        Guid tenantId, (string LastName, string FirstName, Guid Id)? after, int limit, CancellationToken ct)
    {
        var users = dbContext.AppUsers.AsNoTracking().Where(user => user.TenantId == tenantId);

        if (after is { } position)
        {
            var (afterLastName, afterFirstName, afterId) = position;
            users = users.Where(user =>
                EF.Functions.GreaterThan(ValueTuple.Create(user.LastName, user.FirstName, user.Id), ValueTuple.Create(afterLastName, afterFirstName, afterId)));
        }

        return await users
            .Join(dbContext.Users,                       // identiity credentials table
                user => user.Id,
                credentials => credentials.Id,
                (user, credentials) => new { user, credentials })
            .OrderBy(pair => pair.user.LastName).ThenBy(pair => pair.user.FirstName).ThenBy(pair => pair.user.Id)
            .Select(pair => new UserDetails(
                pair.user.Id, pair.credentials.Email!, pair.user.FirstName, pair.user.LastName,
                pair.user.SystemRole, pair.user.Status,
                pair.user.AppRoles.Select(appRole => appRole.AppRoleId).ToList(), pair.user.CreatedAt))
            .Take(limit)
            .ToListAsync(ct);
    }

    public void Add(User user) => dbContext.AppUsers.Add(user);
}
