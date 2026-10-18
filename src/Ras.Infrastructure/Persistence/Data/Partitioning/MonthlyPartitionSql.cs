using System.Globalization;

namespace Ras.Infrastructure.Persistence.Data.Partitioning;

/// <summary>
/// Builds the SQL for monthly range partitions. Boundaries are UTC and every statement is idempotent (<c>IF NOT EXISTS</c>).
/// </summary>
public static class MonthlyPartitionSql
{
    public static string ForMonth(string table, int year, int month)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(month, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(month, 12);

        var (nextYear, nextMonth) = month == 12 ? (year + 1, 1) : (year, month + 1);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"CREATE TABLE IF NOT EXISTS \"{table}_{year:D4}_{month:D2}\" PARTITION OF \"{table}\" FOR VALUES FROM ('{year:D4}-{month:D2}-01 00:00:00+00') TO ('{nextYear:D4}-{nextMonth:D2}-01 00:00:00+00');");
    }

    public static string Default(string table) =>
        $"CREATE TABLE IF NOT EXISTS \"{table}_default\" PARTITION OF \"{table}\" DEFAULT;";
}
