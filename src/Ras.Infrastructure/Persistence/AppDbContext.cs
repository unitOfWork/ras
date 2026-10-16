using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Ras.Application.Common.Ports;
using Ras.Domain.AppRoles.Models;
using Ras.Domain.Doors.Models;
using Ras.Domain.Events.Models;
using Ras.Domain.Tenants.Models;
using Ras.Infrastructure.Identity;

namespace Ras.Infrastructure.Persistence;

/// <summary>
/// EF Core context over PostgreSQL; table and column names are snake_case (set in <see cref="InfrastructureServiceExtensions"/>).
/// It is the unit of work: one save per request commits every tracked change in one transaction.
/// It also holds the Identity user store and the Data Protection keys, so a domain User and its credentials are saved together.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<UserCredentials, Guid>(options), IUnitOfWork, IDataProtectionKeyContext
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<AppRole> AppRoles => Set<AppRole>();
    public DbSet<Door> Doors => Set<Door>();
    public DbSet<AccessEvent> Events => Set<AccessEvent>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity's mapping first, so the configurations below can rename its tables and indexes.
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
