using Ras.Domain.Common;

namespace Ras.Application.Features.Identity.Models;

/// <summary>
/// Errors a request can cause in the Identity feature.
/// </summary>
public static class IdentityErrors
{
    public static readonly Error InvalidCredentials = Error.Unauthorized("Identity.InvalidCredentials", "Invalid email or password.");
    public static readonly Error InvalidRefreshToken = Error.Unauthorized("Identity.InvalidRefreshToken", "The refresh token is invalid or expired.");
}
