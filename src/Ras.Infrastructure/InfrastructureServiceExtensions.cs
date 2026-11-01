using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Doors.Ports;
using Ras.Application.Features.Identity.Ports;
using Ras.Domain.AppRoles.Repositories;
using Ras.Domain.Doors.Repositories;
using Ras.Domain.Events.Repositories;
using Ras.Domain.Users.Repositories;
using Ras.Infrastructure.Identity.Claims;
using Ras.Infrastructure.Identity.Credentials;
using Ras.Infrastructure.LockVendor;
using Ras.Infrastructure.Persistence;
using Ras.Infrastructure.Persistence.Data.Seeders;
using Ras.Infrastructure.Persistence.Repositories;

namespace Ras.Infrastructure;

/// <summary>
/// Registers the infrastructure adapters behind the application ports.
/// </summary>
public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

        var seeder = configuration.GetValue<bool>("Seeding:DemoData")
            ? new DemoSeeder(configuration["Seeding:DemoPassword"]
                ?? throw new InvalidOperationException("Seeding:DemoPassword is required when Seeding:DemoData is true."))
            : null;

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention();

            // EF Core runs these after migrations are applied (database update, migrations bundle).
            if (seeder is not null)
            {
                options.UseSeeding(seeder.Seed).UseAsyncSeeding(seeder.SeedAsync);
            }
        });

        // Same scoped instance as AppDbContext, so a save commits everything tracked in the request.
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserReadOnlyRepository, UserRepository>();
        services.AddScoped<IDoorRepository, DoorRepository>();
        services.AddScoped<IDoorReadOnlyRepository, DoorRepository>();
        services.AddScoped<IAppRoleRepository, AppRoleRepository>();
        services.AddScoped<IAppRoleReadOnlyRepository, AppRoleRepository>();
        services.AddScoped<IAccessEventRepository, AccessEventRepository>();
        services.AddScoped<IAccessEventReadOnlyRepository, AccessEventRepository>();

        services.Configure<LockOptions>(configuration.GetSection(LockOptions.SectionName));
        services.AddSingleton<ILockGateway, SimulatedLockGateway>();

        services.AddSingleton(TimeProvider.System);

        // Readiness: the API can serve requests only while PostgreSQL answers.
        services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

        return services;
    }

    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services)
    {
        services.AddIdentityCore<UserCredentials>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            options.Lockout.AllowedForNewUsers = true;
            options.Password.RequiredLength = 8;
        })
        .AddEntityFrameworkStores<AppDbContext>()
        .AddClaimsPrincipalFactory<RasClaimsPrincipalFactory>()
        .AddSignInManager();

        services.AddDataProtection().PersistKeysToDbContext<AppDbContext>().SetApplicationName("ras");

        services.AddScoped<ICredentialsService, CredentialsService>();

        // Singleton is safe: the provider keeps no state and reads the current request on every access.
        services.AddHttpContextAccessor();
        services.AddSingleton<IIdentityProvider, ClaimsIdentityProvider>();

        return services;
    }
}
