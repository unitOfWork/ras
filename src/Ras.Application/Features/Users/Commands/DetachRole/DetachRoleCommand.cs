using MediatR;
using Ras.Application.Common.Security;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.Users.Commands.DetachRole;

public sealed record DetachRoleCommand(Guid UserId, Guid AppRoleId) : IRequest<Result>, IRequiresSystemRole
{
    SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
}
