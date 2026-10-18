using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Ras.Application.Common.Exceptions;
using Ras.Application.Common.Ports;
using Ras.Domain.AppRoles.Models;
using Ras.Domain.Doors.Models;
using Ras.Domain.Events.Models;
using Ras.Domain.Tenants.Models;
using Ras.Domain.Users.Models;
using Ras.Infrastructure.Identity.Credentials;
using Ras.Infrastructure.Persistence.Errors;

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
    public DbSet<User> AppUsers => Set<User>();
    public DbSet<AppRole> AppRoles => Set<AppRole>();
    public DbSet<Door> Doors => Set<Door>();
    public DbSet<AccessEvent> Events => Set<AccessEvent>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();


    // Interceptor for SaveChangesAsync to catch Concurrency Exceptions  
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception) when (!exception.Entries.All(entry => entry.Entity is UserCredentials))
        {
            throw new ConflictException(ConcurrencyErrors.Conflict, exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } violation)
        {
            throw new ConflictException(UniqueIndexErrors.For(violation.ConstraintName), exception);
        }
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Base = IdentityUserContext
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
