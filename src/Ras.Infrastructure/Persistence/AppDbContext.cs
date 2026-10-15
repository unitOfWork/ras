using Microsoft.EntityFrameworkCore;
using Ras.Application.Common.Abstractions;
using Ras.Domain.AppRoles;
using Ras.Domain.Doors;
using Ras.Domain.Events;
using Ras.Domain.Tenants;
using Ras.Domain.Users;

namespace Ras.Infrastructure.Persistence;

/// <summary>
/// EF Core context over PostgreSQL; table and column names are snake_case (set in <see cref="InfrastructureServiceExtensions"/>).
/// It is the unit of work: one save per request commits every tracked change in one transaction.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<AppRole> AppRoles => Set<AppRole>();
    public DbSet<Door> Doors => Set<Door>();
    public DbSet<AccessEvent> Events => Set<AccessEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
