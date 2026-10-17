using MediatR;
using Ras.Api.Models;
using Ras.Application.Features.AppRoles.Commands.CreateAppRole;
using Ras.Application.Features.AppRoles.Models;
using Ras.Application.Features.AppRoles.Queries.GetAppRoles;

namespace Ras.Api.Endpoints;

internal static class AppRoleEndpoints
{
    internal static void MapAppRoleEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/app-roles").WithTags("App roles");

        group.MapGet("/", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetAppRolesQuery(), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Ok(result.Value);
        })
        .WithName("GetAppRoles")
        .WithSummary("List the tenant's app roles")
        .WithDescription("Admin only (403 otherwise). The tenant's app roles ordered by name, each with the ids of the doors it grants.")
        .Produces<IReadOnlyList<AppRoleDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/", async (CreateAppRoleRequest request, HttpRequest http, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new CreateAppRoleCommand(request.Name, request.Description, request.DoorIds), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Created($"{http.Path}/{result.Value.Id}", result.Value);
        })
        .WithName("CreateAppRole")
        .WithSummary("Create an app role")
        .WithDescription(
            "Admin only (403 otherwise). Creates the role with the doors it grants (may be empty). The name must be unique " +
            "in the tenant (409); any door that is unknown, of another company or deleted returns 404 and nothing is saved.")
        .Produces<AppRoleDto>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
