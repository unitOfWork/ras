namespace Ras.Application.Features.Events.Models;

/// <summary>
/// A page of event history, newest first. <see cref="NextCursor"/> is null on the last page.
/// </summary>
public sealed record EventHistoryPage(IReadOnlyList<EventHistoryItem> Items, string? NextCursor);
