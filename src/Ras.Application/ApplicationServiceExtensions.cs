using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Ras.Application.Common.Behaviors;

namespace Ras.Application;

/// <summary>
/// Registers the use cases: MediatR handlers, their validators, the validation pipeline and the mapping profiles.
/// The <see cref="Common.Ports.IIdentityProvider"/> adapter is registered by Infrastructure.
/// </summary>
public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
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

        return services;
    }
}
