using AutoMapper;
using MediatR;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Identity.Models;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;

namespace Ras.Application.Features.Identity.Queries.GetMe;

internal sealed class GetMeHandler(IIdentityProvider identity, IUserRepository users, IMapper mapper) : IRequestHandler<GetMeQuery, Result<MeDto>>
{
    public async Task<Result<MeDto>> Handle(GetMeQuery request, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(identity.TenantId, identity.UserId, ct);
        if (user is null)
        {
            return Result.Failure<MeDto>(UserErrors.NotFound);
        }

        return Result.Success(mapper.Map<MeDto>(user) with { Email = identity.Email });
    }
}
