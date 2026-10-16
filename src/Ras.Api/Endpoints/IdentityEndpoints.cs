using MediatR;
using Microsoft.AspNetCore.Authentication.BearerToken;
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
        var group = app.MapGroup("/api/v1/identity").WithTags("Identity");

        group.MapPost("/login", async (LoginRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new LoginCommand(request.Email, request.Password), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Empty;
        })
        .AllowAnonymous()
        .WithName("Login")
        .WithSummary("Log in with email and password")
        .WithDescription(
            "Returns a bearer access token (15 minutes) and a refresh token (7 days). " +
            "An unknown email, a wrong password and a locked-out account all return the same 401. " +
            "A deactivated user gets 403, but only with the right password.")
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
        .WithDescription(
            "Exchanges a refresh token for new tokens. " +
            "Any invalid, expired or revoked token, or a deactivated user, returns the same 401.")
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
        .WithDescription("Returns the profile of the user the access token belongs to. Without a valid token, 401.")
        .Produces<MeDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
