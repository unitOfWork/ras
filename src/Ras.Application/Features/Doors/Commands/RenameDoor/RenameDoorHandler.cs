using MediatR;
using Ras.Application.Common.Ports;
using Ras.Domain.Common;
using Ras.Domain.Doors.Models;
using Ras.Domain.Doors.Repositories;

namespace Ras.Application.Features.Doors.Commands.RenameDoor;

internal sealed class RenameDoorHandler(IIdentityProvider identity, IDoorRepository doors, IUnitOfWork unitOfWork, TimeProvider timeProvider)
    : IRequestHandler<RenameDoorCommand, Result>
{
    public async Task<Result> Handle(RenameDoorCommand request, CancellationToken ct)
    {
        var door = await doors.GetByIdAsync(identity.TenantId, request.DoorId, ct);
        if (door is null)
        {
            return Result.Failure(DoorErrors.NotFound);
        }

        var name = request.Name.Trim();
        if (await doors.NameExistsAsync(door.TenantId, name, door.Id, ct))
        {
            return Result.Failure(DoorErrors.NameTaken);
        }

        var renamed = door.Rename(name, timeProvider.GetUtcNow());
        if (renamed.IsFailure)
        {
            return renamed;
        }

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
