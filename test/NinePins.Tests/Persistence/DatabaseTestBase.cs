using Microsoft.Extensions.Logging.Abstractions;
using NHibernate;
using NinePins.NHib;

namespace NinePins.Tests.Persistence;

/// <summary>
/// base class of tests with a migrated in-memory database per test
/// </summary>
public abstract class DatabaseTestBase : IDisposable
{
    protected DatabaseTestBase()
    {
        Database = Database.CreateInMemory(NullLoggerFactory.Instance);
        Database.Migrate();
    }

    protected Database Database { get; }

    public void Dispose()
    {
        Database.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// saves the entities in a new session and transaction
    /// </summary>
    protected void Save(params object[] entities)
    {
        using var session = Database.OpenSession();
        using var transaction = session.BeginTransaction();
        foreach (var entity in entities)
        {
            session.Save(entity);
        }
        transaction.Commit();
    }

    /// <summary>
    /// runs <paramref name="action"/> in a new session and transaction and commits it
    /// </summary>
    protected void InTransaction(Action<ISession> action)
    {
        using var session = Database.OpenSession();
        using var transaction = session.BeginTransaction();
        action(session);
        transaction.Commit();
    }

    protected long CountRows(string table)
    {
        using var session = Database.OpenSession();
        return session.CreateSQLQuery($"select count(*) from {table}").UniqueResult<long>();
    }
}
