using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Doors.Models;
using Ras.Application.Features.Doors.Ports;
using Ras.Domain.AppRoles.Repositories;
using Ras.Domain.Common;
using Ras.Domain.Doors.Models;
using Ras.Domain.Doors.Policies;
using Ras.Domain.Doors.Repositories;
using Ras.Domain.Events.Models;
using Ras.Domain.Events.Repositories;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;

namespace Ras.Application.Features.Doors.Commands.OpenDoor;

/// <summary>
/// Opens a door for the caller. Only real attempts on an openable door are recorded: a missing permission as
/// <c>denied</c>, an unanswered lock as <c>failed</c>, an open as <c>granted</c>. One save per request.
/// </summary>
internal sealed partial class OpenDoorHandler(IIdentityProvider identity, IUserRepository userRepository, IDoorRepository doorRepository, IAppRoleRepository appRoleRepository, IAccessEventRepository accessEventRepository,
    ILockGateway lockGateway, IUnitOfWork unitOfWork, TimeProvider timeProvider, IMapper mapper, ILogger<OpenDoorHandler> logger) : IRequestHandler<OpenDoorCommand, Result<OpenDoorResponse>>
{
    public async Task<Result<OpenDoorResponse>> Handle(OpenDoorCommand request, CancellationToken ct)
    {
        var tenantId = identity.TenantId;
        var userId = identity.UserId;
        var now = timeProvider.GetUtcNow();

        // The token proved this user exists in this tenant: not finding them is a bug.
        var user = await userRepository.GetByIdAsync(tenantId, userId, ct)
            ?? throw new InvalidOperationException($"Authenticated user {userId} was not found in tenant {tenantId}.");

        var door = await doorRepository.GetByIdAsync(tenantId, request.DoorId, ct);
        if (door is null)
        {
            return Result.Failure<OpenDoorResponse>(DoorErrors.NotFound);
        }

        var roles = await appRoleRepository.GetByIdsAsync(tenantId, user.AppRoleIds, ct);

        var access = DoorAccessPolicy.CanOpen(user, door, roles);
        if (access.IsFailure)
        {
            if (access.Error == DoorErrors.AccessNotGranted)
            {
                await RecordAsync(AccessEvent.Denied(tenantId, door.Id, user.Id, now), ct);
            }
            else if (access.Error == UserErrors.Deactivated)
            {
                // A security signal (e.g. a former employee), logged rather than stored as an event.
                LogDeactivatedUserAttempt(user.Id, door.Id);
            }

            return Result.Failure<OpenDoorResponse>(access.Error);
        }

        var opened = await lockGateway.OpenAsync(door.LockId!, ct);
        if (opened.IsFailure)
        {
            await RecordAsync(AccessEvent.Failed(tenantId, door.Id, user.Id, now), CancellationToken.None);
            return Result.Failure<OpenDoorResponse>(opened.Error);
        }

        var granted = AccessEvent.Granted(tenantId, door.Id, user.Id, now);
        // The door is already open: the event is saved even if the client went away in the meantime.
        await RecordAsync(granted, CancellationToken.None);
        return Result.Success(mapper.Map<OpenDoorResponse>(granted));
    }

    private async Task RecordAsync(AccessEvent accessEvent, CancellationToken ct)
    {
        accessEventRepository.Add(accessEvent);
        await unitOfWork.SaveChangesAsync(ct);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Deactivated user {UserId} tried to open door {DoorId}.")]
    private partial void LogDeactivatedUserAttempt(Guid userId, Guid doorId);
}
