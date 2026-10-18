using AutoMapper;
using MediatR;
using Ras.Application.Common.Ports;
using Ras.Application.Features.AppRoles.Models;
using Ras.Domain.AppRoles.Repositories;
using Ras.Domain.Common;

namespace Ras.Application.Features.AppRoles.Queries.GetAppRoles;

internal sealed class GetAppRolesHandler(IIdentityProvider identity, IAppRoleReadOnlyRepository appRoleRepository, IMapper mapper)
    : IRequestHandler<GetAppRolesQuery, Result<IReadOnlyList<AppRoleDto>>>
{
    public async Task<Result<IReadOnlyList<AppRoleDto>>> Handle(GetAppRolesQuery request, CancellationToken ct)
    {
        var roles = await appRoleRepository.GetAllAsync(identity.TenantId, ct);
        return Result.Success(mapper.Map<IReadOnlyList<AppRoleDto>>(roles));
    }
}
