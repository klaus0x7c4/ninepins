using System.Data.SQLite;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using FluentMigrator;
using FluentMigrator.Runner;
using FluentNHibernate.Cfg;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NHibernate;
using NHibernate.Driver;
using NinePins.NHib.Mapping;
using NinePins.NHib.Migrations;
using ILoggerFactory = Microsoft.Extensions.Logging.ILoggerFactory;
using NHCfg = NHibernate.Cfg;

namespace NinePins.NHib;

/// <summary>
/// the SQLite database of the application: upgrades the schema (<see cref="Migrate"/>) and creates the
/// NHibernate configuration and session factory
/// </summary>
public sealed class Database : IDisposable
{
    public const string InMemoryDataSource = ":memory:";

    private const string BackupDirectoryName = "backups";

    private const string DefaultBatchFetchSize = "10";
    private const string DefaultBatchSize = "50";

    private static readonly TimeSpan MigrationLockTimeout = TimeSpan.FromMinutes(5);

    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<Database> _log;
    private readonly Lazy<ISessionFactory> _sessionFactory;
    // an in-memory database only lives as long as a connection to it is open
    private readonly SQLiteConnection? _inMemoryKeepAlive;
    private NHCfg.Configuration? _config;

    /// <param name="dataSource">path of the database file or <see cref="InMemoryDataSource"/></param>
    /// <param name="loggerFactory">used for this class and the migrations; NHibernate's own logging is
    /// configured with <see cref="NHibernateLogging.UseLoggerFactory"/></param>
    public Database(string dataSource, ILoggerFactory loggerFactory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataSource);
        ArgumentNullException.ThrowIfNull(loggerFactory);

        _loggerFactory = loggerFactory;
        _log = loggerFactory.CreateLogger<Database>();
        DataSource = dataSource;
        ConnectionString = CreateConnectionString(dataSource);
        _sessionFactory = new Lazy<ISessionFactory>(BuildSessionFactory);

