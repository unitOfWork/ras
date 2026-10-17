using MediatR;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Events.Models;
using Ras.Application.Features.Events.Ports;
using Ras.Domain.Common;
using Ras.Domain.Events.Models;

namespace Ras.Application.Features.Events.Queries.GetEventHistory;

/// <summary>
/// Lists the tenant's events, newest first. One row more than the limit is read to know whether another page follows.
/// </summary>
internal sealed class GetEventHistoryHandler(IIdentityProvider identity, IEventHistoryReader reader)
    : IRequestHandler<GetEventHistoryQuery, Result<EventHistoryPage>>
{
    public async Task<Result<EventHistoryPage>> Handle(GetEventHistoryQuery request, CancellationToken ct)
    {
        // The validator already checked the outcome name and the cursor.
        var outcome = request.Outcome is null ? (EventOutcome?)null : Enum.Parse<EventOutcome>(request.Outcome, ignoreCase: true);
        var filter = new EventHistoryFilter(request.DoorId, request.UserId, outcome, request.From, request.To);
        var after = request.Cursor is null ? null : EventHistoryCursor.Decode(request.Cursor);

        var rows = await reader.GetPageAsync(identity.TenantId, filter, after, request.Limit + 1, ct);
        if (rows.Count <= request.Limit)
        {
            return Result.Success(new EventHistoryPage(rows, null));
        }

        var items = rows.Take(request.Limit).ToList();
        var last = items[^1];
        return Result.Success(new EventHistoryPage(items, EventHistoryCursor.Encode(last.OccurredAt, last.Id)));
    }
}
