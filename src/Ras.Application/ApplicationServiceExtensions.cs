using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Ras.Application.Common.Behaviors;
using Ras.Application.Common.Ports;

namespace Ras.Application;

/// <summary>
/// Registers the use cases: MediatR handlers, their validators, the validation pipeline and the mapping profiles.
/// The host supplies the <see cref="Common.Ports.IIdentityProvider"/> implementation, since only it knows who is calling.
/// </summary>
public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplication<TIdentityProvider>(this IServiceCollection services) where TIdentityProvider : class, IIdentityProvider
    {
        var assembly = typeof(ApplicationServiceExtensions).Assembly;

        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(assembly);
            // Behaviors : Middlewares for MediatR requests.
            configuration.AddOpenBehavior(typeof(SystemRoleBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);
        services.AddAutoMapper(_ => { }, assembly);

        // Singleton is safe: the provider keeps no state and reads the current request on every access.
        services.AddSingleton<IIdentityProvider, TIdentityProvider>();

        return services;
    }
}
