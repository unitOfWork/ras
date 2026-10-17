using Ras.Domain.AppRoles.Models;

namespace Ras.Domain.AppRoles.Repositories;

/// <summary>
/// Loads <see cref="AppRole"/> aggregates. Methods are added per use case.
/// </summary>
public interface IAppRoleRepository : IAppRoleReadOnlyRepository
{
    void Add(AppRole role);
}
