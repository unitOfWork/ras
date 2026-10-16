using Ras.Domain.Common;

namespace Ras.Application.Features.Doors.Models;

/// <summary>
/// Errors returned by the lock gateway.
/// </summary>
public static class LockErrors
{
    public static readonly Error Unreachable = Error.Unavailable("Lock.Unreachable", "The lock did not respond. Please try again.");
}
