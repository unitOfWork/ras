using MediatR;
using Ras.Application.Common.Security;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.AppRoles.Commands.AttachDoor;

public sealed record AttachDoorCommand(Guid AppRoleId, Guid DoorId) : IRequest<Result>, IRequiresSystemRole
{
    SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
}
