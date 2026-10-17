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
        .WithDescription("403 if the caller is deactivated.")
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
        .WithDescription("403 if no role grants the door; 404 if it is unknown, deleted or of another company; 409 if it has no lock; 503 if the lock doesn't answer.")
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
        .WithDescription("Admin only (403).")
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
        .WithDescription("Admin only (403). 409 if the name or the lock is already in use.")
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
        .WithDescription("Admin only (403). 404 if the door is unknown, deleted or of another company; 409 if the name is taken.")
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
        .WithDescription("Admin only (403). 404 if the door is unknown, deleted or of another company; 409 if the lock is on another door.")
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
        .WithDescription("Admin only (403). 404 if the door is unknown, already deleted or of another company.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
