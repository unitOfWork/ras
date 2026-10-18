using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Migrations.Operations.Builders;

namespace Ras.Infrastructure.Persistence.Data.Partitioning;

/// <summary>
/// Turns a table created with <c>CreateTable</c> into a table range-partitioned by month.
/// </summary>
public static class PartitionMigrationExtensions
{
    private static readonly PropertyInfo _operation = typeof(OperationBuilder<CreateTableOperation>).GetProperty("Operation", BindingFlags.Instance | BindingFlags.NonPublic)!;

    public static CreateTableBuilder<TColumns> PartitionByRange<TColumns>(
        this CreateTableBuilder<TColumns> builder,
        MigrationBuilder migrationBuilder,
        Expression<Func<TColumns, object?>> partitionColumn,
        int monthsAhead = 12)
    {
        var column = ((MemberExpression)(partitionColumn.Body is UnaryExpression convert ? convert.Operand : partitionColumn.Body)).Member.Name;
        var table = (CreateTableOperation)_operation.GetValue(builder)!;

        if (table.PrimaryKey?.Columns.Contains(column) != true)
        {
            throw new InvalidOperationException($"Cannot partition '{table.Name}' by '{column}': it must be part of the primary key.");
        }

        if (table.Schema is not null || table.UniqueConstraints.Count > 0 || table.CheckConstraints.Count > 0
            || table.Columns.Any(c => c.DefaultValue is not null || c.DefaultValueSql is not null || c.ComputedColumnSql is not null))
        {
            throw new NotSupportedException(
                $"PartitionByRange on '{table.Name}' doesn't support schemas, unique or check constraints, column defaults or computed columns.");
        }

        var definitions = table.Columns.Select(c => $"\"{c.Name}\" {c.ColumnType}{(c.IsNullable ? "" : " NOT NULL")}")
            .Append($"CONSTRAINT \"{table.PrimaryKey.Name}\" PRIMARY KEY ({Quote(table.PrimaryKey.Columns)})")
            .Concat(table.ForeignKeys.Select(fk =>
                $"CONSTRAINT \"{fk.Name}\" FOREIGN KEY ({Quote(fk.Columns)}) REFERENCES \"{fk.PrincipalTable}\" ({Quote(fk.PrincipalColumns!)}) " +
                $"ON DELETE {Action(fk.OnDelete)} ON UPDATE {Action(fk.OnUpdate)}"));

        // PostgreSQL has no ALTER TABLE ... PARTITION BY, and the table is empty at this point, so it is dropped and recreated.
        migrationBuilder.Sql(
            $"DROP TABLE \"{table.Name}\";\nCREATE TABLE \"{table.Name}\" (\n    {string.Join(",\n    ", definitions)}\n) PARTITION BY RANGE (\"{column}\");");

        var now = DateTime.UtcNow;
        for (var offset = 0; offset <= monthsAhead; offset++)
        {
            var month = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(offset);
            migrationBuilder.Sql(ForMonth(table.Name, month.Year, month.Month));
        }

        migrationBuilder.Sql(Default(table.Name));
        return builder;
    }

    private static string ForMonth(string table, int year, int month)
    {
        var (nextYear, nextMonth) = month == 12 ? (year + 1, 1) : (year, month + 1);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"CREATE TABLE IF NOT EXISTS \"{table}_{year:D4}_{month:D2}\" PARTITION OF \"{table}\" FOR VALUES FROM ('{year:D4}-{month:D2}-01 00:00:00+00') TO ('{nextYear:D4}-{nextMonth:D2}-01 00:00:00+00');");
    }

    private static string Default(string table) =>
        $"CREATE TABLE IF NOT EXISTS \"{table}_default\" PARTITION OF \"{table}\" DEFAULT;";

    private static string Quote(IEnumerable<string> names) => string.Join(", ", names.Select(name => $"\"{name}\""));
    private static string Action(ReferentialAction action) => action switch
    {
        ReferentialAction.NoAction => "NO ACTION",
        ReferentialAction.SetNull => "SET NULL",
        ReferentialAction.SetDefault => "SET DEFAULT",
        _ => action.ToString().ToUpperInvariant(),
    };
}
