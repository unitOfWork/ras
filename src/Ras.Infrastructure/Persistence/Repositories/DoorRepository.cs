using Microsoft.EntityFrameworkCore;
using Ras.Domain.AppRoles.Models;
using Ras.Domain.Doors.Models;
using Ras.Domain.Doors.Repositories;
using Ras.Domain.Users.Models;

namespace Ras.Infrastructure.Persistence.Repositories;

internal sealed class DoorRepository(AppDbContext dbContext) : IDoorRepository
{
    public async Task<IReadOnlyList<Door>> GetUserDoorsAsync(Guid tenantId, Guid userId, CancellationToken ct) =>
        await dbContext.Doors.AsNoTracking()
            .Where(door => door.TenantId == tenantId && door.DeletedAt == null
                && dbContext.Set<AppRoleDoor>().Any(roleDoor => roleDoor.DoorId == door.Id
                    && dbContext.Set<UserAppRole>().Any(userRole => userRole.UserId == userId && userRole.AppRoleId == roleDoor.AppRoleId)))
            .OrderBy(door => door.Name)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Door>> GetAllAsync(Guid tenantId, CancellationToken ct) =>
        await dbContext.Doors.AsNoTracking().Where(door => door.TenantId == tenantId).OrderBy(door => door.Name).ToListAsync(ct);

    public Task<Door?> GetByIdAsync(Guid tenantId, Guid doorId, CancellationToken ct) =>
        dbContext.Doors.SingleOrDefaultAsync(door => door.TenantId == tenantId && door.Id == doorId, ct);

    public Task<bool> NameExistsAsync(Guid tenantId, string name, Guid? excludeDoorId, CancellationToken ct) =>
        dbContext.Doors.AnyAsync(door => door.TenantId == tenantId && door.Name == name && door.Id != excludeDoorId, ct);

    public Task<bool> LockIdExistsAsync(string lockId, Guid? excludeDoorId, CancellationToken ct) =>
        dbContext.Doors.IgnoreQueryFilters().AnyAsync(door => door.LockId == lockId && door.Id != excludeDoorId, ct);

    public async Task<IReadOnlyList<Door>> GetByIdsAsync(Guid tenantId, IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        await dbContext.Doors.Where(door => door.TenantId == tenantId && ids.Contains(door.Id)).ToListAsync(ct);

    public void Add(Door door) => dbContext.Doors.Add(door);
}
