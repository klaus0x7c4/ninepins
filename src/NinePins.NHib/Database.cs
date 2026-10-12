using System.Data.SQLite;
using Microsoft.Extensions.Logging;
using NHibernate;
using NHibernate.Dialect;
using NHibernate.Driver;
using NinePins.NHib.Utils;
using NHCfg = NHibernate.Cfg;

namespace NinePins.NHib;

/// <summary>
/// the SQLite database of the application: creates the NHibernate configuration and session factory
/// </summary>
/// <remarks>
/// the mappings of the domain model (auto mapping with conventions) and the migrations are added in M2
/// (see roadmap); until then the configuration contains no mappings.
/// </remarks>
public sealed class Database : IDisposable
{
    public const string InMemoryDataSource = ":memory:";

    private const string DefaultBatchFetchSize = "10";
    private const string DefaultBatchSize = "50";

    private readonly ILogger<Database> _log;
    private readonly Lazy<ISessionFactory> _sessionFactory;
    private NHCfg.Configuration? _config;

    /// <param name="dataSource">path of the database file or <see cref="InMemoryDataSource"/></param>
    /// <param name="logger">logger of this class; NHibernate's own logging is configured with
    /// <see cref="NHibernateLogging.UseLoggerFactory"/></param>
    public Database(string dataSource, ILogger<Database> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataSource);
        ArgumentNullException.ThrowIfNull(logger);

        _log = logger;
        DataSource = dataSource;
        ConnectionString = new SQLiteConnectionStringBuilder
        {
            DataSource = dataSource,
            ForeignKeys = true,
        }.ConnectionString;
        _sessionFactory = new Lazy<ISessionFactory>(BuildSessionFactory);
    }

    public static Database CreateInMemory(ILogger<Database> logger) => new(InMemoryDataSource, logger);

    public string DataSource { get; }

    public string ConnectionString { get; }

    public bool IsInMemory => DataSource == InMemoryDataSource;

    /// <summary>
    /// built on first access; building the session factory is expensive
    /// </summary>
    public ISessionFactory SessionFactory => _sessionFactory.Value;

    public ISession OpenSession() => SessionFactory.OpenSession();

    /// <summary>
    /// creating a configuration is expensive, hence it is created once and no property
    /// </summary>
    public NHCfg.Configuration GetConfiguration()
    {
        return _config ??= CreateConfiguration();
    }

    public void Dispose()
    {
        if (_sessionFactory.IsValueCreated)
        {
            _sessionFactory.Value.Dispose();
        }
    }

    private NHCfg.Configuration CreateConfiguration()
    {
        var config = new NHCfg.Configuration()
            .SetProperty(NHCfg.Environment.ConnectionString, ConnectionString)
            .SetProperty(NHCfg.Environment.ConnectionDriver, typeof(SQLite20Driver).AssemblyQualifiedName)
            .SetProperty(NHCfg.Environment.Dialect, typeof(SQLiteDialect).AssemblyQualifiedName)
            // to batch queries of associated collections and references
            .SetProperty(NHCfg.Environment.DefaultBatchFetchSize, DefaultBatchFetchSize)
            .SetProperty(NHCfg.Environment.BatchSize, DefaultBatchSize);

        if (IsInMemory)
        {
            // an in-memory database lives only as long as its connection
            config.SetProperty(NHCfg.Environment.ConnectionProvider, typeof(SingletonConnectionProvider).AssemblyQualifiedName);
        }

        return config;
    }

    private ISessionFactory BuildSessionFactory()
    {
        _log.LogInformation("Building session factory for SQLite database {DataSource}", DataSource);
        return GetConfiguration().BuildSessionFactory();
    }
}
