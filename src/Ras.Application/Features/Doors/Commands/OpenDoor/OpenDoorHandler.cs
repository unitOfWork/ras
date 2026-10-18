using AutoMapper;
using MediatR;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Doors.Models;
using Ras.Application.Features.Doors.Ports;
using Ras.Domain.AppRoles.Repositories;
using Ras.Domain.Common;
using Ras.Domain.Doors.Models;
using Ras.Domain.Doors.Repositories;
using Ras.Domain.Events.Models;
using Ras.Domain.Events.Repositories;
using Ras.Domain.Users.Repositories;

namespace Ras.Application.Features.Doors.Commands.OpenDoor;

internal sealed class OpenDoorHandler(IIdentityProvider identity, IUserRepository userRepository, IDoorRepository doorRepository, IAppRoleRepository appRoleRepository, IAccessEventRepository accessEventRepository,
    ILockGateway lockGateway, IUnitOfWork unitOfWork, TimeProvider timeProvider, IMapper mapper) : IRequestHandler<OpenDoorCommand, Result<OpenDoorResponse>>
{
    public async Task<Result<OpenDoorResponse>> Handle(OpenDoorCommand request, CancellationToken ct)
    {
        var tenantId = identity.TenantId;
        var userId = identity.UserId;
        var now = timeProvider.GetUtcNow();

        var user = await userRepository.GetByIdAsync(tenantId, userId, ct)
            ?? throw new InvalidOperationException($"Authenticated user {userId} was not found in tenant {tenantId}.");

        var door = await doorRepository.GetByIdAsync(tenantId, request.DoorId, ct);
        if (door is null)
        {
            return Result.Failure<OpenDoorResponse>(DoorErrors.NotFound);
        }

        var roles = await appRoleRepository.GetByIdsAsync(tenantId, user.AppRoleIds, ct);

        var access = door.CanBeOpenedBy(user, roles);
        if (access.IsFailure)
        {
            if (access.Error == DoorErrors.AccessNotGranted)
            {
                accessEventRepository.Add(AccessEvent.Denied(tenantId, door.Id, user.Id, now));
                await unitOfWork.SaveChangesAsync(ct);
            }

            return Result.Failure<OpenDoorResponse>(access.Error);
        }

        var opened = await lockGateway.OpenAsync(door.LockId!, ct);
        if (opened.IsFailure)
        {
            accessEventRepository.Add(AccessEvent.Failed(tenantId, door.Id, user.Id, now));
            await unitOfWork.SaveChangesAsync(CancellationToken.None);
            return Result.Failure<OpenDoorResponse>(opened.Error);
        }

        var accessEvent = AccessEvent.Granted(tenantId, door.Id, user.Id, now);
        accessEventRepository.Add(accessEvent);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);
        return Result.Success(mapper.Map<OpenDoorResponse>(accessEvent));
    }
}
