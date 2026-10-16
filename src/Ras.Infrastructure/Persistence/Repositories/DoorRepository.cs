using Microsoft.EntityFrameworkCore;
using Ras.Domain.Doors.Models;
using Ras.Domain.Doors.Repositories;

namespace Ras.Infrastructure.Persistence.Repositories;

internal sealed class DoorRepository(AppDbContext dbContext) : IDoorRepository
{
    // Tracked, so a command can change and save it.
    public Task<Door?> GetByIdAsync(Guid tenantId, Guid doorId, CancellationToken ct) =>
        dbContext.Doors.SingleOrDefaultAsync(door => door.TenantId == tenantId && door.Id == doorId, ct);
}
