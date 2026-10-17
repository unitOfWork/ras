namespace Ras.Application.Common.Models;

/// <summary>
/// A page of any list endpoint, keyset-paged: send <see cref="NextCursor"/> back for the next page; it is null on the last one.
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, string? NextCursor);
