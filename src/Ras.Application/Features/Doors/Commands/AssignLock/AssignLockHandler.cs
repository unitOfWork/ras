using MediatR;
using Ras.Application.Common.Ports;
using Ras.Domain.Common;
using Ras.Domain.Doors.Models;
using Ras.Domain.Doors.Repositories;

namespace Ras.Application.Features.Doors.Commands.AssignLock;

internal sealed class AssignLockHandler(IIdentityProvider identity, IDoorRepository doors, IUnitOfWork unitOfWork, TimeProvider timeProvider) : IRequestHandler<AssignLockCommand, Result>
{
    public async Task<Result> Handle(AssignLockCommand request, CancellationToken ct)
    {
        var door = await doors.GetByIdAsync(identity.TenantId, request.DoorId, ct);
        if (door is null)
        {
            return Result.Failure(DoorErrors.NotFound);
        }

        var lockId = request.LockId.Trim();
        if (await doors.LockIdExistsAsync(lockId, ct))
        {
            return Result.Failure(DoorErrors.LockInUse);
        }

        var assigned = door.AssignLock(lockId, timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
