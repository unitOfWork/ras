using Microsoft.EntityFrameworkCore;
using Ras.Domain.AppRoles.Models;
using Ras.Domain.AppRoles.Repositories;

namespace Ras.Infrastructure.Persistence.Repositories;

internal sealed class AppRoleRepository(AppDbContext dbContext) : IAppRoleRepository
{
    // Read-only: access checks only read the roles' doors.
    public async Task<IReadOnlyList<AppRole>> GetByIdsAsync(Guid tenantId, IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        await dbContext.AppRoles
            .AsNoTracking()
            .Include(role => role.Doors)
            .Where(role => role.TenantId == tenantId && ids.Contains(role.Id))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<AppRole>> GetAllAsync(Guid tenantId, CancellationToken ct) =>
        await dbContext.AppRoles
            .AsNoTracking()
            .Include(role => role.Doors)
            .Where(role => role.TenantId == tenantId)
            .OrderBy(role => role.Name)
            .ToListAsync(ct);

    public Task<bool> NameExistsAsync(Guid tenantId, string name, CancellationToken ct) =>
        dbContext.AppRoles.AnyAsync(role => role.TenantId == tenantId && role.Name == name, ct);

    public Task<AppRole?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct) =>
        dbContext.AppRoles.Include(role => role.Doors).SingleOrDefaultAsync(role => role.TenantId == tenantId && role.Id == id, ct);

    public void Add(AppRole role) => dbContext.AppRoles.Add(role);
}
