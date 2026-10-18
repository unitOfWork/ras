using MediatR;
using Ras.Application.Common.Ports;
using Ras.Domain.Common;
using Ras.Domain.Doors.Models;
using Ras.Domain.Doors.Repositories;

namespace Ras.Application.Features.Doors.Commands.DeleteDoor;

internal sealed class DeleteDoorHandler(IIdentityProvider identity, IDoorRepository doorRepository, IUnitOfWork unitOfWork, TimeProvider timeProvider)
    : IRequestHandler<DeleteDoorCommand, Result>
{
    public async Task<Result> Handle(DeleteDoorCommand request, CancellationToken ct)
    {
        var door = await doorRepository.GetByIdAsync(identity.TenantId, request.DoorId, ct);
        if (door is null)
        {
            return Result.Failure(DoorErrors.NotFound);
        }

        door.SoftDelete(timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
