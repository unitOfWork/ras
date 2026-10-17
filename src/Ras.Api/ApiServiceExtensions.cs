using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Ras.Api.Endpoints;
using Ras.Api.Middleware;
using Scalar.AspNetCore;

namespace Ras.Api;

/// <summary>
/// Registers and wires the HTTP layer: ProblemDetails, exception handling, bearer authentication, OpenAPI + Scalar and endpoints.
/// </summary>
public static class ApiServiceExtensions
{
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services.AddOpenApi();
        services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemDetailsCustomization.AddTraceId);
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddHttpContextAccessor();

        services.AddAuthentication(IdentityConstants.BearerScheme)
            .AddBearerToken(IdentityConstants.BearerScheme, options =>
            {
                options.BearerTokenExpiration = TimeSpan.FromMinutes(15);
                options.RefreshTokenExpiration = TimeSpan.FromDays(7);
            });
        services.AddAuthorization(options => options.FallbackPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser().Build());

        return services;
    }

    public static WebApplication UseApi(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        app.UseAuthentication();
        app.UseAuthorization();

        var v1 = app.MapGroup("/api/v1");
        v1.MapIdentityEndpoints();
        v1.MapDoorEndpoints();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous();
            app.MapScalarApiReference().AllowAnonymous();
        }

        return app;
    }
}
