namespace Ras.Application.Features.Identity.Models;

/// <summary>
/// The caller's own profile.
/// </summary>
public sealed record MyProfileDto(Guid Id, string Email, string FirstName, string LastName, Guid TenantId, string SystemRole, string Status);
