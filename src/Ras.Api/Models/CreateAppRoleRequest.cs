namespace Ras.Api.Models;

public sealed record CreateAppRoleRequest(string Name, string? Description, IReadOnlyList<Guid>? DoorIds);
