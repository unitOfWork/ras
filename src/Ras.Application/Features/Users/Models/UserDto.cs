namespace Ras.Application.Features.Users.Models;

/// <summary>
/// A user as admins manage it. SystemRole and Status are their enum names.
/// </summary>
public sealed record UserDto(
    Guid Id, string Email, string FirstName, string LastName, string SystemRole, string Status, IReadOnlyList<Guid> AppRoleIds, DateTimeOffset CreatedAt);
