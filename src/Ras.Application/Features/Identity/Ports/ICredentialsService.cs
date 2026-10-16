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
    /// Issues the access and refresh tokens for a user who passed every login check; they are written to the response.
    /// </summary>
    Task IssueTokensAsync(Guid userId, CancellationToken ct);
}
