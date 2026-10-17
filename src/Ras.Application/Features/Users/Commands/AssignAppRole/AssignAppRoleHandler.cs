using MediatR;
using Ras.Application.Common.Ports;
using Ras.Domain.AppRoles.Repositories;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;

namespace Ras.Application.Features.Users.Commands.AssignAppRole;

internal sealed class AssignAppRoleHandler(IIdentityProvider identity, IUserRepository users, IAppRoleReadOnlyRepository appRoles, IUnitOfWork unitOfWork)
    : IRequestHandler<AssignAppRoleCommand, Result>
{
    public async Task<Result> Handle(AssignAppRoleCommand request, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(identity.TenantId, request.UserId, ct);
        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound);
        }

        // Only read: the user, not the role, changes.
        var role = (await appRoles.GetByIdsAsync(identity.TenantId, [request.AppRoleId], ct)).SingleOrDefault();
        if (role is null)
        {
            return Result.Failure(UserErrors.RoleNotFound);
        }

        // Same tenant, so this can't fail; already assigned is a no-op.
        user.AssignRole(role);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
