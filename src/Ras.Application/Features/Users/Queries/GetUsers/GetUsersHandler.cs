using MediatR;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Users.Models;
using Ras.Application.Features.Users.Ports;
using Ras.Domain.Common;

namespace Ras.Application.Features.Users.Queries.GetUsers;

internal sealed class GetUsersHandler(IIdentityProvider identity, IUserListReader users)
    : IRequestHandler<GetUsersQuery, Result<IReadOnlyList<UserDto>>>
{
    public async Task<Result<IReadOnlyList<UserDto>>> Handle(GetUsersQuery request, CancellationToken ct) =>
        Result.Success(await users.GetAllAsync(identity.TenantId, ct));
}
