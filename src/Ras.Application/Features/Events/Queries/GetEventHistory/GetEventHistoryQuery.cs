using MediatR;
using Ras.Application.Common.Models;
using Ras.Application.Features.Events.Models;
using Ras.Application.Security;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.Events.Queries.GetEventHistory;

public sealed record GetEventHistoryQuery(
    Guid? DoorId,
    Guid? UserId,
    string? Outcome,
    DateTimeOffset? From,
    DateTimeOffset? To,
    string? Cursor,
    int Limit = 50) : IRequest<Result<PagedResult<EventHistoryItem>>>, IRequiresSystemRole
{
    SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
}
