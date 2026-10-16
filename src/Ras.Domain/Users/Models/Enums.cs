namespace Ras.Domain.Users.Models;

/// <summary>
/// What a user can do in the system itself, independent of the doors their app roles grant.
/// </summary>
public enum SystemRole { Admin, Employee }

/// <summary>
/// Whether a user can still sign in and open doors.
/// </summary>
public enum UserStatus { Active, Deactivated }
