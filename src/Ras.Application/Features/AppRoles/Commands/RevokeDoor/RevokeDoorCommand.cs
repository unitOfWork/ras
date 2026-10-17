using MediatR;
using Ras.Application.Security;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.AppRoles.Commands.RevokeDoor;

public sealed record RevokeDoorCommand(Guid AppRoleId, Guid DoorId) : IRequest<Result>, IRequiresSystemRole
{
    SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
}
