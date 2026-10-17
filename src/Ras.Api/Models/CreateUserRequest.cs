using System.Text.Json.Serialization;
using Ras.Domain.Users.Models;

namespace Ras.Api.Models;

// SystemRole as its name ("Admin", "Employee"), like every response shows it.
public sealed record CreateUserRequest(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SystemRole>))] SystemRole SystemRole);
