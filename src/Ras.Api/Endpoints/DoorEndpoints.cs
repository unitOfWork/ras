using MediatR;
using Ras.Application.Features.Doors.Commands.OpenDoor;
using Ras.Application.Features.Doors.Models;

namespace Ras.Api.Endpoints;

internal static class DoorEndpoints
{
    internal static void MapDoorEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/doors").WithTags("Doors");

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
    }
}
