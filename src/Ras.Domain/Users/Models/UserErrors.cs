using Ras.Domain.Common;

namespace Ras.Domain.Users.Models;

/// <summary>
/// Errors a request can cause on a <see cref="User"/>.
/// </summary>
public static class UserErrors
{
    public static readonly Error NotFound = Error.NotFound("User.NotFound", "The user does not exist.");
    public static readonly Error Deactivated = Error.Forbidden("User.Deactivated", "The user is deactivated.");
    public static readonly Error EmailTaken = Error.Conflict("User.EmailTaken", "A user with this email already exists.");
    public static readonly Error CannotDeactivateSelf = Error.Conflict("User.CannotDeactivateSelf", "You cannot deactivate yourself.");
    public static readonly Error RoleNotFound = Error.NotFound("User.RoleNotFound", "The app role does not exist in this tenant.");
}
