using Ras.Infrastructure.Persistence.Data.Partitioning;
using Xunit;

namespace Ras.UnitTests.Infrastructure.Persistence.Data.Partitioning;

public class MonthlyPartitionSqlTests
{
    [Fact]
    public void ForMonth_SingleDigitMonth_NamesPartitionWithZeroPaddedMonth()
    {
        var sql = MonthlyPartitionSql.ForMonth("events", 2026, 1);

        Assert.Contains("\"events_2026_01\" PARTITION OF \"events\"", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void ForMonth_AnyMonth_BothBoundariesAreUtc()
    {
        var sql = MonthlyPartitionSql.ForMonth("events", 2026, 10);

        Assert.Contains("FROM ('2026-10-01 00:00:00+00') TO ('2026-11-01 00:00:00+00')", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void ForMonth_December_UpperBoundIsJanuaryOfNextYear()
    {
        var sql = MonthlyPartitionSql.ForMonth("events", 2026, 12);

        Assert.Equal(
            "CREATE TABLE IF NOT EXISTS \"events_2026_12\" PARTITION OF \"events\" FOR VALUES FROM ('2026-12-01 00:00:00+00') TO ('2027-01-01 00:00:00+00');",
            sql);
    }

    [Fact]
    public void ForMonth_AnyMonth_IsIdempotent()
    {
        var sql = MonthlyPartitionSql.ForMonth("events", 2026, 5);

        Assert.StartsWith("CREATE TABLE IF NOT EXISTS ", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void Default_Table_CreatesDefaultPartition()
    {
        var sql = MonthlyPartitionSql.Default("events");

        Assert.Equal("CREATE TABLE IF NOT EXISTS \"events_default\" PARTITION OF \"events\" DEFAULT;", sql);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void ForMonth_MonthOutsideOneToTwelve_Throws(int month) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => MonthlyPartitionSql.ForMonth("events", 2026, month));
}
