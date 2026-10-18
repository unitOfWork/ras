using AutoMapper;
using MediatR;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Doors.Models;
using Ras.Domain.Common;
using Ras.Domain.Doors.Repositories;
using Ras.Domain.Users.Repositories;

namespace Ras.Application.Features.Doors.Queries.GetMyDoors;

/// <summary>
/// Lists the doors the caller's app roles grant. A deactivated user gets 403, the same rule as opening.
/// </summary>
internal sealed class GetMyDoorsHandler(IIdentityProvider identity, IUserRepository userRepository, IDoorReadOnlyRepository doorRepository, IMapper mapper)
    : IRequestHandler<GetMyDoorsQuery, Result<IReadOnlyList<MyDoorDto>>>
{
    public async Task<Result<IReadOnlyList<MyDoorDto>>> Handle(GetMyDoorsQuery request, CancellationToken ct)
    {
        var tenantId = identity.TenantId;
        var userId = identity.UserId;

        // The token proved this user exists in this tenant: not finding them is a bug.
        var user = await userRepository.GetByIdAsync(tenantId, userId, ct)
            ?? throw new InvalidOperationException($"Authenticated user {userId} was not found in tenant {tenantId}.");

        var active = user.EnsureActive();
        if (active.IsFailure)
        {
            return Result.Failure<IReadOnlyList<MyDoorDto>>(active.Error);
        }

        var openable = await doorRepository.GetOpenableByUserAsync(tenantId, userId, ct);
        return Result.Success(mapper.Map<IReadOnlyList<MyDoorDto>>(openable));
    }
}
