using MediatR;
using Ras.Application.Common.Ports;
using Ras.Domain.AppRoles.Models;
using Ras.Domain.AppRoles.Repositories;
using Ras.Domain.Common;
using Ras.Domain.Doors.Models;
using Ras.Domain.Doors.Repositories;

namespace Ras.Application.Features.AppRoles.Commands.AttachDoor;

internal sealed class AttachDoorHandler(IIdentityProvider identity, IAppRoleRepository appRoleRepository, IDoorRepository doorRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<AttachDoorCommand, Result>
{
    public async Task<Result> Handle(AttachDoorCommand request, CancellationToken ct)
    {
        var role = await appRoleRepository.GetByIdAsync(identity.TenantId, request.AppRoleId, ct);
        if (role is null)
        {
            return Result.Failure(AppRoleErrors.NotFound);
        }

        var door = await doorRepository.GetByIdAsync(identity.TenantId, request.DoorId, ct);
        if (door is null)
        {
            return Result.Failure(DoorErrors.NotFound);
        }

        // Same tenant and live (the query filter hides deleted doors), so this can't fail; already attached is a no-op.
        role.AttachDoor(door);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
