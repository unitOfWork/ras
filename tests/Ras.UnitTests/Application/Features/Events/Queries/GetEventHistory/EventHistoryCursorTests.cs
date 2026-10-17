using System.Buffers.Text;
using System.Text;
using Ras.Application.Features.Events.Queries.GetEventHistory;
using Xunit;

namespace Ras.UnitTests.Application.Features.Events.Queries.GetEventHistory;

public class EventHistoryCursorTests
{
    [Fact]
    public void Decode_EncodedPosition_ReturnsSamePositionInUtc()
    {
        var occurredAt = new DateTimeOffset(2026, 10, 17, 11, 30, 15, TimeSpan.FromHours(2)).AddTicks(1_234_560);
        var id = Guid.CreateVersion7();

        var decoded = EventHistoryCursor.Decode(EventHistoryCursor.Encode(occurredAt, id));

        Assert.Equal((occurredAt, id), decoded);
        Assert.Equal(TimeSpan.Zero, decoded!.Value.OccurredAt.Offset);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not base64url!")]
    [InlineData("2026-10-17T09:30:15.0000000+00:00|0199f1c2-0000-7000-8000-000000000000")]
    public void Decode_NotACursor_ReturnsNull(string cursor) => Assert.Null(EventHistoryCursor.Decode(cursor));

    [Theory]
    [InlineData("hello")]
    [InlineData("yesterday|0199f1c2-0000-7000-8000-000000000000")]
    [InlineData("2026-10-17T09:30:15.0000000+00:00|not-a-guid")]
    public void Decode_Base64UrlOfAnotherPayload_ReturnsNull(string payload) =>
        Assert.Null(EventHistoryCursor.Decode(Base64Url.EncodeToString(Encoding.UTF8.GetBytes(payload))));
}
