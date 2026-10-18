using AutoMapper;
using MediatR;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Users.Models;
using Ras.Domain.Common;
using Ras.Domain.Users.Repositories;

namespace Ras.Application.Features.Users.Queries.GetUsers;

internal sealed class GetUsersHandler(IIdentityProvider identity, IUserReadOnlyRepository userRepository, IMapper mapper)
    : IRequestHandler<GetUsersQuery, Result<IReadOnlyList<UserDto>>>
{
    public async Task<Result<IReadOnlyList<UserDto>>> Handle(GetUsersQuery request, CancellationToken ct)
    {
        var users = await userRepository.GetAllAsync(identity.TenantId, ct);
        return Result.Success(mapper.Map<IReadOnlyList<UserDto>>(users));
    }
}
