using Microsoft.EntityFrameworkCore;
using Ras.Domain.AppRoles.Models;
using Ras.Domain.Doors.Models;
using Ras.Domain.Doors.Repositories;
using Ras.Domain.Users.Models;

namespace Ras.Infrastructure.Persistence.Repositories;

internal sealed class DoorRepository(AppDbContext dbContext) : IDoorRepository
{
    // Tracked, so a command can change and save it.
    public Task<Door?> GetByIdAsync(Guid tenantId, Guid doorId, CancellationToken ct) =>
        dbContext.Doors.SingleOrDefaultAsync(door => door.TenantId == tenantId && door.Id == doorId, ct);

    // door ← app_role_doors ← user_app_roles of the user. Roles are always of the user's tenant, so the door's tenant is enough.
    public async Task<IReadOnlyList<Door>> GetOpenableByUserAsync(Guid tenantId, Guid userId, CancellationToken ct) =>
        await dbContext.Doors.AsNoTracking()
            .Where(door => door.TenantId == tenantId && door.DeletedAt == null
                && dbContext.Set<AppRoleDoor>().Any(grant => grant.DoorId == door.Id
                    && dbContext.Set<UserAppRole>().Any(userRole => userRole.UserId == userId && userRole.AppRoleId == grant.AppRoleId)))
            .OrderBy(door => door.Name)
            .ToListAsync(ct);

    // The query filter already hides deleted doors.
    public async Task<IReadOnlyList<Door>> GetAllAsync(Guid tenantId, CancellationToken ct) =>
        await dbContext.Doors.AsNoTracking().Where(door => door.TenantId == tenantId).OrderBy(door => door.Name).ToListAsync(ct);
}
