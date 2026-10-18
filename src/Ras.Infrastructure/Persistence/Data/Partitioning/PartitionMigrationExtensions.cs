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
    // CreateTableBuilder only exposes its CreateTableOperation through the protected OperationBuilder<T>.Operation property,
    // so it is read via reflection. The integration tests apply the migrations and guard against EF renaming it.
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

        // The recreated table only carries columns, primary key and foreign keys; fail loudly rather than drop anything else.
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
            migrationBuilder.Sql(MonthlyPartitionSql.ForMonth(table.Name, month.Year, month.Month));
        }

        migrationBuilder.Sql(MonthlyPartitionSql.Default(table.Name));
        return builder;
    }

    // Private helpers used to generate SQL for the partitioning.
    private static string Quote(IEnumerable<string> names) => string.Join(", ", names.Select(name => $"\"{name}\""));
    private static string Action(ReferentialAction action) => action switch
    {
        ReferentialAction.NoAction => "NO ACTION",
        ReferentialAction.SetNull => "SET NULL",
        ReferentialAction.SetDefault => "SET DEFAULT",
        _ => action.ToString().ToUpperInvariant(),
    };
}
