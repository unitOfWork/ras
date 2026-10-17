using Ras.Application.Common.Models;
using Ras.Domain.AppRoles.Models;
using Ras.Domain.Common;
using Ras.Domain.Doors.Models;
using Ras.Domain.Users.Models;

namespace Ras.Infrastructure.Persistence;

/// <summary>
/// The error a unique-index violation reports: the same one the handler's own check returns, so a race lost at save time
/// answers like the check would have.
/// </summary>
internal static class UniqueIndexErrors
{
    // Index names as created by the migrations (snake_case). A new unique index gets its error here; one that isn't
    // listed reports Conflict.Duplicate.
    private static readonly Dictionary<string, Error> _byIndex = new(StringComparer.Ordinal)
    {
        ["ix_doors_tenant_id_name"] = DoorErrors.NameTaken,
        ["ix_doors_lock_id"] = DoorErrors.LockInUse,
        ["ix_app_roles_tenant_id_name"] = AppRoleErrors.NameTaken,
        ["ix_user_credentials_normalized_email"] = UserErrors.EmailTaken,
    };

    public static Error For(string? indexName) =>
        indexName is not null && _byIndex.TryGetValue(indexName, out var error) ? error : ConcurrencyErrors.Duplicate;
}
