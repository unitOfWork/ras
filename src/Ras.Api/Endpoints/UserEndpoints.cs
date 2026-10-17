using MediatR;
using Ras.Api.Models;
using Ras.Application.Features.Users.Commands.CreateUser;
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
    }
}
