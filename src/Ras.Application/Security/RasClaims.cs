namespace Ras.Application.Security;

/// <summary>
/// Custom claim types carried in the access token.
/// </summary>
public static class RasClaims
{
    public const string TenantId = "tenant_id";
    public const string SystemRole = "system_role";
}
