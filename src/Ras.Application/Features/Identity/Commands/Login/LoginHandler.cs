using MediatR;
using Ras.Application.Features.Identity.Models;
using Ras.Application.Features.Identity.Ports;
using Ras.Domain.Common;
using Ras.Domain.Users.Repositories;

namespace Ras.Application.Features.Identity.Commands.Login;

internal sealed class LoginHandler(ICredentialsService credentialsService, IUserRepository users) : IRequestHandler<LoginCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(LoginCommand request, CancellationToken ct)
    {
        var credentials = await credentialsService.ValidateCredentialsAsync(request.Email, request.Password, ct);
        if (credentials.IsFailure)
        {
            return credentials;
        }

        var user = await users.GetByCredentialsIdAsync(credentials.Value, ct) ?? throw new InvalidOperationException($"Credentials {credentials.Value} have no matching user.");

        if (user.EnsureActive().IsFailure)
        {
            return Result.Failure<Guid>(IdentityErrors.InvalidCredentials);
        }

        await credentialsService.IssueTokensAsync(user.Id, ct);
        return Result.Success(user.Id);
    }
}
