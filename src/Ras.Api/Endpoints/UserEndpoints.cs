using MediatR;
using Ras.Api.Models;
using Ras.Application.Features.Users.Commands.AssignAppRole;
using Ras.Application.Features.Users.Commands.CreateUser;
using Ras.Application.Features.Users.Commands.DeactivateUser;
using Ras.Application.Features.Users.Commands.RemoveAppRole;
using Ras.Application.Features.Users.Models;

namespace Ras.Api.Endpoints;

internal static class UserEndpoints
{
    internal static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/users").WithTags("Users");

        group.MapPost("/", async (CreateUserRequest request, HttpRequest http, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new CreateUserCommand(request.Email, request.Password, request.FirstName, request.LastName, request.SystemRole), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Created($"{http.Path}/{result.Value.Id}", result.Value);
        })
        .WithName("CreateUser")
        .WithSummary("Create a user")
        .WithDescription(
            "Admin only (403 otherwise). Creates the user in the caller's company, active, with no app roles. " +
            "An email already registered (in any company) returns 409; a password that breaks the policy 400 under \"password\".")
        .Produces<UserDto>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{userId:guid}/app-roles/{appRoleId:guid}", async (Guid userId, Guid appRoleId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new AssignAppRoleCommand(userId, appRoleId), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.NoContent();
        })
        .WithName("AssignAppRole")
        .WithSummary("Give a user an app role")
        .WithDescription(
            "Admin only (403 otherwise). The user can open the role's doors from their next request on. Already assigned is a no-op (204). " +
            "Unknown or other-company users and roles return 404.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{userId:guid}/app-roles/{appRoleId:guid}", async (Guid userId, Guid appRoleId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new RemoveAppRoleCommand(userId, appRoleId), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.NoContent();
        })
        .WithName("RemoveAppRole")
        .WithSummary("Take an app role away from a user")
        .WithDescription(
            "Admin only (403 otherwise). Immediate: the user's next request no longer opens the role's doors, even with a token issued before. " +
            "A role the user doesn't have is a no-op (204); unknown or other-company users return 404.")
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
        .WithDescription(
            "Admin only (403 otherwise). Immediate: the user can no longer log in or refresh, and tokens issued before can no longer open doors. " +
            "Already deactivated is a no-op (204); unknown or other-company users return 404; deactivating yourself 409.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
