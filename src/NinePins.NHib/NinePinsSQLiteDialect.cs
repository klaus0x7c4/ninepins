using System.Data;
using NHibernate.Dialect;

namespace NinePins.NHib;

/// <summary>
/// SQLite dialect with descriptive column type names for GUIDs (<c>UNIQUEIDENTIFIER</c>) and dates
/// (<c>DATE</c>), so database tools show what a column contains (ADR-0014)
/// </summary>
/// <remarks>
/// SQLite has no GUID or date type; the names only set the type affinity (NUMERIC), the values stay text
/// (GUID "D" format, ISO 8601 date), because they never look like numbers. System.Data.SQLite uses the
/// names to return <see cref="Guid"/> and <see cref="DateTime"/> values. The migrations declare the same
/// names, which the schema validation test checks. Created by NHibernate via reflection (dialect).
/// </remarks>
internal sealed class NinePinsSQLiteDialect : SQLiteDialect
{
    public override void Configure(IDictionary<string, string> settings)
    {
        // registers GUIDs as TEXT because of BinaryGUID=False; replaced below
        base.Configure(settings);

        RegisterColumnType(DbType.Guid, "UNIQUEIDENTIFIER");
        RegisterColumnType(DbType.Date, "DATE");
    }
}
