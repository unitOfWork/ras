namespace Ras.Domain.Users.Models;

/// <summary>
/// Links a <see cref="User"/> to one of their app roles; created and removed only through the user.
/// </summary>
public sealed class UserAppRole
{
    internal UserAppRole(Guid userId, Guid appRoleId)
    {
        UserId = userId;
        AppRoleId = appRoleId;
    }

    public Guid UserId { get; private set; }
    public Guid AppRoleId { get; private set; }
}
