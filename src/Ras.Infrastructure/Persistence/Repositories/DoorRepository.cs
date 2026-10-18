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
    public async Task<IReadOnlyList<Door>> GetUserDoorsAsync(Guid tenantId, Guid userId, CancellationToken ct) =>
        await dbContext.Doors.AsNoTracking()
            .Where(door => door.TenantId == tenantId && door.DeletedAt == null
                && dbContext.Set<AppRoleDoor>().Any(roleDoor => roleDoor.DoorId == door.Id
                    && dbContext.Set<UserAppRole>().Any(userRole => userRole.UserId == userId && userRole.AppRoleId == roleDoor.AppRoleId)))
            .OrderBy(door => door.Name)
            .ToListAsync(ct);

    // The query filter already hides deleted doors.
    public async Task<IReadOnlyList<Door>> GetAllAsync(Guid tenantId, CancellationToken ct) =>
        await dbContext.Doors.AsNoTracking().Where(door => door.TenantId == tenantId).OrderBy(door => door.Name).ToListAsync(ct);

    public Task<bool> NameExistsAsync(Guid tenantId, string name, Guid? excludeDoorId, CancellationToken ct) =>
        dbContext.Doors.AnyAsync(door => door.TenantId == tenantId && door.Name == name && door.Id != excludeDoorId, ct);

    // Past the query filter, like the unique index on lock_id: otherwise a deleted door's lock passes the check and the insert fails.
    public Task<bool> LockIdExistsAsync(string lockId, Guid? excludeDoorId, CancellationToken ct) =>
        dbContext.Doors.IgnoreQueryFilters().AnyAsync(door => door.LockId == lockId && door.Id != excludeDoorId, ct);

    public async Task<IReadOnlyList<Door>> GetByIdsAsync(Guid tenantId, IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        await dbContext.Doors.Where(door => door.TenantId == tenantId && ids.Contains(door.Id)).ToListAsync(ct);

    public void Add(Door door) => dbContext.Doors.Add(door);
}
