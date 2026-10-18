using MediatR;
using Ras.Application.Common.Ports;
using Ras.Domain.AppRoles.Repositories;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;

namespace Ras.Application.Features.Users.Commands.AttachRole;

internal sealed class AttachRoleHandler(IIdentityProvider identity, IUserRepository userRepository, IAppRoleReadOnlyRepository appRoleRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<AttachRoleCommand, Result>
{
    public async Task<Result> Handle(AttachRoleCommand request, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(identity.TenantId, request.UserId, ct);
        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound);
        }

        // Only read: the user, not the role, changes.
        var role = (await appRoleRepository.GetByIdsAsync(identity.TenantId, [request.AppRoleId], ct)).SingleOrDefault();
        if (role is null)
        {
            return Result.Failure(UserErrors.RoleNotFound);
        }

        // Same tenant, so this can't fail; already attached is a no-op.
        user.AttachRole(role);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
