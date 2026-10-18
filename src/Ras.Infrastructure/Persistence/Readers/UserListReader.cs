using Microsoft.EntityFrameworkCore;
using Ras.Application.Features.Users.Models;
using Ras.Application.Features.Users.Ports;
using Ras.Domain.Users.Models;

namespace Ras.Infrastructure.Persistence.Readers;

internal sealed class UserListReader(AppDbContext dbContext) : IUserListReader
{
    // users ⋈ user_credentials (1:1 on id); every user has credentials, so the inner join drops no one.
    public async Task<IReadOnlyList<UserDto>> GetAllAsync(Guid tenantId, CancellationToken ct) =>
        await (
            from user in dbContext.Set<User>().AsNoTracking()
            join credentials in dbContext.Users on user.Id equals credentials.Id
            where user.TenantId == tenantId
            orderby user.LastName, user.FirstName
            select new UserDto(
                user.Id, credentials.Email!, user.FirstName, user.LastName, user.SystemRole.ToString(), user.Status.ToString(),
                user.AppRoles.Select(appRole => appRole.AppRoleId).ToList(), user.CreatedAt))
            .ToListAsync(ct);
}
