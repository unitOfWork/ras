using Ras.Domain.Users.Models;

namespace Ras.Application.Common.Security;

/// <summary>
/// Marks a request that only callers with a given system role may send. Commands opt in explicitly, e.g.
/// <c>SystemRole IRequiresSystemRole.RequiredRole => SystemRole.Admin;</c>
/// </summary>
public interface IRequiresSystemRole
{
    SystemRole RequiredRole { get; }
}
