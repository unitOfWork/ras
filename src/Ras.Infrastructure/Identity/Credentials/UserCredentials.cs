using Microsoft.AspNetCore.Identity;

namespace Ras.Infrastructure.Identity.Credentials;

/// <summary>
/// How a domain User logs in: email, password hash, security stamp, lockout. Same Id as the User (1:1).
/// </summary>
public sealed class UserCredentials : IdentityUser<Guid>;
