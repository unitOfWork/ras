using Ras.Domain.Events.Models;

namespace Ras.Domain.Events.Repositories;

/// <summary>
/// Stores <see cref="AccessEvent"/>s. Append-only: events are added, never changed.
/// </summary>
public interface IAccessEventRepository
{
    void Add(AccessEvent accessEvent);
}
