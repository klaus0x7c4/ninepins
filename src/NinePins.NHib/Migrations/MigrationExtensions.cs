using FluentMigrator.Builders;
using FluentMigrator.Builders.Create.Table;
using FluentMigrator.Infrastructure;

namespace NinePins.NHib.Migrations;

/// <summary>
/// column types as expected by <see cref="NinePinsSQLiteDialect"/>, so the mapping validates against the
/// migrated schema (ADR-0006, ADR-0014)
/// </summary>
internal static class MigrationExtensions
{
    /// <summary>
    /// columns of <see cref="Contracts.Entity"/>: id (GUID v7, assigned) and version (ADR-0012)
    /// </summary>
    public static ICreateTableColumnOptionOrWithColumnSyntax WithEntityColumns(this ICreateTableWithColumnSyntax table)
    {
        return table
            .WithColumn("Id").AsUniqueIdentifier().NotNullable().PrimaryKey()
            .WithColumn("Version").AsInt32().NotNullable();
    }

    /// <summary>
    /// GUID, stored as text (connection string BinaryGUID=False)
    /// </summary>
    public static TNext AsUniqueIdentifier<TNext>(this IColumnTypeSyntax<TNext> column)
        where TNext : IFluentSyntax
    {
        return column.AsCustom("UNIQUEIDENTIFIER");
    }

    /// <summary>
    /// <see cref="DateOnly"/>, stored as ISO 8601 text
    /// </summary>
    public static TNext AsDateOnly<TNext>(this IColumnTypeSyntax<TNext> column)
        where TNext : IFluentSyntax
    {
        return column.AsCustom("DATE");
    }
}
