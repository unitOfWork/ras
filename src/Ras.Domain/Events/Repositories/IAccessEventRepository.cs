using Ras.Domain.Events.Models;

namespace Ras.Domain.Events.Repositories;

/// <summary>
/// AccessEvent Repository - with change tracking enabled (append-only: events are added, never changed)
/// </summary>
public interface IAccessEventRepository
{
    void Add(AccessEvent accessEvent);
}
