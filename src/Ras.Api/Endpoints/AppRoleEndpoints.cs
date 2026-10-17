using MediatR;
using Ras.Api.Middleware;
using Ras.Api.Models;
using Ras.Application.Features.AppRoles.Commands.CreateAppRole;
using Ras.Application.Features.AppRoles.Commands.AttachDoor;
using Ras.Application.Features.AppRoles.Commands.DetachDoor;
using Ras.Application.Features.AppRoles.Models;
using Ras.Application.Features.AppRoles.Queries.GetAppRoles;

namespace Ras.Api.Endpoints;

/// <summary>
/// Manage app roles and their associated doors. Only admins can manage app roles and attach/detach doors to them.
/// </summary>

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
        .WithDescription("Admin only (403).")
        .Produces<IReadOnlyList<AppRoleDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/", async (CreateAppRoleRequest request, HttpRequest http, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new CreateAppRoleCommand(request.Name, request.Description, request.DoorIds ?? []), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Created($"{http.Path}/{result.Value.Id}", result.Value);
        })
        .WithName("CreateAppRole")
        .WithSummary("Create an app role")
        .WithDescription("Admin only (403). 409 if the name is taken; 404 if a door is unknown, deleted or of another company.")
        .Produces<AppRoleDto>(StatusCodes.Status201Created)
        .ProducesValidationProblem() // Status 400
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{appRoleId:guid}/doors/{doorId:guid}", async (Guid appRoleId, Guid doorId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new AttachDoorCommand(appRoleId, doorId), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.NoContent();
        })
        .WithName("AttachDoor")
        .WithSummary("Attach a door to an app role")
        .WithDescription("Admin only (403). 204 if already attached; 404 if the role or the door is unknown, deleted or of another company.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{appRoleId:guid}/doors/{doorId:guid}", async (Guid appRoleId, Guid doorId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new DetachDoorCommand(appRoleId, doorId), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.NoContent();
        })
        .WithName("DetachDoor")
        .WithSummary("Detach a door from an app role")
        .WithDescription("Admin only (403). 204 if not attached; 404 if the role is unknown or of another company.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
