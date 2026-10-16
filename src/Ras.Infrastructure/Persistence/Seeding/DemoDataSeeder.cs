using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Ras.Domain.AppRoles.Models;
using Ras.Domain.Common;
using Ras.Domain.Doors.Models;
using Ras.Domain.Events.Models;
using Ras.Domain.Tenants.Models;
using Ras.Domain.Users.Models;
using Ras.Infrastructure.Identity;

namespace Ras.Infrastructure.Persistence.Seeding;

/// <summary>
/// Demo tenant with doors, roles, users (with their login credentials) and a few events, built through the domain factories.
/// Runs from EF Core's seeding hook (after migrations) and is idempotent: it does nothing if the demo tenant exists.
/// </summary>
internal sealed class DemoDataSeeder(string demoPassword)
{
    public const string TenantName = "Salto Demo Office";

    public void Seed(DbContext context, bool storeManagementPerformed)
    {
        if (context.Set<Tenant>().Any(tenant => tenant.Name == TenantName))
        {
            return;
        }

        AddDemoData(context);
        context.SaveChanges();
    }

    public async Task SeedAsync(DbContext context, bool storeManagementPerformed, CancellationToken cancellationToken)
    {
        if (await context.Set<Tenant>().AnyAsync(tenant => tenant.Name == TenantName, cancellationToken))
        {
            return;
        }

        AddDemoData(context);
        await context.SaveChangesAsync(cancellationToken);
    }

    private void AddDemoData(DbContext context)
    {
        var now = TimeProvider.System.GetUtcNow();
        var tenant = Tenant.Create(TenantName, now);

        var mainEntrance = CreateDoor(tenant, "Main entrance", "lock-main-01", now);
        var storageRoom = CreateDoor(tenant, "Storage room", "lock-storage-01", now);
        var serverRoom = CreateDoor(tenant, "Server room", "lock-offline-01", now);

        var staff = AppRole.Create(tenant.Id, "Staff", "Everyday access to the office.", now);
        Ensure(staff.GrantDoor(mainEntrance));

        var management = AppRole.Create(tenant.Id, "Management", "Access to every door.", now);
        Ensure(management.GrantDoor(mainEntrance));
        Ensure(management.GrantDoor(storageRoom));
        Ensure(management.GrantDoor(serverRoom));

        var admin = User.Create(tenant.Id, "Ada", "Admin", SystemRole.Admin, now);
        var manager = User.Create(tenant.Id, "Mia", "Manager", SystemRole.Employee, now);
        Ensure(manager.AssignRole(management));
        var employee = User.Create(tenant.Id, "Eli", "Employee", SystemRole.Employee, now);
        Ensure(employee.AssignRole(staff));
        var former = User.Create(tenant.Id, "Finn", "Former", SystemRole.Employee, now);
        Ensure(former.AssignRole(staff));
        former.Deactivate(now);

        UserCredentials[] credentials =
        [
            CreateCredentials(admin, "admin@salto-demo.com"),
            CreateCredentials(manager, "manager@salto-demo.com"),
            CreateCredentials(employee, "employee@salto-demo.com"),
            CreateCredentials(former, "former@salto-demo.com"),
        ];

        // Spread over the last days, but never before the 1st, so every event lands in the current month's partition.
        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var step = TimeSpan.FromTicks(Math.Min(TimeSpan.FromDays(1).Ticks, (now - monthStart).Ticks / 7));
        DateTimeOffset At(int stepsAgo) => now - (step * stepsAgo);

        AccessEvent[] events =
        [
            AccessEvent.Granted(tenant.Id, storageRoom.Id, manager.Id, At(6)),
            AccessEvent.Granted(tenant.Id, mainEntrance.Id, employee.Id, At(5)),
            AccessEvent.Denied(tenant.Id, storageRoom.Id, employee.Id, At(4)),
            AccessEvent.Granted(tenant.Id, mainEntrance.Id, employee.Id, At(3)),
            AccessEvent.Failed(tenant.Id, serverRoom.Id, manager.Id, At(2)),
            AccessEvent.Granted(tenant.Id, storageRoom.Id, manager.Id, At(1)),
        ];

        context.AddRange(tenant, mainEntrance, storageRoom, serverRoom, staff, management, admin, manager, employee, former);
        context.AddRange(credentials);
        context.AddRange(events);
    }

    private static Door CreateDoor(Tenant tenant, string name, string lockId, DateTimeOffset now)
    {
        var door = Door.Create(tenant.Id, name, now);
        Ensure(door.AssignLock(lockId, now));
        return door;
    }

    private UserCredentials CreateCredentials(User user, string email)
    {
        var credentials = new UserCredentials
        {
            Id = user.Id,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true,
            LockoutEnabled = true,
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
        };
        credentials.PasswordHash = new PasswordHasher<UserCredentials>().HashPassword(credentials, demoPassword);
        return credentials;
    }

    // A failed domain rule must stop the seed rather than leave incomplete demo data.
    private static void Ensure(Result result)
    {
        if (result.IsFailure)
        {
            throw new InvalidOperationException($"Demo seed failed: {result.Error.Code}");
        }
    }
}
