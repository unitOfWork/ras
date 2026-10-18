using Ras.Domain.Common;

namespace Ras.Infrastructure.Persistence.Errors;

/// <summary>
/// Conflicts detected only when saving, when no feature-specific error applies.
/// </summary>
internal static class ConcurrencyErrors
{
    public static readonly Error Conflict = Error.Conflict("Concurrency.Conflict", "The resource was changed by another request. Reload and retry.");
    public static readonly Error Duplicate = Error.Conflict("Conflict.Duplicate", "This already exists.");
}
