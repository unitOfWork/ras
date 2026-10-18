using MediatR;
using Ras.Application.Common.Security;
using Ras.Application.Features.Doors.Models;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.Doors.Commands.CreateDoor;

public sealed record CreateDoorCommand(string Name, string? LockId) : IRequest<Result<DoorDto>>, IRequiresSystemRole
{
    SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
}
