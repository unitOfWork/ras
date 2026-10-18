using MediatR;
using Ras.Application.Common.Ports;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;

namespace Ras.Application.Features.Users.Commands.DeactivateUser;

/// <summary>
/// Immediate: login, refresh and opening a door all check the status, so tokens issued before stop working too.
/// </summary>
internal sealed class DeactivateUserHandler(IIdentityProvider identity, IUserRepository userRepository, IUnitOfWork unitOfWork, TimeProvider timeProvider)
    : IRequestHandler<DeactivateUserCommand, Result>
{
    public async Task<Result> Handle(DeactivateUserCommand request, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(identity.TenantId, request.UserId, ct);
        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound);
        }

        // An admin locking themselves out could leave the company without one.
        if (user.Id == identity.UserId)
        {
            return Result.Failure(UserErrors.CannotDeactivateSelf);
        }

        user.Deactivate(timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
