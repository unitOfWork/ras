using MediatR;
using Ras.Application.Features.Events.Models;
using Ras.Application.Features.Events.Queries.GetEventHistory;

namespace Ras.Api.Endpoints;

internal static class EventEndpoints
{
    internal static void MapEventEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/events").WithTags("Events");

        group.MapGet("/", async (Guid? doorId, Guid? userId, string? outcome, DateTimeOffset? from, DateTimeOffset? to, string? cursor, ISender sender,
            CancellationToken ct, int limit = 50) =>
        {
            var result = await sender.Send(new GetEventHistoryQuery(doorId, userId, outcome, from, to, cursor, limit), ct);
            return result.IsFailure ? result.Error.ToProblem() : TypedResults.Ok(result.Value);
        })
        .WithName("GetEventHistory")
        .WithSummary("List the event history")
        .WithDescription(
            "Admin only (403 otherwise). The tenant's access events, newest first, with their door (deleted doors included) and user. " +
            "Every filter is optional: outcome is Granted, Denied or Failed (any case); from is inclusive, to exclusive (ISO 8601, UTC). " +
            "limit is 1–100 (default 50). For the next page, send the same filters with cursor set to nextCursor; nextCursor is null " +
            "on the last page. A door or user of another company gives an empty list.")
        .Produces<EventHistoryPage>(StatusCodes.Status200OK)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);
    }
}
