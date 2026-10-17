using MediatR;
using Ras.Api.Models;
using Ras.Application.Features.Doors.Commands.AssignLock;
using Ras.Application.Features.Doors.Commands.CreateDoor;
using Ras.Application.Features.Doors.Commands.DeleteDoor;
using Ras.Application.Features.Doors.Commands.OpenDoor;
using Ras.Application.Features.Doors.Commands.RenameDoor;
using Ras.Application.Features.Doors.Models;
using Ras.Application.Features.Doors.Queries.GetDoors;
using Ras.Application.Features.Doors.Queries.GetMyDoors;

namespace Ras.Api.Endpoints;

internal static class DoorEndpoints
{
    internal static void MapDoorEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/doors").WithTags("Doors");

        group.MapGet("/mine", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetMyDoorsQuery(), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Ok(result.Value);
        })
        .WithName("GetMyDoors")
        .WithSummary("List the doors I can open")
        .WithDescription(
            "The caller's tenant doors, not deleted, granted by at least one of their app roles, ordered by name. " +
            "HasLock is false for a door that can't be opened yet. Deactivated users get 403.")
        .Produces<IReadOnlyList<MyDoorDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/{doorId:guid}/open", async (Guid doorId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new OpenDoorCommand(doorId), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Ok(result.Value);
        })
        .WithName("OpenDoor")
        .WithSummary("Open a door remotely")
        .WithDescription(
            "Opens the door if one of the caller's app roles grants it. Every real attempt " +
            "is recorded: granted (200), denied (403), lock unreachable (503). Unknown or other-tenant " +
            "doors return 404; doors without a lock 409.")
        .Produces<OpenDoorResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapGet("/", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetDoorsQuery(), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Ok(result.Value);
        })
        .WithName("GetDoors")
        .WithSummary("List the tenant's doors")
        .WithDescription("Admin only (403 otherwise). The tenant's live doors, ordered by name; deleted doors are not listed.")
        .Produces<IReadOnlyList<DoorDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/", async (CreateDoorRequest request, HttpRequest http, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new CreateDoorCommand(request.Name, request.LockId), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Created($"{http.Path}/{result.Value.Id}", result.Value);
        })
        .WithName("CreateDoor")
        .WithSummary("Create a door")
        .WithDescription(
            "Admin only (403 otherwise). The name must be unique among the tenant's live doors, the lock (optional) " +
            "not installed on any other door: 409 otherwise.")
        .Produces<DoorDto>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{doorId:guid}/name", async (Guid doorId, RenameDoorRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new RenameDoorCommand(doorId, request.Name), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.NoContent();
        })
        .WithName("RenameDoor")
        .WithSummary("Rename a door")
        .WithDescription(
            "Admin only (403 otherwise). Unknown, other-tenant or deleted doors return 404; " +
            "a name taken by another live door of the tenant 409.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{doorId:guid}/lock", async (Guid doorId, AssignLockRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new AssignLockCommand(doorId, request.LockId), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.NoContent();
        })
        .WithName("AssignLock")
        .WithSummary("Install a lock on a door")
        .WithDescription(
            "Admin only (403 otherwise). Unknown, other-tenant or deleted doors return 404; " +
            "a lock already installed on a door (deleted doors included) 409.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{doorId:guid}", async (Guid doorId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new DeleteDoorCommand(doorId), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.NoContent();
        })
        .WithName("DeleteDoor")
        .WithSummary("Delete a door")
        .WithDescription(
            "Admin only (403 otherwise). Soft delete: the door leaves every list and can't be opened; its event history is kept. " +
            "Unknown, other-tenant or already deleted doors return 404.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
