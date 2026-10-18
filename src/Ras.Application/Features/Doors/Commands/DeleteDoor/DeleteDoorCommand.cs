using MediatR;
using Ras.Application.Common.Security;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.Doors.Commands.DeleteDoor;

public sealed record DeleteDoorCommand(Guid DoorId) : IRequest<Result>, IRequiresSystemRole
{
    SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
}
