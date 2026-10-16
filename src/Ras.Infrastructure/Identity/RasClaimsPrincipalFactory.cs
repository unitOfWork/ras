using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Ras.Domain.Users.Models;
using Ras.Infrastructure.Persistence;

namespace Ras.Infrastructure.Identity;

/// <summary>
/// Adds the domain User's tenant and system role to the claims Identity puts in the token.
/// App roles are not included: door access is checked against the database when a door is opened.
/// </summary>
internal sealed class RasClaimsPrincipalFactory(UserManager<UserCredentials> userManager, IOptions<IdentityOptions> optionsAccessor, AppDbContext dbContext)
    : UserClaimsPrincipalFactory<UserCredentials>(userManager, optionsAccessor)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(UserCredentials user)
    {
        var identity = await base.GenerateClaimsAsync(user);

        // Credentials and User share the same Id (1:1), so the User always exists.
        var domainUser = await dbContext.Set<User>()
            .AsNoTracking()
            .Where(domainUser => domainUser.Id == user.Id)
            .Select(domainUser => new { domainUser.TenantId, domainUser.SystemRole })
            .SingleAsync();

        identity.AddClaim(new Claim(RasClaims.TenantId, domainUser.TenantId.ToString()));
        identity.AddClaim(new Claim(RasClaims.SystemRole, domainUser.SystemRole.ToString()));

        return identity;
    }
}

internal sealed class RasClaims
{
    public const string TenantId = "tenant_id";
    public const string SystemRole = "system_role";
}
