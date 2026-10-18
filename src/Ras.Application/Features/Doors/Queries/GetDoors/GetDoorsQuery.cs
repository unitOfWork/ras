using MediatR;
using Ras.Application.Common.Security;
using Ras.Application.Features.Doors.Models;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.Doors.Queries.GetDoors;

public sealed record GetDoorsQuery : IRequest<Result<IReadOnlyList<DoorDto>>>, IRequiresSystemRole
{
    SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
}
