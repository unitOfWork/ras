using Ras.Application.Features.Users.Models;

namespace Ras.Application.Features.Users.Ports;

/// <summary>
/// Reads the users list straight into its response shape: the email lives in the credentials table, not on the User aggregate.
/// </summary>
public interface IUserListReader
{
    /// <summary>The tenant's users ordered by last name, then first name; deactivated users included.</summary>
    Task<IReadOnlyList<UserDto>> GetAllAsync(Guid tenantId, CancellationToken ct);
}
