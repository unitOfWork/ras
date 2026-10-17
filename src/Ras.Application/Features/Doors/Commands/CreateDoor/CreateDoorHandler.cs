using AutoMapper;
using MediatR;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Doors.Models;
using Ras.Domain.Common;
using Ras.Domain.Doors.Models;
using Ras.Domain.Doors.Repositories;

namespace Ras.Application.Features.Doors.Commands.CreateDoor;

internal sealed class CreateDoorHandler(IIdentityProvider identity, IDoorRepository doors, IUnitOfWork unitOfWork, TimeProvider timeProvider, IMapper mapper)
    : IRequestHandler<CreateDoorCommand, Result<DoorDto>>
{
    public async Task<Result<DoorDto>> Handle(CreateDoorCommand request, CancellationToken ct)
    {
        var tenantId = identity.TenantId;
        var name = request.Name.Trim();
        var lockId = request.LockId?.Trim();

        if (await doors.NameExistsAsync(tenantId, name, excludeDoorId: null, ct))
        {
            return Result.Failure<DoorDto>(DoorErrors.NameTaken);
        }

        if (lockId is not null && await doors.LockIdExistsAsync(lockId, ct))
        {
            return Result.Failure<DoorDto>(DoorErrors.LockInUse);
        }

        var now = timeProvider.GetUtcNow();
        var door = Door.Create(tenantId, name, now);
        if (lockId is not null)
        {
            // A new door isn't deleted, so this can't fail.
            door.AssignLock(lockId, now);
        }

        doors.Add(door);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success(mapper.Map<DoorDto>(door));
    }
}
