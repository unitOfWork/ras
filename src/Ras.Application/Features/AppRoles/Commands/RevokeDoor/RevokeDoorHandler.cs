using MediatR;
using Ras.Application.Common.Ports;
using Ras.Domain.AppRoles.Models;
using Ras.Domain.AppRoles.Repositories;
using Ras.Domain.Common;

namespace Ras.Application.Features.AppRoles.Commands.RevokeDoor;

internal sealed class RevokeDoorHandler(IIdentityProvider identity, IAppRoleRepository appRoles, IUnitOfWork unitOfWork)
    : IRequestHandler<RevokeDoorCommand, Result>
{
    public async Task<Result> Handle(RevokeDoorCommand request, CancellationToken ct)
    {
        var role = await appRoles.GetByIdAsync(identity.TenantId, request.AppRoleId, ct);
        if (role is null)
        {
            return Result.Failure(AppRoleErrors.NotFound);
        }

        // The door isn't loaded: a door that isn't granted (unknown, deleted, other tenant) is simply a no-op.
        role.RevokeDoor(request.DoorId);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
