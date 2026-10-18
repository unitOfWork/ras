using MediatR;
using Ras.Application.Common.Ports;
using Ras.Domain.AppRoles.Models;
using Ras.Domain.AppRoles.Repositories;
using Ras.Domain.Common;

namespace Ras.Application.Features.AppRoles.Commands.DetachDoor;

internal sealed class DetachDoorHandler(IIdentityProvider identity, IAppRoleRepository appRoleRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<DetachDoorCommand, Result>
{
    public async Task<Result> Handle(DetachDoorCommand request, CancellationToken ct)
    {
        var role = await appRoleRepository.GetByIdAsync(identity.TenantId, request.AppRoleId, ct);
        if (role is null)
        {
            return Result.Failure(AppRoleErrors.NotFound);
        }

        role.DetachDoor(request.DoorId);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
