using System.Data.Common;
using NHibernate.Connection;

namespace NinePins.NHib.Utils;

/// <summary>
/// ensures that the same connection is used for all sessions. Needed for SQLite in-memory databases,
/// which only live as long as their connection.
/// </summary>
/// <remarks>created by NHibernate via reflection (connection.provider)</remarks>
internal sealed class SingletonConnectionProvider : DriverConnectionProvider
{
    private DbConnection? _theConnection;

    public override void CloseConnection(DbConnection conn)
    {
        // keep the connection open, it is closed when the session factory is disposed
    }

    public override DbConnection GetConnection()
    {
        return _theConnection ??= base.GetConnection();
    }

    protected override void Dispose(bool isDisposing)
    {
        if (isDisposing && _theConnection != null)
        {
            base.CloseConnection(_theConnection);
            _theConnection = null;
        }
        base.Dispose(isDisposing);
    }
}
