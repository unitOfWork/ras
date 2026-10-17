using Ras.Application.Features.Identity.Models;
using Ras.Domain.Common;

namespace Ras.Application.Features.Identity.Ports;

/// <summary>
/// Everything about how a user logs in: checking credentials (with lockout) and issuing tokens.
/// </summary>
public interface ICredentialsService
{
    /// <summary>
    /// Returns the user's id on success, otherwise <see cref="IdentityErrors.InvalidCredentials"/>.
    /// </summary>
    Task<Result<Guid>> ValidateCredentialsAsync(string email, string password, CancellationToken ct);

    /// <summary>
    /// Returns the user's id if the refresh token is genuine, unexpired and not revoked (security stamp unchanged),
    /// otherwise <see cref="IdentityErrors.InvalidRefreshToken"/>.
    /// </summary>
    Task<Result<Guid>> ValidateRefreshTokenAsync(string refreshToken, CancellationToken ct);

    /// <summary>
    /// Issues the access and refresh tokens for a user who passed every login check; they are written to the response.
    /// </summary>
    Task IssueTokensAsync(Guid userId, CancellationToken ct);

    /// <summary>
    /// Creates the login of a user being created in this request, saving it together with the user (one SaveChanges).
    /// An email already registered returns <see cref="Ras.Domain.Users.Models.UserErrors.EmailTaken"/>; a password that
    /// breaks the policy returns a <see cref="ValidationError"/> under <c>password</c>.
    /// </summary>
    Task<Result> CreateAsync(Guid userId, string email, string password, CancellationToken ct);
}
