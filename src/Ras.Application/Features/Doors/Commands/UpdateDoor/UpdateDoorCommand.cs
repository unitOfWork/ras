using MediatR;
using Ras.Application.Common.Security;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.Doors.Commands.UpdateDoor;

/// <summary>
/// Every editable field of a door. A null <see cref="LockId"/> keeps the current lock.
/// </summary>
public sealed record UpdateDoorCommand(Guid DoorId, string Name, string? LockId) : IRequest<Result>, IRequiresSystemRole
{
    SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
}
