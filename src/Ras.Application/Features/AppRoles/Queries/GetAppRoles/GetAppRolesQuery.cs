using MediatR;
using Ras.Application.Common.Security;
using Ras.Application.Features.AppRoles.Models;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.AppRoles.Queries.GetAppRoles;

public sealed record GetAppRolesQuery : IRequest<Result<IReadOnlyList<AppRoleDto>>>, IRequiresSystemRole
{
    SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
}
