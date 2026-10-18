using MediatR;
using Ras.Application.Common.Security;
using Ras.Application.Features.Users.Models;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.Users.Queries.GetUsers;

public sealed record GetUsersQuery : IRequest<Result<IReadOnlyList<UserDto>>>, IRequiresSystemRole
{
    SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
}
