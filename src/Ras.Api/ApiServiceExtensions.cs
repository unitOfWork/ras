using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.Identity;
using Ras.Api.Endpoints;
using Ras.Api.Middleware;
using Ras.Api.OpenApi;

namespace Ras.Api;

/// <summary>
/// Registers and wires the HTTP layer: request logging, ProblemDetails, exception handling, bearer authentication, health checks, OpenAPI + Scalar and endpoints.
/// </summary>
public static class ApiServiceExtensions
{
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services.AddOpenApiService();
        services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemDetailsMapping.AddTraceId);
        services.AddExceptionHandler<GlobalExceptionHandler>();

        // One line per request; no headers or bodies, so no tokens or passwords end up in the logs.
        services.AddHttpLogging(options =>
        {
            options.LoggingFields = HttpLoggingFields.RequestMethod | HttpLoggingFields.RequestPath
                | HttpLoggingFields.ResponseStatusCode | HttpLoggingFields.Duration;
            options.CombineLogs = true;
        });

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
        // First, so it logs the final status, including the 500 written by the exception handler.
        app.UseHttpLogging();
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        app.UseAuthentication();
        app.UseAuthorization();

        // Outside /api/v1: probes are for the platform, not the clients. Not logged, as they run every few seconds.
        // Live: the process answers, no check runs. Ready: every registered check (the database) passes.
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
            .AllowAnonymous().WithHttpLogging(HttpLoggingFields.None);
        app.MapHealthChecks("/health/ready")
            .AllowAnonymous().WithHttpLogging(HttpLoggingFields.None);

        var v1 = app.MapGroup("/api/v1");
        v1.MapIdentityEndpoints();
        v1.MapDoorEndpoints();
        v1.MapAppRoleEndpoints();
        v1.MapUserEndpoints();
        v1.MapEventEndpoints();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApiReference();
        }

        return app;
    }
}
