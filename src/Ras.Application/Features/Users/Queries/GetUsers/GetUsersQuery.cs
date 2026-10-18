using MediatR;
using Ras.Application.Features.Users.Models;
using Ras.Application.Security;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.Users.Queries.GetUsers;

public sealed record GetUsersQuery : IRequest<Result<IReadOnlyList<UserDto>>>, IRequiresSystemRole
{
    SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
}
