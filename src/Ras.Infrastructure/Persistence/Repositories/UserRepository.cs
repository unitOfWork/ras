using Microsoft.EntityFrameworkCore;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;

namespace Ras.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    // The whole aggregate, app role assignments included, so a later change and save works on complete data.
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Set<User>().Include(u => u.AppRoles).SingleOrDefaultAsync(user => user.Id == id, cancellationToken);
}
