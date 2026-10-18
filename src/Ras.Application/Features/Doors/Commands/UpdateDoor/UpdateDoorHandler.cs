using MediatR;
using Ras.Application.Common.Ports;
using Ras.Domain.Common;
using Ras.Domain.Doors.Models;
using Ras.Domain.Doors.Repositories;

namespace Ras.Application.Features.Doors.Commands.UpdateDoor;

/// <summary>
/// Updates a door in one save. The door's own name and lock don't count as taken, so they can be sent back unchanged.
/// </summary>
internal sealed class UpdateDoorHandler(IIdentityProvider identity, IDoorRepository doorRepository, IUnitOfWork unitOfWork, TimeProvider timeProvider)
    : IRequestHandler<UpdateDoorCommand, Result>
{
    public async Task<Result> Handle(UpdateDoorCommand request, CancellationToken ct)
    {
        var door = await doorRepository.GetByIdAsync(identity.TenantId, request.DoorId, ct);
        if (door is null)
        {
            return Result.Failure(DoorErrors.NotFound);
        }

        var name = request.Name.Trim();
        if (await doorRepository.NameExistsAsync(door.TenantId, name, door.Id, ct))
        {
            return Result.Failure(DoorErrors.NameTaken);
        }

        var lockId = request.LockId?.Trim();
        if (lockId is not null && await doorRepository.LockIdExistsAsync(lockId, door.Id, ct))
        {
            return Result.Failure(DoorErrors.LockInUse);
        }

        var updated = door.Update(name, lockId, timeProvider.GetUtcNow());
        if (updated.IsFailure)
        {
            return updated;
        }

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
