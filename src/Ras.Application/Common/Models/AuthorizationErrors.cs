using Ras.Domain.Common;
using Ras.Domain.Users.Models;

namespace Ras.Application.Common.Models;

/// <summary>
/// Errors raised when the caller isn't allowed to send a request.
/// </summary>
public static class AuthorizationErrors
{
    public const string SystemRoleRequiredCode = "Authorization.SystemRoleRequired";

    public static Error SystemRoleRequired(SystemRole role) =>
        Error.Forbidden(SystemRoleRequiredCode, $"This action requires the {role} role.");
}
