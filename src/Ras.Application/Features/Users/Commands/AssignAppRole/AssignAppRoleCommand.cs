using MediatR;
using Ras.Application.Security;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.Users.Commands.AssignAppRole;

public sealed record AssignAppRoleCommand(Guid UserId, Guid AppRoleId) : IRequest<Result>, IRequiresSystemRole
{
    SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
}
