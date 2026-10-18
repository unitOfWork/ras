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

        var doors = await doorRepository.GetByIdsAsync(tenantId, request.DoorIds, ct);
        if (doors.Count != request.DoorIds.Count)
        {
            return Result.Failure<AppRoleDto>(DoorErrors.NotFound);
        }

        var role = AppRole.Create(tenantId, name, request.Description, timeProvider.GetUtcNow());
        foreach (var door in doors)
        {
            role.AttachDoor(door);
        }

        appRoleRepository.Add(role);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success(mapper.Map<AppRoleDto>(role));
    }
}
