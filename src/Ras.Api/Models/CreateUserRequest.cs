using System.Text.Json.Serialization;
using Ras.Domain.Users.Models;

namespace Ras.Api.Models;

public sealed record CreateUserRequest(string Email, string Password, string FirstName, string LastName,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SystemRole>))] SystemRole SystemRole);
