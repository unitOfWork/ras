using MediatR;
using Ras.Application.Common.Ports;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;

namespace Ras.Application.Features.Users.Commands.DetachRole;

/// <summary>
/// Takes effect on the user's next request: access is checked against the database, not the token.
/// </summary>
internal sealed class DetachRoleHandler(IIdentityProvider identity, IUserRepository userRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<DetachRoleCommand, Result>
{
    public async Task<Result> Handle(DetachRoleCommand request, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(identity.TenantId, request.UserId, ct);
        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound);
        }

        // The role isn't loaded: one the user doesn't have (unknown, other tenant) is simply a no-op.
        user.DetachRole(request.AppRoleId);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
