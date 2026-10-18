namespace Ras.Domain.Users.Models;

/// <summary>
/// A user with the email of its credentials, read for the users list.
/// </summary>
public sealed record UserDetails(
    Guid Id, string Email, string FirstName, string LastName, SystemRole SystemRole, UserStatus Status, IReadOnlyList<Guid> AppRoleIds, DateTimeOffset CreatedAt);
