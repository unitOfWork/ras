using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ras.Application.Common.Abstractions;
using Ras.Infrastructure.Persistence;
using Ras.Infrastructure.Persistence.Seeding;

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
            ? new DemoDataSeeder(configuration["Seeding:DemoPassword"]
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

        return services;
    }
}
