using Ras.Domain.Common;

namespace Ras.Domain.Users;

/// <summary>
/// Errors a user's request can cause on a <see cref="User"/>.
/// </summary>
public static class UserErrors
{
    public static readonly Error Deactivated = Error.Forbidden("User.Deactivated", "The user is deactivated.");
}
