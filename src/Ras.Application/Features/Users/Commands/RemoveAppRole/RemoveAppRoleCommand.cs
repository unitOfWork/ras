using MediatR;
using Ras.Application.Security;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.Users.Commands.RemoveAppRole;

public sealed record RemoveAppRoleCommand(Guid UserId, Guid AppRoleId) : IRequest<Result>, IRequiresSystemRole
{
    SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
}
