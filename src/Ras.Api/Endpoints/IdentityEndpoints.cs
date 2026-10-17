using MediatR;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Ras.Api.Middleware;
using Ras.Api.Models;
using Ras.Application.Features.Identity.Commands.Login;
using Ras.Application.Features.Identity.Commands.Refresh;
using Ras.Application.Features.Identity.Models;
using Ras.Application.Features.Identity.Queries.GetMe;

namespace Ras.Api.Endpoints;

internal static class IdentityEndpoints
{
    internal static void MapIdentityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/identity").WithTags("Identity");

        group.MapPost("/login", async (LoginRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new LoginCommand(request.Email, request.Password), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Empty;
        })
        .AllowAnonymous()
        .WithName("Login")
        .WithSummary("Log in with email and password")
        .WithDescription("401 for an unknown email, a wrong password or a locked account; 403 if deactivated (right password only).")
        .Produces<AccessTokenResponse>(StatusCodes.Status200OK)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/refresh", async (RefreshRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new RefreshCommand(request.RefreshToken), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Empty;
        })
        .AllowAnonymous()
        .WithName("Refresh")
        .WithSummary("Exchange a refresh token for new tokens")
        .WithDescription("401 if the token is invalid, expired or revoked, or the user is deactivated.")
        .Produces<AccessTokenResponse>(StatusCodes.Status200OK)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/me", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetMeQuery(), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Ok(result.Value);
        })
        .RequireAuthorization()
        .WithName("GetMe")
        .WithSummary("Get the caller's own profile")
        .WithDescription("401 without a valid token.")
        .Produces<MeDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
