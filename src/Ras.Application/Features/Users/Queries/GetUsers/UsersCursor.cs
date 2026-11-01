using System.Buffers.Text;
using System.Text.Json;

namespace Ras.Application.Features.Users.Queries.GetUsers;

/// <summary>
/// Cursor pagination : Encodes using parameters of last item, decodes to retrieve the params for next page.
/// JSON inside, not a separator like the event cursor: a name can contain any character.
/// </summary>
internal static class UsersCursor
{
    public static string Encode(string lastName, string firstName, Guid id) =>
        Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(new UsersCursorPosition(lastName, firstName, id)));

    public static (string LastName, string FirstName, Guid Id)? Decode(string cursor)
    {
        if (!Base64Url.IsValid(cursor))
        {
            return null;
        }

        try
        {
            var position = JsonSerializer.Deserialize<UsersCursorPosition>(Base64Url.DecodeFromChars(cursor));
            return position is { LastName: not null, FirstName: not null } ? (position.LastName, position.FirstName, position.Id) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

internal sealed record UsersCursorPosition(string LastName, string FirstName, Guid Id);
