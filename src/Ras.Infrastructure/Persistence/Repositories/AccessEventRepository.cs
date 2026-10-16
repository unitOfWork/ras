using Ras.Domain.Events.Models;
using Ras.Domain.Events.Repositories;

namespace Ras.Infrastructure.Persistence.Repositories;

internal sealed class AccessEventRepository(AppDbContext dbContext) : IAccessEventRepository
{
    public void Add(AccessEvent accessEvent) => dbContext.Events.Add(accessEvent);
}
