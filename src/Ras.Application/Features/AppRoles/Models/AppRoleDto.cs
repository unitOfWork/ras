namespace Ras.Application.Features.AppRoles.Models;

/// <summary>
/// An app role as admins manage it, with the doors it grants.
/// </summary>
public sealed record AppRoleDto(Guid Id, string Name, string? Description, IReadOnlyList<Guid> DoorIds, DateTimeOffset CreatedAt);
