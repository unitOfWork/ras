using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Ras.Application.Common.Validation;

namespace Ras.Application;

/// <summary>
/// Registers the use cases: MediatR handlers, their validators and the validation pipeline.
/// </summary>
public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(ApplicationServiceExtensions).Assembly;

        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(assembly);
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        return services;
    }
}
