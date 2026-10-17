using System.Buffers.Text;
using System.Globalization;
using System.Text;

namespace Ras.Application.Features.Events.Queries.GetEventHistory;

/// <summary>
/// The position after which the next page starts: the last item's occurred_at (UTC, round-trip format) and id, base64url
/// encoded. Opaque to clients; a keyset rather than an offset, so new events don't shift the pages being read.
/// </summary>
internal static class EventHistoryCursor
{
    private const char Separator = '|';

    public static string Encode(DateTimeOffset occurredAt, Guid id) =>
        Base64Url.EncodeToString(Encoding.UTF8.GetBytes(
            $"{occurredAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)}{Separator}{id}"));

    /// <summary>The position, or null when <paramref name="cursor"/> isn't one this API produced.</summary>
    public static (DateTimeOffset OccurredAt, Guid Id)? Decode(string cursor)
    {
        if (!Base64Url.IsValid(cursor))
        {
            return null;
        }

        var parts = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(cursor)).Split(Separator);
        return parts.Length == 2
            && DateTimeOffset.TryParseExact(parts[0], "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out var occurredAt)
            && Guid.TryParse(parts[1], out var id)
                ? (occurredAt.ToUniversalTime(), id)
                : null;
    }
}
