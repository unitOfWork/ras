using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Ras.Application.Common.Ports;
using Ras.Application.Security;
using Ras.Domain.Users.Models;

namespace Ras.Infrastructure.Identity;

/// <summary>
/// Reads the caller from the claims of the current request's access token: the other half of
/// <see cref="RasClaimsPrincipalFactory"/>, which writes those claims. Another host (e.g. a worker) registers its own provider.
/// </summary>
internal sealed class ClaimsIdentityProvider(IHttpContextAccessor httpContextAccessor) : IIdentityProvider
{
    // Built in identity claims.
    public Guid UserId => Guid.Parse(Claim(ClaimTypes.NameIdentifier));
    public string Email => Claim(ClaimTypes.Email);

    // Our custom claims added by Identity service.
    public Guid TenantId => Guid.Parse(Claim(RasClaims.TenantId));
    public SystemRole SystemRole => Enum.Parse<SystemRole>(Claim(RasClaims.SystemRole));

    private string Claim(string type)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            throw new InvalidOperationException("The current identity was read on an unauthenticated request.");
        }

        return user.FindFirstValue(type) ?? throw new InvalidOperationException($"The access token has no '{type}' claim.");
    }
}
