using System.Buffers.Text;
using System.Globalization;
using System.Text;

namespace Ras.Application.Features.Events.Queries.GetEventHistory;

/// <summary>
/// Cursor pagination : Encodes using parameters of last item, decodes to retrieve the params for next page.  
/// </summary>
internal static class EventHistoryCursor
{
    private const char Separator = '|';

    public static string Encode(DateTimeOffset occurredAt, Guid id) =>
        Base64Url.EncodeToString(Encoding.UTF8.GetBytes(
            $"{occurredAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)}{Separator}{id}"));

    public static (DateTimeOffset OccurredAt, Guid Id)? Decode(string cursor)
    {
        if (!Base64Url.IsValid(cursor))
        {
            return null;
        }

        var parts = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(cursor)).Split(Separator);
        return parts.Length == 2
            && DateTimeOffset.TryParseExact(parts[0], "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out var occurredAt)
            && Guid.TryParse(parts[1], out var id) ? (occurredAt.ToUniversalTime(), id) : null;
    }
}
