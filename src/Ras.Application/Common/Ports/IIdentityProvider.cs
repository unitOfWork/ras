using Ras.Domain.Users.Models;

namespace Ras.Application.Common.Ports;

/// <summary>
/// The authenticated caller of the current request, as proven by their access token.
/// </summary>
public interface IIdentityProvider
{
    Guid UserId { get; }
    Guid TenantId { get; }
    SystemRole SystemRole { get; }
    string Email { get; }
}
