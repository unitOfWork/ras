using AutoMapper;
using MediatR;
using Ras.Application.Common.Ports;
using Ras.Application.Features.AppRoles.Models;
using Ras.Domain.AppRoles.Models;
using Ras.Domain.AppRoles.Repositories;
using Ras.Domain.Common;
using Ras.Domain.Doors.Models;
using Ras.Domain.Doors.Repositories;

namespace Ras.Application.Features.AppRoles.Commands.CreateAppRole;

internal sealed class CreateAppRoleHandler(IIdentityProvider identity, IAppRoleRepository appRoleRepository, IDoorRepository doorRepository, IUnitOfWork unitOfWork,
    TimeProvider timeProvider, IMapper mapper) : IRequestHandler<CreateAppRoleCommand, Result<AppRoleDto>>
{
    public async Task<Result<AppRoleDto>> Handle(CreateAppRoleCommand request, CancellationToken ct)
    {
        var tenantId = identity.TenantId;
        var name = request.Name.Trim();

        if (await appRoleRepository.NameExistsAsync(tenantId, name, ct))
        {
            return Result.Failure<AppRoleDto>(AppRoleErrors.NameTaken);
        }

        // Unknown, other-company and deleted doors are all simply missing: one of them is enough to save nothing.
        var granted = await doorRepository.GetByIdsAsync(tenantId, request.DoorIds, ct);
        if (granted.Count != request.DoorIds.Count)
        {
            return Result.Failure<AppRoleDto>(DoorErrors.NotFound);
        }

        var role = AppRole.Create(tenantId, name, request.Description, timeProvider.GetUtcNow());
        foreach (var door in granted)
        {
            // Same tenant and live, so this can't fail.
            role.AttachDoor(door);
        }

        appRoleRepository.Add(role);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success(mapper.Map<AppRoleDto>(role));
    }
}