        if (IsInMemory)
        {
            _inMemoryKeepAlive = new SQLiteConnection(ConnectionString);
            _inMemoryKeepAlive.Open();
        }
    }

    /// <summary>
    /// creates a new, empty in-memory database, e.g. for tests; it is deleted when the instance is
    /// disposed
    /// </summary>
    public static Database CreateInMemory(ILoggerFactory loggerFactory) => new(InMemoryDataSource, loggerFactory);

    /// <summary>
    /// version of the newest migration of this app, i.e. the schema version of a database after
    /// <see cref="Migrate"/> (shown in the support information, ADR-0018)
    /// </summary>
    public static long LatestSchemaVersion { get; } = typeof(CreateMasterData).Assembly.GetTypes()
        .Select(type => type.GetCustomAttribute<MigrationAttribute>())
        .OfType<MigrationAttribute>()
        .Max(migration => migration.Version);

    public string DataSource { get; }

    public string ConnectionString { get; }

    public bool IsInMemory => DataSource == InMemoryDataSource;

    /// <summary>
    /// built on first access; building the session factory is expensive. <see cref="Migrate"/> must be
    /// called before.
    /// </summary>
    public ISessionFactory SessionFactory => _sessionFactory.Value;

    public ISession OpenSession() => SessionFactory.OpenSession();

    /// <summary>
    /// creates the database if it does not exist and upgrades its schema to the current version
    /// (ADR-0006); called once on app start before the database is used
    /// </summary>
    /// <remarks>
    /// before an existing database file is upgraded, it is backed up (<see cref="GetBackupFile"/>), so
    /// the data can be restored if a migration fails or the new version has to be uninstalled. Instances
    /// of the app started at the same time migrate one after the other.
    /// </remarks>
    /// <exception cref="UnknownSchemaVersionException">the database was upgraded by a newer version of the app</exception>
    public void Migrate() => Migrate(targetVersion: null);

    /// <summary>
    /// the backup made before upgrading a database file with schema version <paramref name="schemaVersion"/>,
    /// e.g. backups/ninepins-schema2.db next to the database file
    /// </summary>
    public string GetBackupFile(long schemaVersion)
    {
        var databaseFile = Path.GetFullPath(DataSource);
        return Path.Combine(
            Path.GetDirectoryName(databaseFile) ?? string.Empty,
            BackupDirectoryName,
            $"{Path.GetFileNameWithoutExtension(databaseFile)}-schema{schemaVersion}{Path.GetExtension(databaseFile)}");
    }

    /// <param name="targetVersion">null: latest version; tests use it to create older schema versions</param>
    /// <exception cref="UnknownSchemaVersionException">the database was upgraded by a newer version of the app</exception>
    internal void Migrate(long? targetVersion)
    {
        if (IsInMemory)
        {
            MigrateExclusively(targetVersion);
            return;
        }

        var directory = Path.GetDirectoryName(Path.GetFullPath(DataSource));
        if (directory is not null)
        {
            Directory.CreateDirectory(directory);
        }

        // the app may be started twice at the same time (e.g. double click on the shared PC); only one
        // instance may check and apply the migrations
        using var mutex = new Mutex(initiallyOwned: false, GetMigrationMutexName());
        try
        {
            if (!mutex.WaitOne(MigrationLockTimeout))
            {
                throw new TimeoutException($"Another instance of the app is still migrating {DataSource}");
            }
        }
        catch (AbandonedMutexException)
        {
            // the mutex is acquired; the other instance terminated while migrating, a failed migration was
            // rolled back by its transaction
            _log.LogWarning("Another instance terminated while migrating {DataSource}", DataSource);
        }

        try
        {
            MigrateExclusively(targetVersion);
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }

    private void MigrateExclusively(long? targetVersion)
    {
        using var services = new ServiceCollection()
            .AddSingleton(_loggerFactory)
            .AddSingleton(typeof(ILogger<>), typeof(Logger<>))
            .AddFluentMigratorCore()
            .ConfigureRunner(runner => runner
                // GUIDs are stored as text, as the seed data of the migrations (see CreateConnectionString)
                .AddSQLite(binaryGuid: false)
                .WithGlobalConnectionString(ConnectionString)
                .ScanIn(typeof(CreateMasterData).Assembly).For.Migrations())
            .BuildServiceProvider(validateScopes: false);

        var runner = services.GetRequiredService<IMigrationRunner>();
        var versionInfo = services.GetRequiredService<IVersionLoader>().VersionInfo;
        var knownVersions = services.GetRequiredService<IMigrationInformationLoader>().LoadMigrations().Keys;
        var unknownVersions = versionInfo.AppliedMigrations().Except(knownVersions).Order().ToList();
        if (unknownVersions.Count > 0)
        {
            throw new UnknownSchemaVersionException(unknownVersions);
        }

        if (!runner.HasMigrationsToApplyUp(targetVersion))
        {
            return;
        }

        // 0: new database without data, nothing to back up
        var currentVersion = versionInfo.Latest();
        if (!IsInMemory && currentVersion > 0)
        {
            BackUp(GetBackupFile(currentVersion));
        }

        _log.LogInformation("Migrating SQLite database {DataSource}", DataSource);
        if (targetVersion is null)
        {
            runner.MigrateUp();
        }
        else
        {
            runner.MigrateUp(targetVersion.Value);
        }
    }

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
        _inMemoryKeepAlive?.Dispose();
    }

    /// <summary>
    /// copies the database with SQLite's online backup, which is consistent even while connections are
    /// open; an existing backup of the same schema version is replaced (e.g. after a failed upgrade)
    /// </summary>
    /// <remarks>
    /// the copy is written to a temporary file first, so an existing backup is only replaced by a
    /// complete one. If the existing backup cannot be replaced (e.g. opened in a database tool), the new
    /// one is kept under a numbered name instead of preventing the upgrade.
    /// </remarks>
    private void BackUp(string backupFile)
    {
        // GetBackupFile always returns a path within a directory
        Directory.CreateDirectory(Path.GetDirectoryName(backupFile)!);
        var temporaryFile = backupFile + ".tmp";
        File.Delete(temporaryFile);

        using (var source = new SQLiteConnection(ConnectionString))
        using (var target = new SQLiteConnection(CreateConnectionString(temporaryFile)))
        {
            source.Open();
            target.Open();
            source.BackupDatabase(target, "main", "main", -1, null, 0);
        }

        try
        {
            File.Move(temporaryFile, backupFile, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.LogWarning(ex, "Cannot replace the existing backup {BackupFile}", backupFile);
            backupFile = GetUnusedFileName(backupFile);
            File.Move(temporaryFile, backupFile);
        }
        _log.LogInformation("Backed up database before the schema upgrade to {BackupFile}", backupFile);
    }

    /// <returns>e.g. "ninepins-schema2-2.db" for "ninepins-schema2.db"</returns>
    private static string GetUnusedFileName(string file)
    {
        var directory = Path.GetDirectoryName(file) ?? string.Empty;
        var name = Path.GetFileNameWithoutExtension(file);
        var extension = Path.GetExtension(file);
        for (var number = 2; ; number++)
        {
            var candidate = Path.Combine(directory, $"{name}-{number}{extension}");
            if (!File.Exists(candidate))
            {
                return candidate;
            }
        }
    }

    /// <summary>
    /// named mutexes are shared by all processes of the user; the name is derived from the database file,
    /// because it must not contain path separators
    /// </summary>
    private string GetMigrationMutexName()
    {
        var path = Path.GetFullPath(DataSource);
        if (OperatingSystem.IsWindows())
        {
            path = path.ToUpperInvariant();
        }
        return "NinePins.Migrate." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path)));
    }

    private static string CreateConnectionString(string dataSource)
    {
        var builder = new SQLiteConnectionStringBuilder
        {
            ForeignKeys = true,
            // readable in database tools and identical to the GUID literals written by the migrations
            BinaryGUID = false,
        };
        if (dataSource == InMemoryDataSource)
        {
            // a named in-memory database with shared cache is visible to all connections of this
            // process (migrations, NHibernate sessions), the unique name separates the instances
            builder.FullUri = $"file:ninepins-{Guid.NewGuid():N}?mode=memory&cache=shared";
        }
        else
        {
            builder.DataSource = dataSource;
        }
        return builder.ConnectionString;
    }

    private NHCfg.Configuration CreateConfiguration()
    {
        var config = new NHCfg.Configuration()
            .SetProperty(NHCfg.Environment.ConnectionString, ConnectionString)
            .SetProperty(NHCfg.Environment.ConnectionDriver, typeof(SQLite20Driver).AssemblyQualifiedName)
            .SetProperty(NHCfg.Environment.Dialect, typeof(NinePinsSQLiteDialect).AssemblyQualifiedName)
            .SetProperty(NHCfg.Environment.SqlExceptionConverter, typeof(SQLiteExceptionConverter).AssemblyQualifiedName)
            // to batch queries of associated collections and references
            .SetProperty(NHCfg.Environment.DefaultBatchFetchSize, DefaultBatchFetchSize)
            .SetProperty(NHCfg.Environment.BatchSize, DefaultBatchSize);

        return Fluently.Configure(config)
            .Mappings(m => m.AutoMappings.Add(DomainAutoMapping.Create()))
            .BuildConfiguration();
    }

    private ISessionFactory BuildSessionFactory()
    {
        _log.LogInformation("Building session factory for SQLite database {DataSource}", DataSource);
        return GetConfiguration().BuildSessionFactory();
    }
}
