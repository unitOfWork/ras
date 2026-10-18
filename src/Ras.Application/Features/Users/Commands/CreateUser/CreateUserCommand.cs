using MediatR;
using Ras.Application.Common.Security;
using Ras.Application.Features.Users.Models;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.Users.Commands.CreateUser;

public sealed record CreateUserCommand(string Email, string Password, string FirstName, string LastName, SystemRole SystemRole)
    : IRequest<Result<UserDto>>, IRequiresSystemRole
{
    SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;
}
