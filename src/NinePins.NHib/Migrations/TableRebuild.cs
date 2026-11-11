using System.Data;

namespace NinePins.NHib.Migrations;

/// <summary>
/// schema changes SQLite cannot do with ALTER TABLE (e.g. add a NOT NULL column with a foreign key, drop a
/// column with a foreign key, change NOT NULL): the table is created again with a changed definition and the
/// rows are copied (https://www.sqlite.org/lang_altertable.html#otheralter)
/// </summary>
/// <remarks>
/// the migration must run without FluentMigrator's transaction (<c>TransactionBehavior.None</c>), as foreign
/// keys can only be switched off outside a transaction; <see cref="WithoutForeignKeys"/> runs the rebuilds in
/// an own transaction and checks all foreign keys before it commits
/// </remarks>
internal static class TableRebuild
{
    /// <summary>
    /// runs <paramref name="rebuild"/> in a transaction with foreign keys switched off
    /// </summary>
    /// <exception cref="InvalidOperationException">a foreign key is violated after the rebuild; nothing is
    /// changed</exception>
    public static void WithoutForeignKeys(IDbConnection connection, Action<IDbTransaction> rebuild)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(rebuild);

        Execute(connection, null, "PRAGMA foreign_keys = OFF");
        try
        {
            using var transaction = connection.BeginTransaction();
            rebuild(transaction);

            var violations = Query(connection, transaction, "PRAGMA foreign_key_check", reader => $"{reader.GetString(0)} → {reader.GetString(2)}");
            if (violations.Count > 0)
            {
                throw new InvalidOperationException("Foreign keys violated after the table rebuild: " + string.Join(", ", violations.Distinct()));
            }
            transaction.Commit();
        }
        finally
        {
            Execute(connection, null, "PRAGMA foreign_keys = ON");
        }
    }

    /// <summary>
    /// creates <paramref name="table"/> again with the definition returned by <paramref name="changeDefinition"/>
    /// and copies the rows; its indexes and triggers are created again, except <paramref name="droppedObjects"/>
    /// </summary>
    /// <param name="changeDefinition">gets and returns the <c>CREATE TABLE</c> statement; use
    /// <see cref="ReplaceOnce"/></param>
    /// <param name="columnValues">SQL expressions for the columns of the new table which are not copied
    /// unchanged, e.g. new columns; evaluated per row of the old table</param>
    /// <param name="droppedObjects">indexes and triggers not created again, e.g. those of a dropped column</param>
    public static void Rebuild(IDbConnection connection, IDbTransaction transaction, string table,
        Func<string, string> changeDefinition,
        IReadOnlyDictionary<string, string>? columnValues = null,
        IReadOnlyCollection<string>? droppedObjects = null)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentException.ThrowIfNullOrEmpty(table);
        ArgumentNullException.ThrowIfNull(changeDefinition);
        columnValues ??= new Dictionary<string, string>();
        droppedObjects ??= [];

        var newTable = table + "_new";
        var definition = Query(connection, transaction,
            $"SELECT sql FROM sqlite_master WHERE type = 'table' AND name = '{table}'", reader => reader.GetString(0)).Single();
        var dependentObjects = Query(connection, transaction,
            $"SELECT name, sql FROM sqlite_master WHERE type IN ('index', 'trigger') AND tbl_name = '{table}' AND sql IS NOT NULL",
            reader => (Name: reader.GetString(0), Sql: reader.GetString(1)));

        var newDefinition = ReplaceOnce(changeDefinition(definition), $"CREATE TABLE \"{table}\"", $"CREATE TABLE \"{newTable}\"");
        Execute(connection, transaction, newDefinition);

        var columns = Query(connection, transaction, $"PRAGMA table_info(\"{newTable}\")", reader => reader.GetString(1));
        var values = columns.Select(column => columnValues.TryGetValue(column, out var value) ? value : $"\"{column}\"");
        Execute(connection, transaction,
            $"INSERT INTO \"{newTable}\" ({string.Join(", ", columns.Select(c => $"\"{c}\""))}) " +
            $"SELECT {string.Join(", ", values)} FROM \"{table}\"");

        Execute(connection, transaction, $"DROP TABLE \"{table}\"");
        Execute(connection, transaction, $"ALTER TABLE \"{newTable}\" RENAME TO \"{table}\"");

        foreach (var dependent in dependentObjects.Where(o => !droppedObjects.Contains(o.Name)))
        {
            Execute(connection, transaction, dependent.Sql);
        }
    }

    /// <summary>
    /// replaces exactly one occurrence, so a changed table definition fails loudly instead of being ignored
    /// </summary>
    /// <exception cref="InvalidOperationException"><paramref name="oldValue"/> is not found exactly once</exception>
    public static string ReplaceOnce(string definition, string oldValue, string newValue)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentException.ThrowIfNullOrEmpty(oldValue);

        var index = definition.IndexOf(oldValue, StringComparison.Ordinal);
        if (index < 0 || definition.IndexOf(oldValue, index + 1, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidOperationException($"'{oldValue}' not found exactly once in: {definition}");
        }
        return string.Concat(definition.AsSpan(0, index), newValue, definition.AsSpan(index + oldValue.Length));
    }

    public static void Execute(IDbConnection connection, IDbTransaction? transaction, string sql)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public static List<T> Query<T>(IDbConnection connection, IDbTransaction? transaction, string sql, Func<IDataRecord, T> read)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var result = new List<T>();
        while (reader.Read())
        {
            result.Add(read(reader));
        }
        return result;
    }
}
