using Ras.Domain.Common;

namespace Ras.Application.Features.Identity.Ports;

/// <summary>
/// Everything about how a user logs in: checking credentials (with lockout) and issuing tokens.
/// </summary>
public interface ICredentialsService
{
    Task<Result<Guid>> ValidateCredentialsAsync(string email, string password, CancellationToken ct);
    Task<Result<Guid>> ValidateRefreshTokenAsync(string refreshToken, CancellationToken ct);
    Task IssueTokensAsync(Guid userId, CancellationToken ct);
    Task<Result> CreateAsync(Guid userId, string email, string password, CancellationToken ct);
}
