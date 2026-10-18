using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Ras.Application.Features.Identity.Models;
using Ras.Application.Features.Identity.Ports;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Infrastructure.Identity.Credentials;

/// <summary>
/// ASP.NET Core Identity behind <see cref="ICredentialsService"/>: UserManager checks the credentials, SignInManager issues
/// the bearer tokens.
/// </summary>
internal sealed class CredentialsService(SignInManager<UserCredentials> signInManager, IPasswordHasher<UserCredentials> passwordHasher,
        IOptionsMonitor<BearerTokenOptions> bearerTokenOptions, TimeProvider timeProvider) : ICredentialsService
{
    private UserManager<UserCredentials> UserManager => signInManager.UserManager;

    public async Task<Result<Guid>> ValidateCredentialsAsync(string email, string password, CancellationToken ct)
    {
        var credentials = await UserManager.FindByEmailAsync(email);
        if (credentials is null)
        {
            passwordHasher.HashPassword(new UserCredentials(), password);
            return Result.Failure<Guid>(IdentityErrors.InvalidCredentials);
        }

        if (await UserManager.IsLockedOutAsync(credentials))
        {
            return Result.Failure<Guid>(IdentityErrors.InvalidCredentials);
        }

        if (!await UserManager.CheckPasswordAsync(credentials, password))
        {
            await UserManager.AccessFailedAsync(credentials);
            return Result.Failure<Guid>(IdentityErrors.InvalidCredentials);
        }

        await UserManager.ResetAccessFailedCountAsync(credentials);
        return Result.Success(credentials.Id);
    }

    public async Task<Result<Guid>> ValidateRefreshTokenAsync(string refreshToken, CancellationToken ct)
    {
        var ticket = bearerTokenOptions.Get(IdentityConstants.BearerScheme).RefreshTokenProtector.Unprotect(refreshToken);
        if (ticket?.Properties.ExpiresUtc is not { } expiresUtc || timeProvider.GetUtcNow() >= expiresUtc)
        {
            return Result.Failure<Guid>(IdentityErrors.InvalidRefreshToken);
        }

        var credentials = await signInManager.ValidateSecurityStampAsync(ticket.Principal);
        return credentials is null ? Result.Failure<Guid>(IdentityErrors.InvalidRefreshToken) : Result.Success(credentials.Id);
    }

    public async Task IssueTokensAsync(Guid userId, CancellationToken ct)
    {
        var credentials = await UserManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException($"Credentials {userId} disappeared during sign-in.");

        signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;
        await signInManager.SignInAsync(credentials, isPersistent: false);
    }

    public async Task<Result> CreateAsync(Guid userId, string email, string password, CancellationToken ct)
    {
        var created = await UserManager.CreateAsync(new UserCredentials { Id = userId, UserName = email, Email = email, LockoutEnabled = true }, password);
        if (created.Succeeded)
        {
            return Result.Success();
        }

        if (created.Errors.Any(error => error.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return Result.Failure(UserErrors.EmailTaken);
        }

        var errors = created.Errors
            .GroupBy(error => error.Code.StartsWith("Password", StringComparison.Ordinal) ? "password" : "email")
            .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray());
        return Result.Failure(new ValidationError(errors));
    }
}
