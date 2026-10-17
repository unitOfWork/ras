using MediatR;
using Ras.Application.Features.AppRoles.Models;
using Ras.Application.Security;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.AppRoles.Commands.CreateAppRole;

public sealed record CreateAppRoleCommand(string Name, string? Description, IReadOnlyList<Guid> DoorIds) : IRequest<Result<AppRoleDto>>, IRequiresSystemRole
{
    SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
}
