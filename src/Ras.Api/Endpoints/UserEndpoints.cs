using MediatR;
using Ras.Api.Middleware;
using Ras.Api.Models;
using Ras.Application.Common.Models;
using Ras.Application.Features.Users.Commands.AttachRole;
using Ras.Application.Features.Users.Commands.CreateUser;
using Ras.Application.Features.Users.Commands.DeactivateUser;
using Ras.Application.Features.Users.Commands.DetachRole;
using Ras.Application.Features.Users.Models;
using Ras.Application.Features.Users.Queries.GetMyProfile;
using Ras.Application.Features.Users.Queries.GetUsers;

namespace Ras.Api.Endpoints;

/// <summary>
/// Endpoints for user management: getting the caller's own profile, and for admins to manage the tenant's users.
/// </summary>
internal static class UserEndpoints
{
    internal static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/users").WithTags("Users");

        // ------ Any signed-in user: their own profile.
        group.MapGet("/me", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetMyProfileQuery(), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Ok(result.Value);
        })
        .WithName("GetMyProfile")
        .WithSummary("Get the caller's own profile")
        .WithDescription("401 without a valid token.")
        .Produces<MyProfileDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

        // ------ Admins only: managing the tenant's users.
        group.MapGet("/", async (string? cursor, ISender sender, CancellationToken ct, int limit = 50) =>
        {
            var result = await sender.Send(new GetUsersQuery(cursor, limit), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Ok(result.Value);
        })
        .WithName("GetUsers")
        .WithSummary("List the company's users")
        .WithDescription("Admin only (403). 400 if the cursor or the limit is invalid.")
        .Produces<PagedResult<UserDto>>(StatusCodes.Status200OK)
        .ProducesValidationProblem() // Status 400
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/", async (CreateUserRequest request, HttpRequest http, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new CreateUserCommand(request.Email, request.Password, request.FirstName, request.LastName, request.SystemRole), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Created($"{http.Path}/{result.Value.Id}", result.Value);
        })
        .WithName("CreateUser")
        .WithSummary("Create a user")
        .WithDescription("Admin only (403). 400 if the password breaks the policy; 409 if the email is registered in any company.")
        .Produces<UserDto>(StatusCodes.Status201Created)
        .ProducesValidationProblem() // Status 400
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{userId:guid}/app-roles/{appRoleId:guid}", async (Guid userId, Guid appRoleId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new AttachRoleCommand(userId, appRoleId), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.NoContent();
        })
        .WithName("AttachRole")
        .WithSummary("Attach an app role to a user")
        .WithDescription("Admin only (403). 204 if already attached; 404 if the user or the role is unknown or of another company.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{userId:guid}/app-roles/{appRoleId:guid}", async (Guid userId, Guid appRoleId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new DetachRoleCommand(userId, appRoleId), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.NoContent();
        })
        .WithName("DetachRole")
        .WithSummary("Detach an app role from a user")
        .WithDescription("Admin only (403). 204 if not attached; 404 if the user is unknown or of another company.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{userId:guid}/deactivate", async (Guid userId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new DeactivateUserCommand(userId), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.NoContent();
        })
        .WithName("DeactivateUser")
        .WithSummary("Deactivate a user")
        .WithDescription("Admin only (403). 204 if already deactivated; 404 if the user is unknown or of another company; 409 for yourself.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
