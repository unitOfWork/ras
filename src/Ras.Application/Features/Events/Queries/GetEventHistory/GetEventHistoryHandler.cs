using AutoMapper;
using MediatR;
using Ras.Application.Common.Models;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Events.Models;
using Ras.Domain.Common;
using Ras.Domain.Events.Models;
using Ras.Domain.Events.Repositories;

namespace Ras.Application.Features.Events.Queries.GetEventHistory;

internal sealed class GetEventHistoryHandler(IIdentityProvider identity, IAccessEventReadOnlyRepository accessEventRepository, IMapper mapper)
    : IRequestHandler<GetEventHistoryQuery, Result<PagedResult<EventHistoryDto>>>
{
    public async Task<Result<PagedResult<EventHistoryDto>>> Handle(GetEventHistoryQuery request, CancellationToken ct)
    {
        var outcome = request.Outcome is null ? (EventOutcome?)null : Enum.Parse<EventOutcome>(request.Outcome, ignoreCase: true);
        var filter = new EventHistoryFilter(request.DoorId, request.UserId, outcome, request.From, request.To);
        var cursorPosition = request.Cursor is null ? null : EventHistoryCursor.Decode(request.Cursor);

        var rows = await accessEventRepository.GetEventHistoryPageAsync(identity.TenantId, filter, cursorPosition, request.Limit + 1, ct);
        if (rows.Count <= request.Limit)
        {
            return Result.Success(new PagedResult<EventHistoryDto>(mapper.Map<IReadOnlyList<EventHistoryDto>>(rows), null));
        }

        var items = rows.Take(request.Limit).ToList();
        var last = items[^1];
        return Result.Success(new PagedResult<EventHistoryDto>(mapper.Map<IReadOnlyList<EventHistoryDto>>(items), EventHistoryCursor.Encode(last.OccurredAt, last.Id)));
    }
}
