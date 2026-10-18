using MediatR;
using Ras.Application.Features.Identity.Models;
using Ras.Application.Features.Identity.Ports;
using Ras.Domain.Common;
using Ras.Domain.Users.Repositories;

namespace Ras.Application.Features.Identity.Commands.Refresh;

internal sealed class RefreshHandler(ICredentialsService credentialsService, IUserRepository userRepository) : IRequestHandler<RefreshCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(RefreshCommand request, CancellationToken ct)
    {
        var credentials = await credentialsService.ValidateRefreshTokenAsync(request.RefreshToken, ct);
        if (credentials.IsFailure)
        {
            return credentials;
        }

        var user = await userRepository.GetByCredentialsIdAsync(credentials.Value, ct) ?? throw new InvalidOperationException($"Credentials {credentials.Value} have no matching user.");

        if (user.EnsureActive().IsFailure)
        {
            return Result.Failure<Guid>(IdentityErrors.InvalidRefreshToken);
        }

        await credentialsService.IssueTokensAsync(user.Id, ct);
        return Result.Success(user.Id);
    }
}
