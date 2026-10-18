using AutoMapper;
using MediatR;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Identity.Models;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;

namespace Ras.Application.Features.Identity.Queries.GetMyProfile;

internal sealed class GetMyProfileHandler(IIdentityProvider identity, IUserRepository userRepository, IMapper mapper) : IRequestHandler<GetMyProfileQuery, Result<MyProfileDto>>
{
    public async Task<Result<MyProfileDto>> Handle(GetMyProfileQuery request, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(identity.TenantId, identity.UserId, ct);
        if (user is null)
        {
            return Result.Failure<MyProfileDto>(UserErrors.NotFound);
        }

        return Result.Success(mapper.Map<MyProfileDto>(user) with { Email = identity.Email });
    }
}
